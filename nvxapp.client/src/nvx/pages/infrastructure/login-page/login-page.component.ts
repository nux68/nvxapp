import { Component, ChangeDetectionStrategy } from '@angular/core';
import { AccountService } from '../../../ClientServer-Service/Infrastructure/Account/account.service';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { NavController } from '@ionic/angular';
import { Observable, map, of, switchMap } from 'rxjs';
import { LoginInModel } from '../../../ClientServer-Service/Infrastructure/Account/Models/login-model';
import { AuthService } from '../../../Utility/infrastructure/auth.service';
import { UserLoadInModel } from '../../../ClientServer-Service/Infrastructure/Account/Models/user-load-model';
import { UserDataAdditionalModel, UserNavigationService } from '../../../Utility/infrastructure/user-navigation.service';
import { SignalrService } from '../../../Utility/infrastructure/signalr.service';
import { environment } from '../../../../environments/environment';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { SHOWCASE_AFTER_LOGIN } from '../../RoleGuard/infrastructure/showcase-guard';
import { SITE_NAME } from '../../../Utility/infrastructure/site-name';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { TranslocoService } from '@jsverse/transloco';
import { OfflineStoreService } from '../../../Utility/infrastructure/offline-store.service';
import { OfflineService } from '../../../Utility/infrastructure/offline.service';
import { OfflinePinService } from '../../../Utility/infrastructure/offline-pin.service';
import { OFFLINE_WORK_URL } from '../../RoleGuard/infrastructure/offline-guard';

@Component({
  selector: 'app-login-page',
  templateUrl: './login-page.component.html',
  styleUrls: ['./login-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class LoginPageComponent extends BasePageConfirmCancelComponent<LoginInModel> {

  public readonly siteName = SITE_NAME;
  public loginError!: string;

  constructor(protected override navCtrl: NavController,
              protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              private accountService: AccountService,
              private userNavigationService: UserNavigationService,
              private authService: AuthService,
              private signalrService: SignalrService,
              private transloco: TranslocoService,
              private offlineStore: OfflineStoreService,
              public offlineService: OfflineService,
              private offlinePin: OfflinePinService
  ) {
    super(navCtrl, userInterfaceService, fb);

    const btnLogIn = userInterfaceService.Btn_LogIn;
    this.btnConfirm.text = btnLogIn.text;
    this.btnConfirm.image = btnLogIn.image;
  }

  get Title(): string { return this.transloco.translate('pages.login.title'); }

  /** la rete manca (o il server non risponde) e sul dispositivo non c'e' un'identita' offline: serve la rete per il primo accesso */
  public serverNonRaggiungibile = false;
  public get serveRete(): boolean {
    return (!this.offlineService.IsOnline || this.serverNonRaggiungibile) && !this.offlineStore.HasValidIdentity;
  }
  /** la rete manca ma il dispositivo e' gia' stato usato da un utente: si puo' lavorare senza rete */
  public get puoLavorareSenzaRete(): boolean {
    return (!this.offlineService.IsOnline || this.serverNonRaggiungibile) && this.offlineStore.HasValidIdentity;
  }
  public get nomeUtenteOffline(): string { return this.offlineStore.Identity?.displayName ?? ''; }

  /** l'utente sta gia' compilando il login: campi modificati o cursore in un campo della pagina */
  private get loginInUso(): boolean {
    if (this._editForm?.dirty)
      return true;
    const attivo = typeof document !== 'undefined' ? document.activeElement : null;
    return !!attivo && !!attivo.closest('app-login-page') && (attivo.tagName === 'INPUT' || !!attivo.closest('ion-input'));
  }

  /** c'e' la rete ma il server non risponde (rete senza internet, rete diversa da quella del server, certificato non accettato) */
  public get serverNonRisponde(): boolean {
    return this.offlineService.IsOnline && this.serverNonRaggiungibile;
  }

  public lavoraSenzaRete(): void {
    this.navCtrl.navigateRoot(OFFLINE_WORK_URL);
  }

  // senza rete (o con il server che non risponde) e con un utente gia' conosciuto, al posto del login si apre "Lavoro senza rete"
  override ionViewWillEnter() {
    super.ionViewWillEnter();
    this.serverNonRaggiungibile = false;
    if (this.authService.Token != null)
      return;
    // chi ha appena rinunciato al PIN resta sul login (con il pulsante "Lavora senza rete" per riprovare): niente rimando automatico
    if (!this.offlineService.IsOnline) {
      if (this.offlineStore.HasValidIdentity && !this.offlinePin.Declined)
        this.lavoraSenzaRete();
      return;
    }
    void this.offlineService.IsServerReachable().then(raggiungibile => {
      this.serverNonRaggiungibile = !raggiungibile;
      // il rimando automatico solo se l'utente non ha ancora iniziato a usare il login (campi modificati o con il cursore dentro):
      // altrimenti resta sul login con l'avviso "il server non risponde" e il pulsante "Lavora senza rete"
      if (!raggiungibile && this.offlineStore.HasValidIdentity && this.authService.Token == null && !this.offlinePin.Declined && !this.loginInUso)
        this.lavoraSenzaRete();
    });
  }

  get EditForm(): FormGroup {

    //return this.fb.group({
    //  userName: [environment.production ? '' : 'max_poweradmin', [Validators.required, Validators.minLength(3)]],
    //  password: [environment.production ? '' : 'max', [Validators.required, Validators.minLength(3)]]
    //});

    return this.fb.group({
      userName: ['CompanyPowerAdmin_1_1_1', [Validators.required, Validators.minLength(3)]],
      password: ['1234', [Validators.required, Validators.minLength(3)]]

      // userName: [ 'superuser', [Validators.required, Validators.minLength(3)]],
      // password: [ '1234', [Validators.required, Validators.minLength(3)]]
    });
  }

  override ButtonCancelClickEv = (param: object) => {
    this.navCtrl.navigateForward('/home');
  }

  LoadData = (): Observable<LoginInModel> => {
    // resta quanto gia' scritto; arrivo dalla registrazione: utente appena creato gia' compilato, password da inserire
    const model: LoginInModel = Object.assign(new LoginInModel(), this._editForm.value);
    const userName = history.state?.userName;
    if (userName) {
      model.userName = userName;
      model.password = '';
    }
    return of(model);
  };

  SaveData = (editModel: LoginInModel): Observable<boolean> => {
    const request = new GenericRequest<LoginInModel>(LoginInModel);
    request.data.userName = editModel.userName;
    request.data.password = editModel.password;

    return this.accountService.Login(request).pipe(switchMap(x => {

      if (!x.success || x.data.messages.length > 0) {
        this.loginError = x.success ? x.data.messages[0].text : x.messages[0].text;
        return of(false);
      }

      this.authService.Token = x.data.token;

      const requestLoad = new GenericRequest<UserLoadInModel>(UserLoadInModel);
      requestLoad.data.id = x.data.id;
      return this.accountService.UserLoad(requestLoad).pipe(map(usl => {
        if (!usl.success)
          return false;

        if (environment.signalR.useSignalR) {
          this.signalrService.startConnection();
        }

        const userDataAdditional: UserDataAdditionalModel = new UserDataAdditionalModel();
        userDataAdditional.gotoBackPage = SHOWCASE_AFTER_LOGIN;
        this.userNavigationService.UserPush(usl.data.userData, userDataAdditional);

        // lavoro senza rete: se l'azienda lo prevede, il dispositivo riceve la credenziale offline (non blocca ne' disturba il login)
        void this.offlineService.RegisterAfterLogin(usl.data.userData);
        return true;
      }));
    }));
  };

  // entrati: si va alla pagina iniziale; con un errore si resta sul login (messaggio sotto i campi)
  override AfterSave(saved: boolean): void {
    if (saved)
      this.navCtrl.navigateForward(SHOWCASE_AFTER_LOGIN);
  }

  // recupero dell'accesso: nome utente gia' scritto, se c'e'
  passwordDimenticata() {
    this.navCtrl.navigateRoot('/forgot-password', { state: { userName: this._editForm.controls['userName'].value ?? '' } });
  }

  // cambio della password conoscendo quella attuale: nome utente gia' scritto, se c'e'
  cambiaPassword() {
    this.navCtrl.navigateRoot('/change-password', { state: { userName: this._editForm.controls['userName'].value ?? '' } });
  }

}
