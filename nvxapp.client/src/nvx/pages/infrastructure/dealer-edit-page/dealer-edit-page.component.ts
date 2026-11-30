import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { NavController, ModalController } from '@ionic/angular';
import { ButtonItem, UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { AccountService } from '../../../ClientServer-Service/Infrastructure/Account/account.service';
import { DealerEditModel, DealerGetInModel, DealerListInModel, DealerPutInModel } from '../../../ClientServer-Service/Infrastructure/Account/Models/dealer-model';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Observable, map, catchError, of } from 'rxjs';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { StringHelperService } from '../../../Utility/infrastructure/string-helper.service';
import { TranslocoService } from '@jsverse/transloco';
import { RecordNavigazione, perDescrizione } from '../../../Utility/infrastructure/record-navigazione';

@Component({
  selector: 'app-dealer-edit-page',
  templateUrl: './dealer-edit-page.component.html',
  styleUrls: ['./dealer-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
}) 
export class DealerEditPageComponent extends BasePageConfirmCancelComponent<DealerEditModel> {

  /** navigazione tra i record (stesso ordine della pagina elenco) */
  public readonly nav: RecordNavigazione;

  modifiedDescription: string | null = null;

  constructor(protected override navCtrl: NavController,
              protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              private stringHelperService: StringHelperService,
              private accountService: AccountService,
              private modalCtrl: ModalController,
              private transloco: TranslocoService) {

    super(navCtrl, userInterfaceService, fb);
    this.nav = new RecordNavigazione({
      modalCtrl, transloco: this.transloco,
      titolo: 'components.recordSelectorModal.titoli.rivenditore',
      loadItems: () => this.accountService.DealerList(new GenericRequest<DealerListInModel>(DealerListInModel)).pipe(
        map(res => [...(res.data?.dealerList ?? [])].sort(perDescrizione)
          .map(x => ({ id: x.idDealer, descrizione: x.descrizione ?? '' })))),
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

  get Title(): string { return this.transloco.translate('pages.dealerEdit.title'); }
  get EditForm(): FormGroup {
    return this.
      fb.group({

      descrizione: [null, [Validators.required, Validators.maxLength(20)]],
      disabled: [false],
      // vuota = trattenuta generale (ANALISI_INFRASTRUCTURE_PAGAMENTI_CENTRI.md)
      percentualePiattaforma: [null, [Validators.min(0), Validators.max(100)]],

    });
  }

  LoadData = (): Observable<DealerEditModel | null> => {
    const state = history.state;

    if (state && state.id) {
      let request: GenericRequest<DealerGetInModel> = new GenericRequest<DealerGetInModel>(DealerGetInModel);
      request.data.id = state.id;

      return this.accountService.DealerGet(request).pipe(
        map((res) => res.data.dealerEdit), // Estrae il dato richiesto
        catchError((error) => {
          console.error('Errore durante la chiamata API:', error);
          return of(null); // Restituisce null in caso di errore
        }),
        this.nav.afterLoad()
      );
    }
    else {
      return new Observable<DealerEditModel | null>((subscriber) => {

        //aggiunge campi solo per le new
        this._editForm.addControl('mail', this.fb.control(null, [Validators.required, Validators.email]));
        this._editForm.addControl('pw', this.fb.control(null, [Validators.required]));
        this._editForm.addControl('confirmPassword', this.fb.control(null, [Validators.required]));
        this._editForm.setValidators(matchPasswords);
        this._editForm.updateValueAndValidity();

        subscriber.next(new DealerEditModel());
        subscriber.complete();
      });
    }
  };

  SaveData = (editModel: DealerEditModel): Observable<boolean> => {
    let request: GenericRequest<DealerPutInModel> =
      new GenericRequest<DealerPutInModel>(DealerPutInModel);
    const perc = editModel.percentualePiattaforma as any;
    request.data.dealerEdit = {
      ...editModel,
      percentualePiattaforma: perc === null || perc === undefined || perc === '' ? null : Number(perc)
    };
    
    return this.accountService.DealerPut(request).pipe(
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
      this.modifiedDescription = this.transloco.translate('pages.dealerEdit.usersWarning', { admin: userBase + "_Admin", powerAdmin: userBase + "_PowerAdmin" });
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
