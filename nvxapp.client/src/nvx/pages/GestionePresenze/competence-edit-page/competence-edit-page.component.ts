import { TranslocoService } from '@jsverse/transloco';
import { Component, ChangeDetectionStrategy } from '@angular/core';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { ModalController, NavController } from '@ionic/angular';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { Observable } from 'rxjs/internal/Observable';
import { map, catchError, of } from 'rxjs';
import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { StringHelperService } from '../../../Utility/infrastructure/string-helper.service';
import { ParameterService } from '../../../ClientServer-Service/Infrastructure/Parameter/parameter.service';
import { Par_CompetenzaModel, Par_CompetenzaGetInModel, Par_CompetenzaPutInModel } from '../../../ClientServer-Service/GestionePresenze/Par_Competenza/Models/par-competenza-model';
import { ParCompetenzaService } from '../../../ClientServer-Service/GestionePresenze/Par_Competenza/par-competenza.service';
import { RefresherService } from '../../../Utility/GestionePresenze/refresher.service';
import { ParTable, SharedParameterGestionePresenzeService } from '../../../shared/shared-parameter-gestione-presenze.service';
import { ParametroNavigazione, perDefaultEDescrizione } from '../../../Utility/GestionePresenze/parametro-navigazione';

@Component({
  selector: 'app-competence-edit-page',
  templateUrl: './competence-edit-page.component.html',
  styleUrls: ['./competence-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class CompetenceEditPageComponent extends BasePageConfirmCancelComponent<Par_CompetenzaModel> {

  /** navigazione tra le competenze (stesso ordine della lista: prima le predefinite, poi per descrizione) */
  public readonly nav: ParametroNavigazione;

  constructor(protected override navCtrl: NavController,
    protected override userInterfaceService: UserInterfaceService,
    protected override fb: FormBuilder,
    private parameterService: ParameterService,
    private stringHelperService: StringHelperService,
    private azCompetenzaService: ParCompetenzaService,
    private refresherService: RefresherService,
    private transloco: TranslocoService,
    private modalCtrl: ModalController,
    private sharedParameterGestionePresenzeService: SharedParameterGestionePresenzeService) {
    super(navCtrl, userInterfaceService, fb);
    this.nav = new ParametroNavigazione({
      modalCtrl, transloco,
      titolo: 'attendance.components.parametroSelectorModal.titoli.competenza',
      loadItems: () => of([...(this.sharedParameterGestionePresenzeService.Par_Competenza ?? [])].sort(perDefaultEDescrizione)
        .map(c => ({ id: c.id, descrizione: c.descrizione }))),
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

  get Title(): string { return this.transloco.translate('attendance.pages.competenceEdit.title'); }
  get EditForm(): FormGroup {
    return this.fb.group({
      descrizione: [null, [Validators.required, Validators.maxLength(50)]],
      //codice: [null, [Validators.required, Validators.maxLength(5)]],
      //backgroundColor: [null, []],
      textColor: [null, []],
    });
  }

  LoadData = (): Observable<Par_CompetenzaModel | null> => {
    const state = history.state;
    if (state && state.id) {
      let request: GenericRequest<Par_CompetenzaGetInModel> = new GenericRequest<Par_CompetenzaGetInModel>(Par_CompetenzaGetInModel);
      request.data.id = state.id;
      return this.azCompetenzaService.Par_CompetenzaGet(request).pipe(
        map((res) => res.data.par_Competenza),
        catchError((error) => {
          console.error('Errore durante la chiamata API:', error);
          return of(null);
        }),
        this.nav.afterLoad()
      );
    } else {
      return new Observable<Par_CompetenzaModel | null>((subscriber) => {
        this._editForm.setValidators(matchData);
        this._editForm.updateValueAndValidity();
        subscriber.next(new Par_CompetenzaModel());
        subscriber.complete();
      });
    }
  };

  SaveData = (editModel: Par_CompetenzaModel): Observable<boolean> => {
    let request: GenericRequest<Par_CompetenzaPutInModel> =
      new GenericRequest<Par_CompetenzaPutInModel>(Par_CompetenzaPutInModel);
    request.data.par_Competenza = editModel;
    return this.azCompetenzaService.Par_CompetenzaPut(request).pipe(
      map(() => {
        this.refresherService.SharedParameterGestionePresenze_triggerRefresh(ParTable.Par_Competenza);
        return true;
      }),
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return [false];
      })
    );
  };
}

const matchData: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  return null;
};
