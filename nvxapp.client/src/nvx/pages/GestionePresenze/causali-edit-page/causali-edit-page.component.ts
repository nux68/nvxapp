import { TranslocoService } from '@jsverse/transloco';
import { Component, ChangeDetectionStrategy } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { ModalController, NavController } from '@ionic/angular';
import { Observable, of } from 'rxjs';
import { map, catchError } from 'rxjs/operators';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { Par_CausaliGetInModel, Par_CausaliModel, Par_CausaliPutInModel, TipoValore } from '../../../ClientServer-Service/GestionePresenze/Par_Causali/Models/par-causali-model';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { ParCausaliService } from '../../../ClientServer-Service/GestionePresenze/Par_Causali/par-causali.service';
import { RefresherService } from '../../../Utility/GestionePresenze/refresher.service';
import { UserNavigationService } from '../../../Utility/infrastructure/user-navigation.service';
import { ParTable, SharedParameterGestionePresenzeService } from '../../../shared/shared-parameter-gestione-presenze.service';
import { ParametroNavigazione, perDescrizione } from '../../../Utility/GestionePresenze/parametro-navigazione';

@Component({
  selector: 'app-causali-edit-page',
  templateUrl: './causali-edit-page.component.html',
  styleUrls: ['./causali-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class CausaliEditPageComponent extends BasePageConfirmCancelComponent<Par_CausaliModel> {

  public readonly TipoValore = TipoValore;
  /** navigazione tra le causali (stesso ordine della lista: per descrizione) */
  public readonly nav: ParametroNavigazione;

  constructor(
    protected override navCtrl: NavController,
    protected override userInterfaceService: UserInterfaceService,
    protected override fb: FormBuilder,
    private parCausaliService: ParCausaliService,
    private refresherService: RefresherService,
    private userNavigationService: UserNavigationService,
    private transloco: TranslocoService,
    private modalCtrl: ModalController,
    private sharedParameterGestionePresenzeService: SharedParameterGestionePresenzeService
  ) {
    super(navCtrl, userInterfaceService, fb);
    this.nav = new ParametroNavigazione({
      modalCtrl, transloco,
      titolo: 'attendance.components.parametroSelectorModal.titoli.causale',
      loadItems: () => of([...(this.sharedParameterGestionePresenzeService.Par_Causali ?? [])].sort(perDescrizione)
        .map(c => ({ id: c.id, descrizione: c.descrizione, dettaglio: c.codice }))),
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

  get Title(): string { return this.transloco.translate('attendance.pages.causaliEdit.title'); }

  get EditForm(): FormGroup {
    return this.fb.group({
      descrizione: [null, [Validators.required, Validators.maxLength(50)]],
      codice: [null, [Validators.required, Validators.maxLength(5)]],
      // ore oppure importo: il server non lo lascia cambiare se la causale e' gia' usata
      tipo: [TipoValore.Orario, [Validators.required]],
    });
  }

  LoadData = (): Observable<Par_CausaliModel | null> => {
    const state = history.state;

    if (state && state.id) {
      let request = new GenericRequest<Par_CausaliGetInModel>(Par_CausaliGetInModel);
      request.data.id = state.id;

      return this.parCausaliService.Par_CausaliGet(request).pipe(
        map((res) => res.data.par_Causale),
        catchError((error) => {
          console.error('Errore durante la chiamata API:', error);
          return of(null);
        }),
        this.nav.afterLoad()
      );
    } else {
      return new Observable<Par_CausaliModel | null>((subscriber) => {
        subscriber.next(new Par_CausaliModel());
        subscriber.complete();
      });
    }
  };

  SaveData = (editModel: Par_CausaliModel): Observable<boolean> => {
    let request = new GenericRequest<Par_CausaliPutInModel>(Par_CausaliPutInModel);
    request.data.par_Causale = editModel;

    return this.parCausaliService.Par_CausaliPut(request).pipe(
      map(() => {
        this.refresherService.SharedParameterGestionePresenze_triggerRefresh(ParTable.Par_Causali);
        return true;
      }),
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return of(false);
      })
    );
  };
}
