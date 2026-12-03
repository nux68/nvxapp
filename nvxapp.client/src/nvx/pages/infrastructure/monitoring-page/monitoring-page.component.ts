import { ChangeDetectionStrategy, ChangeDetectorRef, Component, OnDestroy } from '@angular/core';
import { formatDate, formatNumber } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import { Subscription } from 'rxjs';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { MonitoringService } from '../../../ClientServer-Service/Infrastructure/Monitoring/monitoring.service';
import {
  MonitoringAccessInModel, MonitoringAccessOutModel, MonitoringAssistantInModel, MonitoringAssistantOutModel,
  MonitoringAuditInModel, MonitoringAuditOutModel, MonitoringCompanyRow, MonitoringCount, MonitoringDay, MonitoringFilterModel,
  MonitoringFiltersInModel, MonitoringFiltersOutModel, MonitoringKpi, MonitoringLookupItem, MonitoringPerformanceInModel,
  MonitoringPerformanceOutModel, MonitoringSummaryInModel, MonitoringSummaryOutModel, MonitoringSystemInModel,
  MonitoringSystemOutModel, MonitoringUsageInModel, MonitoringUsageOutModel
} from '../../../ClientServer-Service/Infrastructure/Monitoring/Models/monitoring-model';
import { LanguageService } from '../../../Utility/infrastructure/language.service';

export type SchedaMonitoraggio = 'summary' | 'usage' | 'access' | 'assistant' | 'performance' | 'system' | 'audit';

const SCHEDE: SchedaMonitoraggio[] = ['summary', 'usage', 'access', 'assistant', 'performance', 'system', 'audit'];
const CHIAVE_FILTRO = 'nvx.monitoring.filter';

/*
 Monitoraggio dell'utilizzo (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_MONITORAGGIO.md): una pagina, la scheda dipende
 dalla rotta (/monitoring/<scheda>), una voce di menu per scheda nella sezione "Monitoraggio" (SuperUser, PowerAdmin, Admin).
 Filtri comuni (periodo, centro -> studio -> azienda, applicativo), ricordati nel browser.
 Utilizzo, assistente e prestazioni sono solo per azienda (decisione D7); accessi e operazioni delicate per persona.
*/
@Component({
  selector: 'app-monitoring-page',
  templateUrl: './monitoring-page.component.html',
  styleUrls: ['./monitoring-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: false
})
export class MonitoringPageComponent implements OnDestroy {

  public scheda: SchedaMonitoraggio = 'summary';
  public title = '';
  public loading = false;

  public periodi = [7, 30, 90, 365];
  public giorni: number | null = 30;
  public filtro: MonitoringFilterModel = new MonitoringFilterModel();
  public lookup: MonitoringFiltersOutModel | null = null;

  public summary: MonitoringSummaryOutModel | null = null;
  public usage: MonitoringUsageOutModel | null = null;
  public access: MonitoringAccessOutModel | null = null;
  public accessType: number | null = null;
  public assistant: MonitoringAssistantOutModel | null = null;
  public performance: MonitoringPerformanceOutModel | null = null;
  public system: MonitoringSystemOutModel | null = null;
  public audit: MonitoringAuditOutModel | null = null;

  public readonly tipiAccesso = [0, 1, 2, 3, 4];

  private sub: Subscription;
  private richiesta = 0;

  constructor(private route: ActivatedRoute,
              private router: Router,
              private monitoringService: MonitoringService,
              private transloco: TranslocoService,
              private languageService: LanguageService,
              private cdRef: ChangeDetectorRef) {
    this.leggiFiltro();
    this.sub = this.route.paramMap.subscribe(p => {
      const s = (p.get('scheda') ?? 'summary') as SchedaMonitoraggio;
      this.scheda = SCHEDE.includes(s) ? s : 'summary';
      this.title = this.transloco.translate('pages.monitoring.tab.' + this.scheda);
      this.load();
    });
  }

  ngOnDestroy(): void {
    this.sub.unsubscribe();
  }

  ionViewWillEnter() {
    if (!this.lookup) this.caricaLookup();
  }

  // -------------------------------------------------------------------------------------------
  // Filtri
  // -------------------------------------------------------------------------------------------

  get studi(): MonitoringLookupItem[] {
    const tutti = this.lookup?.financialAdvisors ?? [];
    return this.filtro.idDealer ? tutti.filter(s => s.idParent === this.filtro.idDealer) : tutti;
  }

  get aziende(): MonitoringLookupItem[] {
    const tutte = this.lookup?.companies ?? [];
    if (this.filtro.idFinancialAdvisor) return tutte.filter(a => a.idParent === this.filtro.idFinancialAdvisor);
    if (this.filtro.idDealer) {
      const studi = new Set(this.studi.map(s => s.id));
      return tutte.filter(a => a.idParent != null && studi.has(a.idParent));
    }
    return tutte;
  }

  get filtroSenzaAzienda(): boolean {
    return this.scheda === 'system';
  }

  periodoChanged(value: any) {
    const n = Number(value);
    this.giorni = n > 0 ? n : null;
    if (this.giorni) {
      const al = new Date();
      const dal = new Date();
      dal.setDate(al.getDate() - this.giorni + 1);
      this.filtro.from = this.isoDate(dal);
      this.filtro.to = this.isoDate(al);
    }
    this.filtroCambiato();
  }

  dataChanged(campo: 'from' | 'to', value: any) {
    this.filtro[campo] = value ? String(value).substring(0, 10) : null;
    this.giorni = null;
    this.filtroCambiato();
  }

  dealerChanged(value: any) {
    this.filtro.idDealer = value || null;
    this.filtro.idFinancialAdvisor = null;
    this.filtro.idCompany = null;
    this.filtroCambiato();
  }

  studioChanged(value: any) {
    this.filtro.idFinancialAdvisor = value || null;
    this.filtro.idCompany = null;
    this.filtroCambiato();
  }

  aziendaChanged(value: any) {
    this.filtro.idCompany = value || null;
    this.filtroCambiato();
  }

  applicativoChanged(value: any) {
    this.filtro.application = value || null;
    this.filtroCambiato();
  }

  accessTypeChanged(value: any) {
    this.accessType = value === '' || value == null ? null : Number(value);
    this.load();
  }

  azzeraFiltri() {
    this.filtro = new MonitoringFilterModel();
    this.periodoChanged(30);
  }

  /** dalla riga di un'azienda: utilizzo di quell'azienda */
  apriAzienda(r: MonitoringCompanyRow) {
    this.filtro.idDealer = null;
    this.filtro.idFinancialAdvisor = null;
    this.filtro.idCompany = r.idCompany;
    this.salvaFiltro();
    if (this.scheda === 'usage') this.load();
    else this.router.navigate(['/monitoring/usage']);
  }

  private filtroCambiato() {
    this.salvaFiltro();
    this.load();
  }

  private leggiFiltro() {
    try {
      const salvato = JSON.parse(localStorage.getItem(CHIAVE_FILTRO) ?? 'null');
      if (salvato) {
        Object.assign(this.filtro, salvato.filtro ?? {});
        this.giorni = salvato.giorni ?? null;
      }
    } catch {
      // filtro non leggibile: valori predefiniti
    }
    // periodo predefinito (o ricalcolato da oggi se era un periodo "ultimi N giorni")
    if (this.giorni || !this.filtro.from) {
      const n = this.giorni ?? 30;
      const al = new Date();
      const dal = new Date();
      dal.setDate(al.getDate() - n + 1);
      this.giorni = n;
      this.filtro.from = this.isoDate(dal);
      this.filtro.to = this.isoDate(al);
    }
  }

  private salvaFiltro() {
    try {
      localStorage.setItem(CHIAVE_FILTRO, JSON.stringify({ filtro: this.filtro, giorni: this.giorni }));
    } catch {
      // memoria del browser non disponibile: il filtro vale solo per questa visita
    }
  }

  private isoDate(d: Date): string {
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
  }

  // -------------------------------------------------------------------------------------------
  // Caricamento
  // -------------------------------------------------------------------------------------------

  private caricaLookup() {
    this.monitoringService.MonitoringFilters(new GenericRequest<MonitoringFiltersInModel>(MonitoringFiltersInModel)).subscribe(res => {
      if (res.success && res.data) {
        this.lookup = res.data;
        this.cdRef.markForCheck();
      }
    });
  }

  load() {
    const n = ++this.richiesta;
    this.loading = true;
    this.cdRef.markForCheck();
    const fine = () => { if (n === this.richiesta) { this.loading = false; this.cdRef.markForCheck(); } };
    const filtro = { ...this.filtro };

    switch (this.scheda) {
      case 'summary': {
        const r = new GenericRequest<MonitoringSummaryInModel>(MonitoringSummaryInModel);
        r.data.filter = filtro;
        this.monitoringService.MonitoringSummary(r).subscribe({ next: res => { if (n === this.richiesta) this.summary = res.success ? res.data : null; fine(); }, error: fine });
        break;
      }
      case 'usage': {
        const r = new GenericRequest<MonitoringUsageInModel>(MonitoringUsageInModel);
        r.data.filter = filtro;
        this.monitoringService.MonitoringUsage(r).subscribe({ next: res => { if (n === this.richiesta) this.usage = res.success ? res.data : null; fine(); }, error: fine });
        break;
      }
      case 'access': {
        const r = new GenericRequest<MonitoringAccessInModel>(MonitoringAccessInModel);
        r.data.filter = filtro;
        r.data.type = this.accessType;
        this.monitoringService.MonitoringAccess(r).subscribe({ next: res => { if (n === this.richiesta) this.access = res.success ? res.data : null; fine(); }, error: fine });
        break;
      }
      case 'assistant': {
        const r = new GenericRequest<MonitoringAssistantInModel>(MonitoringAssistantInModel);
        r.data.filter = filtro;
        this.monitoringService.MonitoringAssistant(r).subscribe({ next: res => { if (n === this.richiesta) this.assistant = res.success ? res.data : null; fine(); }, error: fine });
        break;
      }
      case 'performance': {
        const r = new GenericRequest<MonitoringPerformanceInModel>(MonitoringPerformanceInModel);
        r.data.filter = filtro;
        this.monitoringService.MonitoringPerformance(r).subscribe({ next: res => { if (n === this.richiesta) this.performance = res.success ? res.data : null; fine(); }, error: fine });
        break;
      }
      case 'system': {
        const r = new GenericRequest<MonitoringSystemInModel>(MonitoringSystemInModel);
        this.monitoringService.MonitoringSystem(r).subscribe({ next: res => { if (n === this.richiesta) this.system = res.success ? res.data : null; fine(); }, error: fine });
        break;
      }
      case 'audit': {
        const r = new GenericRequest<MonitoringAuditInModel>(MonitoringAuditInModel);
        r.data.filter = filtro;
        this.monitoringService.MonitoringAudit(r).subscribe({ next: res => { if (n === this.richiesta) this.audit = res.success ? res.data : null; fine(); }, error: fine });
        break;
      }
    }
  }

  // -------------------------------------------------------------------------------------------
  // Presentazione
  // -------------------------------------------------------------------------------------------

  /** variazione percentuale rispetto al periodo precedente (null se non confrontabile) */
  delta(k: MonitoringKpi): number | null {
    if (!k.previous) return null;
    return Math.round((k.value - k.previous) * 100 / k.previous);
  }

  num(v: number | null | undefined, decimali = 0): string {
    return formatNumber(v ?? 0, this.languageService.locale, `1.0-${decimali}`);
  }

  data(v: string | null | undefined, formato: string = 'short'): string {
    return v ? formatDate(v, formato, this.languageService.locale) : '';
  }

  giorno(v: string): string {
    return formatDate(v, 'EEE d', this.languageService.locale);
  }

  /** larghezza della barra (0-100) rispetto al massimo */
  barra(valore: number, elenco: { value?: number, events?: number }[] | null | undefined, campo: 'value' | 'events' = 'value'): number {
    const max = Math.max(1, ...(elenco ?? []).map(x => (x as any)[campo] ?? 0));
    return Math.round((valore ?? 0) * 100 / max);
  }

  altezza(d: MonitoringDay, elenco: MonitoringDay[], campo: 'users' | 'events' | 'logins'): number {
    const max = Math.max(1, ...elenco.map(x => x[campo]));
    return Math.max(2, Math.round(d[campo] * 100 / max));
  }

  applicativo(a: number | string | null): string {
    const n = Number(a ?? 0);
    return n ? this.transloco.translate('menu.application.' + n) : this.transloco.translate('pages.monitoring.baseFunctions');
  }

  applicativi(elenco: number[]): string {
    return elenco.map(a => this.applicativo(a)).join(', ');
  }

  dispositivo(d: number | string): string {
    const n = Number(String(d).split('|')[0]);
    return this.transloco.translate('pages.monitoring.device.' + (isNaN(n) ? 0 : n));
  }

  dispositivoBrowser(k: string): string {
    const [d, browser] = k.split('|');
    return `${this.dispositivo(d)}${browser ? ' · ' + browser : ''}`;
  }

  canale(c: string | null): string {
    return this.transloco.translate('pages.monitoring.channel.' + (c || 'web'));
  }

  tipoAccesso(t: number): string {
    return this.transloco.translate('pages.monitoring.accessType.' + t);
  }

  giornoSettimana(i: string): string {
    // 0 = domenica (DayOfWeek di .NET): data di riferimento 7 gennaio 2024, domenica
    const d = new Date(2024, 0, 7 + Number(i));
    return formatDate(d, 'EEEE', this.languageService.locale);
  }

  operazione(op: string): string {
    const chiave = 'pages.monitoring.operation.' + op.split('.')[0];
    const t = this.transloco.translate(chiave);
    return t === chiave ? op : t;
  }

  /** testo dell'errore senza il tipo (gia' nella firma) */
  firma(e: { signature: string }): string {
    return e.signature.replace('|', ' · ');
  }

  uptime(s: MonitoringSystemOutModel): string {
    const ms = new Date(s.now).getTime() - new Date(s.startedAt).getTime();
    const ore = Math.floor(ms / 3600000);
    return ore >= 24 ? `${Math.floor(ore / 24)}g ${ore % 24}h` : `${ore}h ${Math.floor((ms % 3600000) / 60000)}m`;
  }

  // etichette per le barre (funzioni passate ai modelli)
  readonly etichettaApplicativo = (x: MonitoringCount) => this.applicativo(x.key);
  readonly etichettaDispositivo = (x: MonitoringCount) => this.dispositivo(x.key);
  readonly etichettaDispositivoBrowser = (x: MonitoringCount) => this.dispositivoBrowser(x.key);
  readonly etichettaCanale = (x: MonitoringCount) => this.canale(x.key);
  readonly etichettaGiorno = (x: MonitoringCount) => this.giornoSettimana(x.key);
  readonly etichettaOperazione = (x: MonitoringCount) => this.operazione(x.key);
  readonly etichettaOnline = (x: MonitoringCount) => x.label ?? this.transloco.translate('pages.monitoring.noCompany');
}
