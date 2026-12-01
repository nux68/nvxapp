import { Component, ChangeDetectionStrategy, computed, signal } from '@angular/core';
import { NavController, ToastController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { UserNavigationService } from '../../../Utility/infrastructure/user-navigation.service';
import { DashboardStato, ElementoDashboard, WidgetService } from '../../../Utility/infrastructure/widget.service';
import { WidgetSize } from '../../../Utility/infrastructure/widget.model';

/*
 Dashboard (pagina iniziale dopo il login): saluto, collegamenti alle voci di menu e widget scelti dall'utente
 (ANALISI_INFRASTRUCTURE_WIDGET.md, ANALISI_INFRASTRUCTURE_DASHBOARD.md).
 Chi non ha ancora configurato la dashboard vede i widget predefiniti.
 "Personalizza" apre la modalita' modifica: si spostano, si ridimensionano e si tolgono widget e collegamenti
 direttamente qui, poi Salva (o Annulla); "Aggiungi…" apre la pagina delle Preferenze del ruolo.
*/
@Component({
  selector: 'app-dashboard-page',
  templateUrl: './dashboard-page.component.html',
  styleUrls: ['./dashboard-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class DashboardPageComponent {

  public title!: string;

  public configurabile = false;
  /** stato salvato: i blocchi si ricalcolano anche quando il menu si compone dopo (signal delle voci) */
  private readonly stato = signal<DashboardStato | null>(null);
  /** modalita' modifica: elenco in lavorazione (null = dashboard salvata) */
  public readonly bozza = signal<ElementoDashboard[] | null>(null);
  /** widget e collegamenti in blocchi dello stesso tipo, nell'ordine scelto: ogni cambio di tipo va a capo */
  public readonly blocchi = computed(() => {
    const bozza = this.bozza();
    if (bozza)
      return WidgetService.BlocchiDa(bozza);
    const stato = this.stato();
    return stato ? this.widgetService.Blocchi(stato) : [];
  });
  /** il saluto c'e' solo con il widget dell'assistente (sempre il primo blocco) */
  public readonly conSaluto = computed(() => this.blocchi()[0]?.inCima === true);
  public caricamento = true;
  public salvataggio = false;
  /** richiesta in corso: con ingressi ravvicinati vale solo l'ultima risposta */
  private richiesta = 0;

  constructor(public userNavigationService: UserNavigationService,
              private widgetService: WidgetService,
              public navCtrl: NavController,
              private toastCtrl: ToastController,
              private transloco: TranslocoService
  ) {
    this.title = this.transloco.translate('pages.dashboard.title');
  }

  // a ogni ingresso l'elenco si svuota e si ricostruisce: i widget si ricreano (ricaricando i dati) sempre
  // nell'ordine giusto, senza riconciliare righe vecchie e nuove
  ionViewWillEnter() {
    const numero = ++this.richiesta;
    this.caricamento = true;
    this.bozza.set(null);
    this.stato.set(null);
    this.widgetService.Carica().subscribe(stato => {
      if (numero !== this.richiesta)
        return;
      this.configurabile = stato.configurabile;
      this.stato.set(stato);
      this.caricamento = false;
    });
  }

  // nome del saluto per l'utente corrente (ultimo della cronologia di navigazione/impersonificazione):
  // il nome dell'anagrafica se c'e', altrimenti lo username
  public get userName(): string | null {
    const cronology = this.userNavigationService.userCronology;
    const userData = cronology && cronology.length > 0 ? cronology[cronology.length - 1].userData : null;
    if (!userData)
      return null;
    return userData.nome?.trim() || userData.userName || null;
  }

  public get paginaConfigurazione(): string | null {
    return this.configurabile ? this.widgetService.PaginaConfigurazione : null;
  }

  public get inModifica(): boolean {
    return this.bozza() !== null;
  }

  public apri(url: string): void {
    if (!this.inModifica)
      this.navCtrl.navigateRoot(url);
  }

  // ---------------------------------------------------------------------------
  // Modalita' modifica
  // ---------------------------------------------------------------------------

  /** "Personalizza": modifica sulla dashboard */
  public configura(): void {
    const stato = this.stato();
    if (!this.paginaConfigurazione || !stato)
      return;
    this.bozza.set(this.widgetService.Elementi(stato));
  }

  /** "Aggiungi…": pagina delle Preferenze (aggiunta di widget e voci di menu) */
  public aggiungi(): void {
    const pagina = this.paginaConfigurazione;
    this.bozza.set(null);
    if (pagina)
      this.navCtrl.navigateForward(pagina);
  }

  public annulla(): void {
    this.bozza.set(null);
  }

  public salva(): void {
    const bozza = this.bozza();
    const stato = this.stato();
    if (!bozza || !stato || this.salvataggio)
      return;
    // le chiavi salvate ma oggi non disponibili (altro ramo, applicativo disattivato) restano in coda
    const disponibili = new Set([...this.widgetService.Disponibili.map(w => w.key), ...this.widgetService.VociMenuDisponibili.map(v => v.key)]);
    const conservate = stato.configurata ? stato.chiavi.filter(k => !disponibili.has(WidgetService.ChiaveBase(k))) : [];
    this.salvataggio = true;
    this.widgetService.Salva([...WidgetService.ChiaviDa(bozza), ...conservate]).subscribe({
      next: async nuovo => {
        this.salvataggio = false;
        if (nuovo) {
          this.stato.set(nuovo);
          this.bozza.set(null);
        }
        const toast = await this.toastCtrl.create({
          message: this.transloco.translate(nuovo ? 'widgets.edit.saved' : 'widgets.edit.error'),
          duration: 2000, position: 'top', color: nuovo ? undefined : 'danger'
        });
        await toast.present();
      },
      error: () => this.salvataggio = false
    });
  }

  private indice(key: string): number {
    return this.bozza()?.findIndex(e => e.key === key) ?? -1;
  }

  /** l'elemento si puo' spostare nel verso indicato (il widget "in cima" resta fermo e nessuno gli passa sopra) */
  public spostabile(key: string, verso: -1 | 1): boolean {
    const lista = this.bozza() ?? [];
    const i = this.indice(key);
    const j = i + verso;
    return i >= 0 && j >= 0 && j < lista.length && !lista[i].widget?.inCima && !lista[j].widget?.inCima;
  }

  public sposta(key: string, verso: -1 | 1): void {
    if (!this.spostabile(key, verso))
      return;
    const lista = [...(this.bozza() ?? [])];
    const i = this.indice(key);
    [lista[i], lista[i + verso]] = [lista[i + verso], lista[i]];
    this.bozza.set(lista);
  }

  public togli(key: string): void {
    this.bozza.set((this.bozza() ?? []).filter(e => e.key !== key));
  }

  /** dimensioni che si possono scegliere per il widget (vuoto: niente scelta) */
  public dimensioni(key: string): WidgetSize[] {
    const e = this.bozza()?.find(x => x.key === key);
    const d = e?.widget ? WidgetService.DimensioniAmmesse(e.widget) : [];
    return d.length > 1 ? d : [];
  }

  public dimensione(key: string): WidgetSize | undefined {
    const e = this.bozza()?.find(x => x.key === key);
    return e ? WidgetService.DimensioneEffettiva(e) : undefined;
  }

  public impostaDimensione(key: string, d: WidgetSize): void {
    this.bozza.set((this.bozza() ?? []).map(e => e.key === key ? { ...e, size: d } : e));
  }

  /** collegamento: true se sul telefono occupa tutta la riga; null se non e' un collegamento */
  public rigaIntera(key: string): boolean | null {
    const e = this.bozza()?.find(x => x.key === key);
    return e?.voce ? WidgetService.RigaIntera(e) : null;
  }

  public alternaRigaIntera(key: string): void {
    this.bozza.set((this.bozza() ?? []).map(e => e.key === key && e.voce ? { ...e, size: e.size === 'large' ? undefined : 'large' } : e));
  }

  /** il widget "in cima" non si sposta, non si ridimensiona e non si toglie da qui */
  public fisso(key: string): boolean {
    return !!this.bozza()?.find(x => x.key === key)?.widget?.inCima;
  }
}
