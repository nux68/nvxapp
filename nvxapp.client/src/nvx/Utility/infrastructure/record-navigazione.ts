import { FormGroup } from '@angular/forms';
import { ModalController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { MonoTypeOperatorFunction, Observable, firstValueFrom, tap } from 'rxjs';
import { RecordNavigatorEvent, RecordNavigatorId } from '../../shared/components/infrastructure/record-navigator/record-navigator.component';
import { RecordSelectorItem, RecordSelectorModalComponent, RecordSelectorResult } from '../../shared/components/infrastructure/record-selector-modal/record-selector-modal.component';

/*
 Navigazione tra i record (indietro / avanti / vai a) nelle pagine di modifica di un record che ha una pagina elenco (comune a tutti gli applicativi).
 Raccoglie il codice che ogni pagina altrimenti ripeterebbe: elenco degli id, dialog di scelta, riconoscimento delle
 modifiche non salvate (fotografia di form + modello + liste interne), salvataggio che resta sulla pagina, cambio di
 record senza accumulare la cronologia. Usa il componente comune app-record-navigator.

 Come si usa in una pagina che deriva da BasePageConfirmCancelComponent<T> (il record e' in history.state.id):

   1. nel costruttore, dopo super(...):
        this.nav = new RecordNavigazione({
          modalCtrl, transloco,
          titolo: 'chiave.di.traduzione.del.titolo',
          loadItems: () => of(ordinati come la lista, mappati in { id, descrizione, dettaglio }),
          form: () => this._editForm, model: () => this._editModel,
          extraState: () => [this.righe],     // solo se la pagina ha liste modificate fuori dal form
          save: () => this.ButtonConfirmClickEv({}),
          reload: () => this.ionViewWillEnter(),
          resetOnNavigate: () => { ... }      // azzera lo stato "del record" (risultati di prove, ecc.)
        });
   2. ionViewWillEnter: this.nav.enter() prima di super.ionViewWillEnter()
   3. LoadData: aggiungere this.nav.afterLoad() in coda alla pipe, dopo il catchError
   4. AfterSave: if (this.nav.handleAfterSave(saved)) return;   (poi il comportamento di prima)
   5. html:
        <app-page-buttonbar [buttonbar]="buttonbar">
          @if (nav.visible) {
            <app-record-navigator [ids]="nav.ids" [currentId]="nav.currentId" [pick]="nav.pick" [isDirty]="nav.isDirty"
              [save]="nav.saveAndStay" [disabled]="nav.loading" (navigate)="nav.onNavigate($event)"></app-record-navigator>
          }
        </app-page-buttonbar>

 Il navigatore compare solo in modifica di un record esistente (id valorizzato, non una duplicazione); gli id possono essere numeri o stringhe (es. GUID) e con almeno 2 record.
 L'ordine di loadItems deve essere quello della pagina elenco della tabella: se la lista cambia criterio va cambiato anche li'.
 Le schede (segmenti) della pagina non vengono toccate: restano quelle in cui ci si trova.
*/

export interface RecordNavigazioneConfig {
  modalCtrl: ModalController;
  transloco: TranslocoService;
  /** chiave di traduzione del titolo del dialog di scelta (ignorata se si passa pick) */
  titolo?: string;
  /** record della tabella nello stesso ordine della pagina elenco; riletto a ogni apertura del dialog "vai a" */
  loadItems: () => Observable<RecordSelectorItem[]>;
  /** form e modello della pagina (per riconoscere le modifiche non salvate) */
  form: () => FormGroup | null | undefined;
  model: () => unknown;
  /** valore del form da fotografare, se diverso da getRawValue() (es. per escludere i controlli di sola selezione) */
  formValue?: () => unknown;
  /** stato fuori dal form (liste interne, interruttori, ...) da includere nella fotografia */
  extraState?: () => unknown;
  /** avvia il salvataggio della pagina (ButtonConfirmClickEv), che poi chiama AfterSave */
  save: () => void;
  /** ricarica la pagina sul nuovo record (di solito this.ionViewWillEnter()) */
  reload: () => void;
  /** azzera lo stato legato al record prima di ricaricare (risultati di prove, anteprime, ...) */
  resetOnNavigate?: () => void;
  /** dopo ogni caricamento del record, a form riempito */
  onLoaded?: () => void;
  /** dialog di scelta alternativo (es. uno gia' esistente per la tabella): restituisce l'id scelto o null */
  pick?: (currentId: RecordNavigatorId | null, items: RecordSelectorItem[]) => Promise<RecordNavigatorId | null>;
}

/** ordinamenti usati dalle pagine elenco (stessa logica di sortList delle liste) */
export const perDescrizione = <T extends { descrizione?: string | null }>(a: T, b: T): number =>
  (a.descrizione ?? '').localeCompare(b.descrizione ?? '');
export const perCodice = <T extends { codice?: string | null }>(a: T, b: T): number =>
  (a.codice ?? '').localeCompare(b.codice ?? '');
/** prima le voci di default, poi per descrizione (es. competenze, attivita', sedi, reparti) */
export const perDefaultEDescrizione = <T extends { default?: boolean | null; descrizione?: string | null }>(a: T, b: T): number =>
  a.default === b.default ? (a.descrizione ?? '').localeCompare(b.descrizione ?? '') : (a.default ? -1 : 1);

export class RecordNavigazione {

  /** record navigabili, nell'ordine della lista */
  public items: RecordSelectorItem[] = [];
  public ids: RecordNavigatorId[] = [];
  /** id del record aperto (null = nuovo record o duplicazione: il navigatore non c'e') */
  public currentId: RecordNavigatorId | null = null;
  /** true dall'apertura/cambio record fino al termine del caricamento: il navigatore e' disabilitato */
  public loading = false;

  private snapshot: string | null = null;
  private saveResolver: ((saved: boolean) => void) | null = null;
  private navigating = false;

  constructor(private readonly cfg: RecordNavigazioneConfig) {}

  /** il navigatore va mostrato: record esistente e almeno 2 record */
  public get visible(): boolean {
    return this.currentId !== null && this.ids.length > 1;
  }

  /** da chiamare in ionViewWillEnter prima di super.ionViewWillEnter() */
  public enter(): void {
    const st = history.state;
    this.currentId = st?.id && !st.duplicaDa ? st.id : null;
    this.snapshot = null;
    const dopoNavigazione = this.navigating;
    this.navigating = false;
    if (!this.currentId) {
      this.items = [];
      this.ids = [];
      this.loading = false;
      return;
    }
    this.loading = true;
    if (!dopoNavigazione)
      this.cfg.loadItems().subscribe(items => this.setItems(items));
  }

  /** operatore da mettere in coda alla pipe di LoadData (dopo catchError): fotografa lo stato "pulito" a form riempito */
  public afterLoad = <T>(): MonoTypeOperatorFunction<T> =>
    tap<T>(() => queueMicrotask(() => {
      this.snapshot = this.state();
      this.loading = false;
      this.cfg.onLoaded?.();
    }));

  private setItems(items: RecordSelectorItem[]): void {
    this.items = items ?? [];
    this.ids = this.items.map(i => i.id);
    // l'id dello stato della pagina puo' essere di tipo diverso (es. "5" e 5): si allinea a quello dell'elenco
    const corrente = this.currentId === null ? undefined : this.ids.find(id => String(id) === String(this.currentId));
    if (corrente !== undefined)
      this.currentId = corrente;
  }

  private state(): string | null {
    const model = this.cfg.model();
    const form = this.cfg.form();
    return model && form ? JSON.stringify({ form: this.cfg.formValue ? this.cfg.formValue() : form.getRawValue(), model, extra: this.cfg.extraState?.() }) : null;
  }

  /** ci sono modifiche non salvate (form, modello o liste interne cambiati dopo il caricamento) */
  public isDirty = (): boolean => this.snapshot !== null && this.state() !== this.snapshot;

  /** apre il dialog di scelta (rileggendo l'elenco, cosi' le descrizioni sono quelle aggiornate) */
  public pick = async (): Promise<RecordNavigatorId | null> => {
    try {
      this.setItems(await firstValueFrom(this.cfg.loadItems()));
    } catch { /* si usa l'elenco gia' in memoria */ }
    if (this.cfg.pick)
      return this.cfg.pick(this.currentId, this.items);
    const modal = await this.cfg.modalCtrl.create({
      component: RecordSelectorModalComponent,
      componentProps: {
        title: this.cfg.titolo ? this.cfg.transloco.translate(this.cfg.titolo) : '',
        items: this.items,
        preselected: this.currentId
      }
    });
    await modal.present();
    const { data, role } = await modal.onWillDismiss<RecordSelectorResult>();
    return role === 'confirm' && data ? data.id : null;
  };

  /** salva senza tornare indietro; true = salvato (form non valido o errore del server = false) */
  public saveAndStay = (): Promise<boolean> => {
    const form = this.cfg.form();
    if (!form || !form.valid) {
      form?.markAllAsTouched();
      return Promise.resolve(false);
    }
    return new Promise<boolean>(resolve => {
      this.saveResolver = resolve;
      this.cfg.save();
    });
  };

  /**
   * Da chiamare all'inizio di AfterSave: se il salvataggio e' partito dal navigatore comunica l'esito e restituisce true
   * (la pagina non deve tornare indietro); altrimenti restituisce false e la pagina fa quello che faceva.
   */
  public handleAfterSave(saved: boolean): boolean {
    const resolve = this.saveResolver;
    if (!resolve)
      return false;
    this.saveResolver = null;
    if (saved)
      this.snapshot = this.state();
    resolve(saved);
    return true;
  }

  /** carica il record scelto sulla stessa pagina: lo stato della cronologia viene sostituito, non accumulato */
  public onNavigate(ev: RecordNavigatorEvent): void {
    history.replaceState({ ...history.state, id: ev.id }, '');
    this.currentId = ev.id;
    this.snapshot = null;
    this.loading = true;
    this.cfg.form()?.markAsPristine();
    this.cfg.resetOnNavigate?.();
    this.navigating = true;
    this.cfg.reload();
  }
}
