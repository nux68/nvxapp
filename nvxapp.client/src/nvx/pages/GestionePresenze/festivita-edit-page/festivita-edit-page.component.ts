import { Component, ChangeDetectionStrategy } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { ModalController, NavController } from '@ionic/angular';
import { Observable, of } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { ParFestivitaService } from '../../../ClientServer-Service/GestionePresenze/Par_Festivita/par-festivita.service';
import { TranslocoService } from '@jsverse/transloco';
import { Par_Festivita_GetAllInModel, Par_Festivita_GetInModel, Par_Festivita_PutInModel, Par_FestivitaModel, TipoFestivita } from '../../../ClientServer-Service/GestionePresenze/Par_Festivita/Models/par-festivita-model';
import { ParametroNavigazione } from '../../../Utility/GestionePresenze/parametro-navigazione';
import { chiaveOrdineFestivita, quandoFestivita } from '../../../Utility/GestionePresenze/festivita-ordine';

@Component({
  selector: 'app-festivita-edit-page',
  templateUrl: './festivita-edit-page.component.html',
  styleUrls: ['./festivita-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class FestivitaEditPageComponent extends BasePageConfirmCancelComponent<Par_FestivitaModel> {

  public tipoFestivitaEnum = TipoFestivita;
  /** navigazione tra le festivita' (stesso ordine della lista: ricorrenti per mese e giorno, Pasquetta, date singole) */
  public readonly nav: ParametroNavigazione;

  constructor(
    protected override navCtrl: NavController,
    protected override userInterfaceService: UserInterfaceService,
    protected override fb: FormBuilder,
    private parFestivitaService: ParFestivitaService,
    private transloco: TranslocoService,
    private modalCtrl: ModalController
  ) {
    super(navCtrl, userInterfaceService, fb);
    this.nav = new ParametroNavigazione({
      modalCtrl, transloco,
      titolo: 'attendance.components.parametroSelectorModal.titoli.festivita',
      loadItems: () => this.parFestivitaService.GetAll(new GenericRequest<Par_Festivita_GetAllInModel>(Par_Festivita_GetAllInModel)).pipe(
        map(res => [...(res.data?.par_Festivita ?? [])]
          .sort((a, b) => chiaveOrdineFestivita(a).localeCompare(chiaveOrdineFestivita(b)))
          .map(f => ({ id: f.id, descrizione: f.descrizione, dettaglio: quandoFestivita(f, this.transloco) })))),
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

  get Title(): string { return this.transloco.translate('attendance.pages.festivitaEdit.title'); }

  get EditForm(): FormGroup {
    return this.fb.group({
      descrizione: [null, [Validators.required, Validators.maxLength(50)]],
      tipoFestivita: [TipoFestivita.DataRicorrente, [Validators.required]],
      data: [null, [Validators.required]],
    });
  }

  LoadData = (): Observable<Par_FestivitaModel | null> => {
    const request = new GenericRequest<Par_Festivita_GetInModel>(Par_Festivita_GetInModel);
    request.data.id = history.state?.id ?? 0;

    return this.parFestivitaService.Par_FestivitaGet(request).pipe(
      map((res) => res.data.par_Festivita),
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return of(null);
      }),
      this.nav.afterLoad()
    );
  };

  SaveData = (editModel: Par_FestivitaModel): Observable<boolean> => {
    // il selettore restituisce anche l'ora: si salva solo la data, senza fuso orario
    if (editModel.data)
      editModel.data = editModel.data.substring(0, 10) + 'T00:00:00';

    const request = new GenericRequest<Par_Festivita_PutInModel>(Par_Festivita_PutInModel);
    request.data.par_Festivita = editModel;

    return this.parFestivitaService.Par_FestivitaPut(request).pipe(
      map(() => true),
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return of(false);
      })
    );
  };
}
