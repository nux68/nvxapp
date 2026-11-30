import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { NavController, ModalController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { AccountService } from '../../../ClientServer-Service/Infrastructure/Account/account.service';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { map, catchError, of, Observable } from 'rxjs';
import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { StringHelperService } from '../../../Utility/infrastructure/string-helper.service';
import { ParameterService } from '../../../ClientServer-Service/Infrastructure/Parameter/parameter.service';
import { RolesModel } from '../../../ClientServer-Service/Infrastructure/Parameter/Models/roles-model';

import { UserCompanyEditModel, UserCompanyGetInModel, UserCompanyPutInModel, UserCompanyListInModel, UserCompanyListModel } from '../../../ClientServer-Service/Infrastructure/Account/Models/user-company-model';
import { OfflineDeviceModel, OfflineDeviceUserListInModel, OfflineDeviceUserRevokeInModel } from '../../../ClientServer-Service/Infrastructure/Offline/Models/offline-access-model';
import { OfflineAccessService } from '../../../ClientServer-Service/Infrastructure/Offline/offline-access.service';
import { AuthService } from '../../../Utility/infrastructure/auth.service';
import { RoleCode } from '../../../ClientServer-Service/Infrastructure/Account/Models/user-roles-model';
import { RecordNavigazione } from '../../../Utility/infrastructure/record-navigazione';

@Component({
  selector: 'app-user-company-edit-page',
  templateUrl: './user-company-edit-page.component.html',
  styleUrls: ['./user-company-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class UserCompanyEditPageComponent extends BasePageConfirmCancelComponent<UserCompanyEditModel> {

  /** navigazione tra i record (stesso ordine della pagina elenco) */
  public readonly nav: RecordNavigazione;

  /** stesso ordine della pagina elenco: prima gli amministratori (guarda tutti i ruoli dell'utente), poi cognome e nome (o user name) */
  private readonly perAmministratoreENome = (a: UserCompanyListModel, b: UserCompanyListModel): number => {
    const adminA = this.isAdmin(a), adminB = this.isAdmin(b);
    if (adminA !== adminB)
      return adminA ? -1 : 1;
    const nomeA = this.cognomeNome(a) || a.descrizione || '';
    const nomeB = this.cognomeNome(b) || b.descrizione || '';
    return nomeA.localeCompare(nomeB, undefined, { sensitivity: 'base' }) || (a.descrizione ?? '').localeCompare(b.descrizione ?? '');
  };

  private cognomeNome(x: UserCompanyListModel): string {
    return [x.cognome, x.nome].filter(v => v).join(' ');
  }

  private isAdmin(item: UserCompanyListModel): boolean {
    const adminRoles = this.parameterService.Roles
      .filter(role => role.code == RoleCode.CompanyAdmin || role.code == RoleCode.CompanyPowerAdmin)
      .map(x => x.name);
    return (item.roles ?? []).some(role => adminRoles.includes(role));
  }

  modifiedDescription: string | null = null;

  constructor(protected override navCtrl: NavController,
    protected override userInterfaceService: UserInterfaceService,
    protected override fb: FormBuilder,
    private parameterService: ParameterService,
    private stringHelperService: StringHelperService,
    private accountService: AccountService,
    private modalCtrl: ModalController,
    private transloco: TranslocoService,
    private offlineAccessService: OfflineAccessService,
    private authService: AuthService) {

    super(navCtrl, userInterfaceService, fb);
    this.nav = new RecordNavigazione({
      modalCtrl, transloco: this.transloco,
      titolo: 'components.recordSelectorModal.titoli.utente',
      loadItems: () => this.accountService.UserCompanyList(new GenericRequest<UserCompanyListInModel>(UserCompanyListInModel)).pipe(
        map(res => [...(res.data?.userCompanyList ?? [])].sort(this.perAmministratoreENome)
          .map(x => ({ id: x.idUserCompany, descrizione: this.cognomeNome(x) || x.descrizione || '',
                       dettaglio: this.cognomeNome(x) ? x.descrizione : null })))),
      form: () => this._editForm, model: () => this._editModel,
      save: () => this.ButtonConfirmClickEv({}),
      reload: () => this.ionViewWillEnter()
    });

  }

  // lavoro senza rete (ANALISI_INFRASTRUCTURE_OFFLINE.md): dispositivi dell'utente con la credenziale offline attiva; l'HR puo' revocarli
  public offlineDevices: OfflineDeviceModel[] = [];

  public get mostraDispositiviOffline(): boolean {
    return !!this._editModel && this._editModel.idUserCompany > 0 && this.authService.IsInGroupCompanyAdmin;
  }

  private caricaDispositiviOffline(idAspNetUsers: string): void {
    this.offlineDevices = [];
    if (!idAspNetUsers || !this.authService.IsInGroupCompanyAdmin)
      return;
    const request = new GenericRequest<OfflineDeviceUserListInModel>(OfflineDeviceUserListInModel);
    request.data.idAspNetUsers = idAspNetUsers;
    this.offlineAccessService.OfflineDeviceUserList(request).subscribe(res => {
      this.offlineDevices = res.success && res.data ? res.data.offlineDevice : [];
    });
  }

  /** revoca la credenziale di un dispositivo (id) o di tutti (0) */
  public revocaDispositivoOffline(id: number): void {
    if (!this._editModel)
      return;
    const request = new GenericRequest<OfflineDeviceUserRevokeInModel>(OfflineDeviceUserRevokeInModel);
    request.data.idAspNetUsers = this._editModel.idAspNetUsers;
    request.data.id = id;
    this.offlineAccessService.OfflineDeviceUserRevoke(request).subscribe(res => {
      if (res.success)
        this.caricaDispositiviOffline(this._editModel!.idAspNetUsers);
    });
  }


  override ionViewWillEnter() {
    this.nav.enter();
    super.ionViewWillEnter();
  }

  override AfterSave(saved: boolean): void {
    if (!this.nav.handleAfterSave(saved))
      super.AfterSave(saved);
  }

  get Title(): string { return this.transloco.translate('pages.userCompanyEdit.title'); }
  get EditForm(): FormGroup {
    return this.fb.group({

      descrizione: [null, [Validators.required, Validators.maxLength(50)]],
      disabled: [false],
      // email: modificabile anche per gli utenti esistenti (obbligatoria solo per i nuovi;
      // vuota su un utente esistente = non modificata)
      mail: [null, [Validators.email]],
      //roleId: [null, [Validators.required]],
      roles: [[], this.minArrayLength(1)],

    });
  }

  minArrayLength(min: number) {
    return (control: AbstractControl): ValidationErrors | null => {
      return control.value && control.value.length >= min ? null : { minArrayLength: true };
    };
  }

  LoadData = (): Observable<UserCompanyEditModel | null> => {
    const state = history.state;


    if (state && state.id) {
      let request: GenericRequest<UserCompanyGetInModel> = new GenericRequest<UserCompanyGetInModel>(UserCompanyGetInModel);
      request.data.id = state.id;

      return this.accountService.UserCompanyGet(request).pipe(
        map((res) => {
          this.caricaDispositiviOffline(res.data.userCompanyEdit?.idAspNetUsers);
          return res.data.userCompanyEdit; // Estrae il dato richiesto
        }),
        catchError((error) => {
          console.error('Errore durante la chiamata API:', error);
          return of(null); // Restituisce null in caso di errore
        }),
        this.nav.afterLoad()
      );
    }
    else {
      return new Observable<UserCompanyEditModel | null>((subscriber) => {
        //aggiunge campi solo per le new
        this._editForm.controls['mail'].addValidators(Validators.required);
        this._editForm.addControl('pw', this.fb.control(null, [Validators.required]));
        this._editForm.addControl('confirmPassword', this.fb.control(null, [Validators.required]));
        this._editForm.setValidators(matchPasswords);
        this._editForm.updateValueAndValidity();

        subscriber.next(new UserCompanyEditModel());
        subscriber.complete();
      });
    }
  };

  SaveData = (editModel: UserCompanyEditModel): Observable<boolean> => {
    let request: GenericRequest<UserCompanyPutInModel> =
      new GenericRequest<UserCompanyPutInModel>(UserCompanyPutInModel);
    request.data.userCompanyEdit = editModel;

    return this.accountService.UserCompanyPut(request).pipe(
      map(() => true), // Restituisce true in caso di successo
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return [false]; // Restituisce false in caso di errore
      })
    );
  };

  getRoler(): RolesModel[] {

    if (this._editModel && this._editModel.idUserCompany == 0) {
      return this.parameterService.Roles.filter(role => role.code == RoleCode.User);
    }

    return this.parameterService.Roles;
  }


  getRoles(): string[] {

    if (this._editModel) {
      const rolesPowerAdmin = this.parameterService.Roles.find(role => role.code == RoleCode.CompanyPowerAdmin);

      if (this._editModel.roles.includes(rolesPowerAdmin.name)) {
        return this.parameterService.Roles.filter(role => role.code == RoleCode.CompanyPowerAdmin )
          .map(role => role.name); 
      }
      else {
        return this.parameterService.Roles.filter(role => role.code == RoleCode.User ||
          role.code == RoleCode.CompanyAdmin)
          .map(role => role.name); 
      }
    }

    return [];
         

  }

  //toggleSelectionRole(roleName: string, event: any) {

  //  const existingEntry = this._editModel.roles.includes(roleName);

  //  if (existingEntry) {
  //    this._editModel.roles = this._editModel.roles.filter(x => x != roleName);
  //  } else {
  //    this._editModel.roles.push(roleName);
  //  }

  //}

  //isSelectedRole(roleName: string): boolean {
  //  return this._editModel.roles.includes(roleName);
  //}


}


const matchPasswords: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  const password = control.get('pw')?.value;
  const confirmPassword = control.get('confirmPassword')?.value;

  return password === confirmPassword ? null : { notMatching: true };
};
