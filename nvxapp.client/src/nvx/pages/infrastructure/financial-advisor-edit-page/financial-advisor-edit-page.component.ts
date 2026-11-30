import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { NavController, ModalController } from '@ionic/angular';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { FinancialAdvisorEditModel, FinancialAdvisorGetInModel, FinancialAdvisorPutInModel, FinancialAdvisorListInModel } from '../../../ClientServer-Service/Infrastructure/Account/Models/financial-advisor-model';
import { AccountService } from '../../../ClientServer-Service/Infrastructure/Account/account.service';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { map, catchError, of, Observable } from 'rxjs';
import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { StringHelperService } from '../../../Utility/infrastructure/string-helper.service';
import { TranslocoService } from '@jsverse/transloco';
import { RecordNavigazione, perDescrizione } from '../../../Utility/infrastructure/record-navigazione';



@Component({
  selector: 'app-financial-advisor-edit-page',
  templateUrl: './financial-advisor-edit-page.component.html',
  styleUrls: ['./financial-advisor-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class FinancialAdvisorEditPageComponent extends BasePageConfirmCancelComponent<FinancialAdvisorEditModel> {

  /** navigazione tra i record (stesso ordine della pagina elenco) */
  public readonly nav: RecordNavigazione;

  modifiedDescription: string | null = null;

  constructor(protected override navCtrl: NavController,
              protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              private stringHelperService: StringHelperService,
              private accountService: AccountService,
              private modalCtrl: ModalController,
              private transloco: TranslocoService)
  {

    super(navCtrl, userInterfaceService, fb);
    this.nav = new RecordNavigazione({
      modalCtrl, transloco: this.transloco,
      titolo: 'components.recordSelectorModal.titoli.consulente',
      loadItems: () => this.accountService.FinancialAdvisorList(new GenericRequest<FinancialAdvisorListInModel>(FinancialAdvisorListInModel)).pipe(
        map(res => [...(res.data?.financialAdvisorList ?? [])].sort(perDescrizione)
          .map(x => ({ id: x.idFinancialAdvisor, descrizione: x.descrizione ?? '' })))),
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

  get Title(): string { return this.transloco.translate('pages.financialAdvisorEdit.title'); }
  get EditForm(): FormGroup {
    return this.fb.group({
      
      descrizione: [null, [Validators.required, Validators.maxLength(20)]],
      disabled: [false],
      
    });
  }
    
  LoadData = (): Observable<FinancialAdvisorEditModel | null> => {
    const state = history.state;

    if (state && state.id) {
      let request: GenericRequest<FinancialAdvisorGetInModel> = new GenericRequest<FinancialAdvisorGetInModel>(FinancialAdvisorGetInModel);
      request.data.id = state.id;

      return this.accountService.FinancialAdvisorGet(request).pipe(
        map((res) => res.data.financialAdvisorEdit), // Estrae il dato richiesto
        catchError((error) => {
          console.error('Errore durante la chiamata API:', error);
          return of(null); // Restituisce null in caso di errore
        }),
        this.nav.afterLoad()
      );
    }
    else {
      return new Observable<FinancialAdvisorEditModel | null>((subscriber) => {

        //aggiunge campi solo per le new
        this._editForm.addControl('mail', this.fb.control(null, [Validators.required, Validators.email]));
        this._editForm.addControl('pw', this.fb.control(null, [Validators.required]));
        this._editForm.addControl('confirmPassword', this.fb.control(null, [Validators.required]));
        this._editForm.setValidators(matchPasswords);
        this._editForm.updateValueAndValidity();

        subscriber.next(new FinancialAdvisorEditModel()); 
        subscriber.complete();
      });
    }
  };
  
  SaveData = (editModel: FinancialAdvisorEditModel): Observable<boolean> => {
      let request: GenericRequest<FinancialAdvisorPutInModel> = 
        new GenericRequest<FinancialAdvisorPutInModel>(FinancialAdvisorPutInModel);
      request.data.financialAdvisorEdit = editModel;

      return this.accountService.FinancialAdvisorPut(request).pipe(
        map(() => true), // Restituisce true in caso di successo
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
      this.modifiedDescription = this.transloco.translate('pages.financialAdvisorEdit.usersWarning', { admin: userBase + "_Admin", powerAdmin: userBase + "_PowerAdmin" });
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
