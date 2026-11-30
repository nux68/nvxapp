import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { NavController, ModalController } from '@ionic/angular';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { AccountService } from '../../../ClientServer-Service/Infrastructure/Account/account.service';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { map, catchError, of, Observable } from 'rxjs';
import { CompanyEditModel, CompanyGetInModel, CompanyPutInModel, CompanyListInModel } from '../../../ClientServer-Service/Infrastructure/Account/Models/company-model';
import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { StringHelperService } from '../../../Utility/infrastructure/string-helper.service';
import { AuthService } from '../../../Utility/infrastructure/auth.service';
import { TranslocoService } from '@jsverse/transloco';
import { RecordNavigazione, perDescrizione } from '../../../Utility/infrastructure/record-navigazione';

@Component({
  selector: 'app-company-edit-page',
  templateUrl: './company-edit-page.component.html',
  styleUrls: ['./company-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone:false
})  
export class CompanyEditPageComponent extends BasePageConfirmCancelComponent<CompanyEditModel> {

  /** navigazione tra i record (stesso ordine della pagina elenco) */
  public readonly nav: RecordNavigazione;

  modifiedDescription: string | null = null;

  constructor(protected override navCtrl: NavController,
    protected override userInterfaceService: UserInterfaceService,
    protected override fb: FormBuilder,
    private stringHelperService: StringHelperService,
    private authService: AuthService,
    private accountService: AccountService,
    private modalCtrl: ModalController,
    private transloco: TranslocoService) {

    super(navCtrl, userInterfaceService, fb);
    this.nav = new RecordNavigazione({
      modalCtrl, transloco: this.transloco,
      titolo: 'components.recordSelectorModal.titoli.azienda',
      loadItems: () => this.accountService.CompanyList(new GenericRequest<CompanyListInModel>(CompanyListInModel)).pipe(
        map(res => [...(res.data?.companyList ?? [])].sort(perDescrizione)
          .map(x => ({ id: x.idCompany, descrizione: x.descrizione ?? '' })))),
      form: () => this._editForm, model: () => this._editModel,
      save: () => this.ButtonConfirmClickEv({}),
      reload: () => this.ionViewWillEnter()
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

  get Title(): string { return this.transloco.translate('pages.companyEdit.title'); }
  get EditForm(): FormGroup {
    return this.fb.group({

      descrizione: [null, [Validators.required, Validators.maxLength(20)]],
      disabled: [false],

    });
  }

  LoadData = (): Observable<CompanyEditModel | null> => {
    const state = history.state;

    if (state && state.id) {
      let request: GenericRequest<CompanyGetInModel> = new GenericRequest<CompanyGetInModel>(CompanyGetInModel);
      request.data.id = state.id;

      return this.accountService.CompanyGet(request).pipe(
        map((res) => res.data.companyEdit), // Estrae il dato richiesto
        catchError((error) => {
          console.error('Errore durante la chiamata API:', error);
          return of(null); // Restituisce null in caso di errore
        }),
        this.nav.afterLoad()
      );
    }
    else {
      //aggiunge campi solo per le new
      this._editForm.addControl('mail', this.fb.control(null, [Validators.required, Validators.email]));
      this._editForm.addControl('pw', this.fb.control(null, [Validators.required]));
      this._editForm.addControl('confirmPassword', this.fb.control(null, [Validators.required]));
      this._editForm.setValidators(matchPasswords);
      this._editForm.updateValueAndValidity();

      // azienda nuova (id 0): il server restituisce l'elenco degli applicativi, tutti non attivi
      let request: GenericRequest<CompanyGetInModel> = new GenericRequest<CompanyGetInModel>(CompanyGetInModel);
      request.data.id = 0;

      return this.accountService.CompanyGet(request).pipe(
        map((res) => res.data?.companyEdit ?? new CompanyEditModel()),
        catchError((error) => {
          console.error('Errore durante la chiamata API:', error);
          return of(new CompanyEditModel());
        })
      );
    }
  };

  SaveData = (editModel: CompanyEditModel): Observable<boolean> => {
    let request: GenericRequest<CompanyPutInModel> =
      new GenericRequest<CompanyPutInModel>(CompanyPutInModel);
    request.data.companyEdit = editModel;

    return this.accountService.CompanyPut(request).pipe(
      map(() => {
        this.authService.forceRolesEmission(); // Forza l'emissione dei ruoli per aggiornare i parametri
        return true;
      }), // Restituisce true in caso di successo
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return [false]; // Restituisce false in caso di errore
      })
    );
  };

  UpdateDescription() {
    const descrizione = this._editForm.get('descrizione')?.value;

    if (descrizione) {
      const userBase = this.stringHelperService.removeSpecialCharacters(descrizione);
      this.modifiedDescription = this.transloco.translate('pages.companyEdit.usersWarning', { admin: userBase + "_Admin", powerAdmin: userBase + "_PowerAdmin" });
    } else {
      this.modifiedDescription = null;
    }
  }



}

const matchPasswords: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  const password = control.get('pw')?.value;
  const confirmPassword = control.get('confirmPassword')?.value;

  return password === confirmPassword ? null : { notMatching: true };
};

