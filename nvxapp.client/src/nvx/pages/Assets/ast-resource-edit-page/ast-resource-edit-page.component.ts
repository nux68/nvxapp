import { Component, ChangeDetectionStrategy } from '@angular/core';
import { ModalController, NavController } from '@ionic/angular';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { TranslocoService } from '@jsverse/transloco';
import { Observable, catchError, map, of } from 'rxjs';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { AstService } from '../../../ClientServer-Service/Assets/ast.service';
import * as F from '../../../ClientServer-Service/Assets/Models/ast-flotta-model';
import * as P from '../../../ClientServer-Service/Assets/Models/ast-prenotazioni-model';
import { astNumero } from '../../../Utility/Assets/ast-format.service';
import { RecordNavigazione } from '../../../Utility/infrastructure/record-navigazione';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';

@Component({
  selector: 'app-ast-resource-edit-page',
  templateUrl: './ast-resource-edit-page.component.html',
  styleUrls: ['./ast-resource-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
// Risorsa prenotabile (CompanyPowerAdmin): tipo, descrizione, sede; capienza per le sale, veicolo in pool per le auto
export class AstResourceEditPageComponent extends BasePageConfirmCancelComponent<P.AstRisorsaModel> {

  private item: P.AstRisorsaModel | null = null;
  public sedi: F.AstLookupModel[] = [];
  public veicoli: F.AstLookupModel[] = [];
  public readonly tipi = [0, 1, 2];

  /** navigazione tra le risorse (stesso ordine e stessi criteri della pagina elenco) */
  public readonly nav: RecordNavigazione;
  /** dopo un cambio di risorsa il record si rilegge dal server, non dallo stato della cronologia */
  private rileggi = false;

  constructor(protected override navCtrl: NavController,
              protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              private service: AstService,
              private transloco: TranslocoService,
              modalCtrl: ModalController) {
    super(navCtrl, userInterfaceService, fb);
    const st = history.state ?? {};
    this.item = st.item ?? null;
    this.sedi = st.sedi ?? [];
    this.veicoli = st.veicoli ?? [];
    this.nav = new RecordNavigazione({
      modalCtrl, transloco: this.transloco,
      titolo: 'ast.nav.risorsa',
      // come l'elenco con "mostra non attive" spento (ordine del server): restano fuori le non attive, tranne quella aperta
      loadItems: () => this.leggi().pipe(map(res => (res?.risorsa ?? [])
        .filter(r => r.attiva || String(r.id) === String(this.nav.currentId))
        .map(r => ({ id: r.id, descrizione: r.descrizione, dettaglio: r.sede ?? undefined })))),
      form: () => this._editForm, model: () => this._editModel,
      save: () => this.ButtonConfirmClickEv({}),
      reload: () => this.ionViewWillEnter(),
      resetOnNavigate: () => { this.rileggi = true; }
    });
  }

  override ionViewWillEnter() {
    this.nav.enter();
    super.ionViewWillEnter();
  }

  private leggi(): Observable<P.AstRisorsaListOutModel | null> {
    const request = new GenericRequest<P.AstRisorsaListInModel>(P.AstRisorsaListInModel);
    request.data.tutte = true;
    return this.service.RisorsaList(request).pipe(map(res => res.success ? res.data : null));
  }

  get Title(): string { return this.transloco.translate(this.item?.id ? 'ast.pages.resourceEdit.title' : 'ast.pages.resourceEdit.titleNew'); }

  get EditForm(): FormGroup {
    return this.fb.group({
      tipo: [0],
      descrizione: [null, [Validators.required, Validators.maxLength(100)]],
      idAz_Sedi: [null],
      capienza: [null],
      idAst_Veicolo: [null],
      attiva: [true],
      richiedeApprovazione: [false],
      note: [null, [Validators.maxLength(500)]],
    });
  }

  LoadData = (): Observable<P.AstRisorsaModel> => {
    if (this.rileggi) {
      this.rileggi = false;
      const id = history.state?.id;
      return this.leggi().pipe(
        catchError(() => of(null)),
        map(res => {
          const riga = res?.risorsa.find(r => String(r.id) === String(id));
          if (res && riga) {
            this.item = riga;
            this.sedi = res.sede;
            this.veicoli = res.veicoloPool;
          }
          return { ...new P.AstRisorsaModel(), ...(this.item ?? {}) };
        }),
        this.nav.afterLoad());
    }
    return of({ ...new P.AstRisorsaModel(), ...(this.item ?? {}) }).pipe(this.nav.afterLoad());
  };

  SaveData = (m: P.AstRisorsaModel): Observable<boolean> => {
    const request = new GenericRequest<P.AstRisorsaPutInModel>(P.AstRisorsaPutInModel);
    request.data.risorsa = { ...m, id: this.item?.id ?? 0, capienza: astNumero(m.capienza) };
    return this.service.RisorsaPut(request).pipe(map(res => res.success), catchError(() => of(false)));
  };

  override AfterSave(saved: boolean): void {
    if (this.nav.handleAfterSave(saved)) return;
    if (saved) this.navCtrl.back();
  }
}
