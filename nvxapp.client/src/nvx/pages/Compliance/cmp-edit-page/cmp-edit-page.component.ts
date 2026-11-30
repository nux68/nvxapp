import { Component, ChangeDetectionStrategy } from '@angular/core';
import { ModalController, NavController } from '@ionic/angular';
import { FormBuilder, FormGroup, ValidatorFn, Validators } from '@angular/forms';
import { TranslocoService } from '@jsverse/transloco';
import { Observable, catchError, map, of, switchMap } from 'rxjs';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { CmpService } from '../../../ClientServer-Service/Compliance/cmp.service';
import * as M from '../../../ClientServer-Service/Compliance/Models/cmp-model';
import { CMP_SEZIONI, CmpCampo, CmpSezione, cmpValore } from '../../../Utility/Compliance/cmp-sezioni';
import { ButtonItem, UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { RecordSelectorItem } from '../../../shared/components/infrastructure/record-selector-modal/record-selector-modal.component';
import { CollectionDialogService } from '../../../shared/components/infrastructure/generic-dialog/collection-dialog.service';
import { LanguageService } from '../../../Utility/infrastructure/language.service';
import { RecordNavigazione } from '../../../Utility/infrastructure/record-navigazione';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';

/*
 Modifica di un elemento di Compliance (ANALISI_COMPLIANCE_APPLICATIVO.md): la sezione (stato di navigazione "sezione") dice quali
 campi mostrare (cmp-sezioni.ts). Stato: { sezione, item, idCompany } dalla pagina elenco (idCompany solo lato studio).
 Le tabelle di scelta (dipendenti, mansioni, DPI, sedi) arrivano da Cmp_Lookup; i dati sanitari delle visite si vedono e si
 scrivono solo se l'utente e' abilitato (il server li ignora negli altri casi). Cancella per gli elementi gia' salvati.
*/
@Component({
  selector: 'app-cmp-edit-page',
  templateUrl: './cmp-edit-page.component.html',
  styleUrls: ['./cmp-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class CmpEditPageComponent extends BasePageConfirmCancelComponent<any> {

  public sezione: CmpSezione = CMP_SEZIONI['formazione'];
  public campi: CmpCampo[] = [];
  public lookup: M.CmpLookupOutModel | null = null;
  private idCompany: number | null = null;

  /** navigazione tra gli elementi della sezione (stesso ordine e stessi criteri della pagina elenco) */
  public readonly nav: RecordNavigazione;
  /** elementi della sezione letti per la navigazione, per id (il record si ricarica da qui o dal server) */
  private righe = new Map<string, M.CmpRiga>();
  /** dopo un cambio di elemento il record si rilegge dal server, non dallo stato della cronologia */
  private rileggi = false;

  constructor(protected override navCtrl: NavController,
              protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              private service: CmpService,
              private transloco: TranslocoService,
              modalCtrl: ModalController,
              private languageService: LanguageService) {
    super(navCtrl, userInterfaceService, fb);
    const pagina = this;
    this.nav = new RecordNavigazione({
      modalCtrl, transloco: this.transloco,
      // la sezione si conosce solo a pagina aperta: il titolo si legge quando serve
      get titolo() { return 'cmp.sections.' + pagina.sezione.key; },
      loadItems: () => this.leggiRighe().pipe(map(righe => this.perNavigazione(righe))),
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

  /** elementi della sezione, come li legge la pagina elenco (stessa area/azienda, stesso ordine del server) */
  private leggiRighe(): Observable<M.CmpRiga[]> {
    const request = new GenericRequest<M.CmpListInModel>(M.CmpListInModel);
    request.data.idCompany = this.idCompany;
    return this.service.List(this.sezione.api, this.sezione.server, request).pipe(
      map(res => res.success && res.data ? res.data.items : []));
  }

  /** come nell'elenco con "mostra disattivate" spento: restano fuori rinnovati, non attivi e chiusi (tranne quello aperto) */
  private perNavigazione(righe: M.CmpRiga[]): RecordSelectorItem[] {
    this.righe = new Map(righe.map(r => [String(r.id), r]));
    const corrente = this.nav.currentId;
    const locale = this.languageService.locale;
    const titolo = this.sezione.colonne.find(c => c.mobile === 'title') ?? this.sezione.colonne[0];
    const dettaglio = this.sezione.colonne.find(c => c.mobile === 'subtitle');
    return righe
      .filter(r => (!r.rinnovata && r['attivo'] !== false && !r['chiusa']) || (corrente !== null && String(r.id) === String(corrente)))
      .map(r => ({
        id: r.id,
        descrizione: titolo ? cmpValore(titolo, r, this.transloco, locale) : String(r.id),
        dettaglio: dettaglio ? cmpValore(dettaglio, r, this.transloco, locale) : undefined
      }));
  }

  get Title(): string {
    return this.transloco.translate('cmp.sections.' + this.sezione.key) + (this._editModel?.id ? '' : ' - ' + this.transloco.translate('cmp.pages.edit.new'));
  }

  // il form si costruisce dai campi della sezione (letta dallo stato di navigazione prima di LoadData)
  get EditForm(): FormGroup {
    const state = history.state ?? {};
    this.sezione = CMP_SEZIONI[state.sezione] ?? CMP_SEZIONI['formazione'];
    this.idCompany = state.idCompany ?? null;
    this.campi = this.sezione.campi;
    const controlli: Record<string, any> = {};
    for (const c of this.campi) {
      const v: ValidatorFn[] = [];
      if (c.required && c.tipo !== 'toggle') v.push(Validators.required);
      if (c.max && (c.tipo === 'text' || c.tipo === 'textarea')) v.push(Validators.maxLength(c.max));
      if (c.min !== undefined && c.tipo === 'number') v.push(Validators.min(c.min));
      controlli[c.key] = [c.tipo === 'toggle' ? false : null, v];
    }
    return this.fb.group(controlli);
  }

  LoadData = (): Observable<any> => {
    const state = history.state ?? {};
    // dopo un cambio di elemento (navigatore) il record si rilegge dal server
    if (this.rileggi && state.id) {
      this.rileggi = false;
      return this.leggiRighe().pipe(
        map(righe => {
          this.righe = new Map(righe.map(r => [String(r.id), r]));
          return this.righe.get(String(state.id)) ?? null;
        }),
        catchError(() => of(this.righe.get(String(state.id)) ?? null)),
        switchMap(riga => this.caricaElemento({ ...(riga ?? state.item) })),
        this.nav.afterLoad());
    }
    return this.caricaElemento({ ...(state.item ?? this.sezione.nuovo?.() ?? { id: 0 }) }).pipe(this.nav.afterLoad());
  };

  private caricaElemento(item: any): Observable<any> {
    // nei campi data solo il giorno (yyyy-MM-dd), nei campi data e ora fino ai minuti
    for (const c of this.campi) {
      if (c.tipo === 'date' && item[c.key]) item[c.key] = String(item[c.key]).substring(0, 10);
      if (c.tipo === 'datetime' && item[c.key]) item[c.key] = String(item[c.key]).substring(0, 16);
    }
    // la cancellazione si fa dall'elenco (menu "altre azioni")
    this.buttonbar = [this.btnConfirm, this.btnCancel];

    if (!this.campi.some(c => c.lookup) && this.sezione.key !== 'visite')
      return of(item);
    const request = new GenericRequest<M.CmpListInModel>(M.CmpListInModel);
    request.data.idCompany = this.idCompany;
    return this.service.Lookup(request).pipe(
      map(res => {
        this.lookup = res.success && res.data ? res.data : null;
        // dati sanitari: solo per gli abilitati
        this.campi = this.sezione.campi.filter(c => !c.sanitario || !!this.lookup?.permessi.sanitario);
        return item;
      }),
      catchError(() => of(item)));
  }

  /** voci di una select da tabella: le non attive solo se gia' scelte */
  voci(c: CmpCampo): M.CmpVoceModel[] {
    const elenco: M.CmpVoceModel[] = (this.lookup as any)?.[c.lookup!] ?? [];
    const scelto = this._editForm?.get(c.key)?.value;
    return elenco.filter(v => v.attivo || v.id === scelto);
  }

  SaveData = (editModel: any): Observable<boolean> => {
    const item: any = { ...editModel };
    for (const c of this.sezione.campi) {
      const v = item[c.key];
      if (c.tipo === 'number')
        item[c.key] = v === null || v === undefined || v === '' ? null : Number(v);
      else if (c.tipo === 'date' || c.tipo === 'datetime')
        item[c.key] = v ? (c.tipo === 'datetime' && String(v).length === 16 ? v + ':00' : v) : null;
      else if (c.tipo === 'select' && c.lookup && (v === '' || v === undefined))
        item[c.key] = null;
      else if ((c.tipo === 'text' || c.tipo === 'textarea') && typeof v === 'string' && v.trim() === '')
        item[c.key] = null;
    }
    const request = new GenericRequest<M.CmpPutInModel>(M.CmpPutInModel);
    request.data.item = item;
    request.data.idCompany = this.idCompany;
    return this.service.Put(this.sezione.api, this.sezione.server, request).pipe(map(res => res.success), catchError(() => of(false)));
  };

  // in caso di errore si resta sulla pagina
  override AfterSave(saved: boolean): void {
    if (this.nav.handleAfterSave(saved)) return;
    if (saved) this.navCtrl.back();
  }

}
