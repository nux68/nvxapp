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

import { UserCompanyEditModel, UserCompanyGetInModel, UserCompanyPutInModel } from '../../../ClientServer-Service/Infrastructure/Account/Models/user-company-model';
import { UserDealerGetInModel, UserDealerEditModel, UserDealerPutInModel, UserDealerListInModel, UserDealerListModel } from '../../../ClientServer-Service/Infrastructure/Account/Models/user-dealer-model';
import { RoleCode } from '../../../ClientServer-Service/Infrastructure/Account/Models/user-roles-model';
import { RecordNavigazione } from '../../../Utility/infrastructure/record-navigazione';

@Component({
  selector: 'app-user-dealer-edit-page',
  templateUrl: './user-dealer-edit-page.component.html',
  styleUrls: ['./user-dealer-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone:false
})//UserDealerEditPageComponent
export class UserDealerEditPageComponent extends BasePageConfirmCancelComponent<UserDealerEditModel> {

  /** navigazione tra i record (stesso ordine della pagina elenco) */
  public readonly nav: RecordNavigazione;

  /** stesso ordine della pagina elenco: ruolo decrescente, poi descrizione */
  private readonly perRuolo = (a: UserDealerListModel, b: UserDealerListModel): number => {
    const roleA = this.parameterService.Roles.find(role => role.id === a.roleId)?.code || 0;
    const roleB = this.parameterService.Roles.find(role => role.id === b.roleId)?.code || 0;
    return roleB !== roleA ? roleB - roleA : (a.descrizione ?? '').localeCompare(b.descrizione ?? '');
  };

  modifiedDescription: string | null = null;

  constructor(protected override navCtrl: NavController,
    protected override userInterfaceService: UserInterfaceService,
    protected override fb: FormBuilder,
    private parameterService: ParameterService,
    private stringHelperService: StringHelperService,
    private accountService: AccountService,
    private modalCtrl: ModalController,
    private transloco: TranslocoService) {

    super(navCtrl, userInterfaceService, fb);
    this.nav = new RecordNavigazione({
      modalCtrl, transloco: this.transloco,
      titolo: 'components.recordSelectorModal.titoli.utente',
      loadItems: () => this.accountService.UserDealerList(new GenericRequest<UserDealerListInModel>(UserDealerListInModel)).pipe(
        map(res => [...(res.data?.userDealerList ?? [])].sort(this.perRuolo)
          .map(x => ({ id: x.idUserDealer, descrizione: x.descrizione ?? '', dettaglio: this.parameterService.Roles.find(r => r.id === x.roleId)?.name ?? null })))),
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

  get Title(): string { return this.transloco.translate('pages.userDealerEdit.title'); }
  get EditForm(): FormGroup {
    return this.fb.group({

      descrizione: [null, [Validators.required, Validators.maxLength(50)]],
      disabled: [false],
      roleId: [null, [Validators.required]],

    });
  }

  LoadData = (): Observable<UserDealerEditModel | null> => {
    const state = history.state;


    if (state && state.id) {
      let request: GenericRequest<UserDealerGetInModel> = new GenericRequest<UserDealerGetInModel>(UserDealerGetInModel);
      request.data.id = state.id;

      return this.accountService.UserDealerGet(request).pipe(
        map((res) => res.data.userDealerEdit), // Estrae il dato richiesto
        catchError((error) => {
          console.error('Errore durante la chiamata API:', error);
          return of(null); // Restituisce null in caso di errore
        }),
        this.nav.afterLoad()
      );
    }
    else {
      return new Observable<UserDealerEditModel | null>((subscriber) => {
        //aggiunge campi solo per le new
        this._editForm.addControl('mail', this.fb.control(null, [Validators.required, Validators.email]));
        this._editForm.addControl('pw', this.fb.control(null, [Validators.required]));
        this._editForm.addControl('confirmPassword', this.fb.control(null, [Validators.required]));
        this._editForm.setValidators(matchPasswords);
        this._editForm.updateValueAndValidity();

        subscriber.next(new UserDealerEditModel());
        subscriber.complete();
      });
    }
  };

  SaveData = (editModel: UserDealerEditModel): Observable<boolean> => {
    let request: GenericRequest<UserDealerPutInModel> =
      new GenericRequest<UserDealerPutInModel>(UserDealerPutInModel);
    request.data.userDealerEdit = editModel;

    return this.accountService.UserDealerPut(request).pipe(
      map(() => true), // Restituisce true in caso di successo
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return [false]; // Restituisce false in caso di errore
      })
    );
  };

  getRoler(): RolesModel[] {

    if (this._editModel && this._editModel.idUserDealer == 0) {
      return this.parameterService.Roles.filter(role => (role.code == RoleCode.DealerAdmin || role.code == RoleCode.DealerPowerAdmin));
    }

    return this.parameterService.Roles;
  }




}


const matchPasswords: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  const password = control.get('pw')?.value;
  const confirmPassword = control.get('confirmPassword')?.value;

  return password === confirmPassword ? null : { notMatching: true };
};

