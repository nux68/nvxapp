import { Injectable } from '@angular/core';
import { Observable, map, of, catchError } from 'rxjs';
import { ApplicationType } from '../../ClientServer-Service/Infrastructure/Account/Models/user-load-model';
import { UserDashboardService } from '../../ClientServer-Service/Infrastructure/UserDashboard/user-dashboard.service';
import { UserDashboardGetInModel, UserDashboardPutInModel } from '../../ClientServer-Service/Infrastructure/UserDashboard/Models/user-dashboard-model';
import { GenericRequest } from '../../ClientServer-Service/ModelsBase/generic-request';
import { AuthService } from './auth.service';
import { MainMenuService, VoceNavigabile } from './main-menu.service';
import { WidgetDefinition, WidgetSize } from './widget.model';
import { WidgetInfrastructureService } from './widget-infrastructure.service';
import { WidgetAttendanceTrackingService } from './widget-attendance-tracking.service';
import { WidgetCrmService } from './widget-crm.service';
import { WidgetDocumentManagementService } from './widget-document-management.service';
import { WidgetHumanResourcesService } from './widget-human-resources.service';
import { WidgetComplianceService } from './widget-compliance.service';
import { WidgetAssetsService } from './widget-assets.service';
import { PeriodoElaborazioneService } from './periodo-elaborazione.service';
import { disponi, disponiWidget, Riga, WidgetRiga } from './widget-layout';

/** elemento della dashboard: un widget oppure un collegamento a una voce di menu */
export interface ElementoDashboard {
  key: string;
  widget?: WidgetDefinition;
  /** dimensione scelta dall'utente (assente = quella predefinita del widget) */
  size?: WidgetSize;
  voce?: VoceNavigabile & { key: string };
}

/** elementi consecutivi dello stesso tipo: nella dashboard ogni cambio di tipo va a capo */
export interface BloccoDashboard {
  tipo: 'widget' | 'menu';
  /** primo elemento del blocco (per il track) */
  key: string;
  /** widget disposti in righe (widget-layout.ts) */
  righe: WidgetRiga[];
  /** collegamenti disposti in righe con la loro taglia (stesse regole dei widget) */
  righeVoci: Riga<VoceNavigabile & { key: string }>[];
  /** blocco del widget "in cima" (con il saluto della dashboard) */
  inCima?: boolean;
}

/** stato della dashboard dell'utente corrente */
export interface DashboardStato {
  /** puo' configurare la propria dashboard (User, CompanyAdmin, CompanyPowerAdmin in un'azienda) */
  configurabile: boolean;
  /** ha gia' salvato una configurazione (altrimenti valgono i predefiniti) */
  configurata: boolean;
  /** chiavi salvate, nell'ordine (anche di widget oggi non disponibili) */
  chiavi: string[];
}

/*
 Catalogo dei widget (ANALISI_INFRASTRUCTURE_WIDGET.md): unisce i fornitori dei rami e tiene solo i widget utilizzabili
 dall'utente corrente:
   - dell'infrastruttura, oppure di un applicativo attivo per la sua azienda (AuthService.hasApplication,
     che tiene gia' conto delle licenze);
   - concessi ai suoi ruoli.
 La dashboard salvata contiene chiavi: quelle che il catalogo del ramo non conosce (altro ramo, applicativo
 disattivato, widget tolto) non si mostrano ma restano salvate, cosi' tornano se il widget torna disponibile.
*/
@Injectable({
  providedIn: 'root'
})
export class WidgetService {

  constructor(private widgetInfrastructureService: WidgetInfrastructureService,
              private widgetAttendanceTrackingService: WidgetAttendanceTrackingService,
              private widgetCrmService: WidgetCrmService,
              private widgetDocumentManagementService: WidgetDocumentManagementService,
              private widgetHumanResourcesService: WidgetHumanResourcesService,
              private widgetComplianceService: WidgetComplianceService,
              private widgetAssetsService: WidgetAssetsService,
              private userDashboardService: UserDashboardService,
              private mainMenuService: MainMenuService,
              private authService: AuthService,
              private periodoElaborazioneService: PeriodoElaborazioneService) { }

  /** chiavi dell'ultima dashboard letta o salvata: per riconoscere la rimozione di un widget */
  private ultimeChiavi: string[] | null = null;

  /** togliendo il widget "Periodo di elaborazione" dalla dashboard il periodo torna nullo */
  private allineaPeriodoElaborazione(chiavi: string[]): void {
    const chiave = WidgetInfrastructureService.ChiavePeriodoElaborazione;
    const base = chiavi.map(WidgetService.ChiaveBase);
    if (this.ultimeChiavi?.includes(chiave) && !base.includes(chiave))
      this.periodoElaborazioneService.Azzera();
    this.ultimeChiavi = base;
  }

  // ---------------------------------------------------------------------------
  // Collegamenti alle voci di menu nella dashboard: si salvano nello stesso elenco dei widget, con la chiave
  // "menu." + url della voce ("/usermanual/crm" -> "menu.usermanual.crm"), cosi' il server non cambia.
  // Si vedono solo le voci che l'utente ha nel menu (MainMenuService.VociNavigabili): una voce oggi nascosta
  // o di un applicativo disattivato resta salvata e torna quando torna nel menu.
  // ---------------------------------------------------------------------------

  public static readonly PrefissoMenu = 'menu.';
  private static readonly FormatoChiave = /^[A-Za-z0-9][A-Za-z0-9._-]{0,99}$/;

  /** chiave del collegamento a una voce di menu; null se l'url non si puo' salvare come chiave */
  public static ChiaveMenu(url: string): string | null {
    const percorso = AuthService.normalizeMenuUrl(url).replace(/^\/+/, '').replace(/\//g, '.');
    const chiave = WidgetService.PrefissoMenu + percorso;
    return percorso && WidgetService.FormatoChiave.test(chiave) ? chiave : null;
  }

  /** voci che non hanno senso come collegamento: la dashboard stessa e l'uscita */
  private static readonly MenuEsclusi = ['menu.dashboard', 'menu.logout'];

  // ---------------------------------------------------------------------------
  // Dimensione scelta dall'utente (ANALISI_INFRASTRUCTURE_DASHBOARD.md): si salva nella chiave, "chiave@dimensione",
  // solo se diversa da quella predefinita del widget
  // ---------------------------------------------------------------------------

  private static readonly Dimensioni: WidgetSize[] = ['xsmall', 'small', 'medium', 'large'];

  /** chiave senza la dimensione */
  public static ChiaveBase(chiave: string): string {
    return chiave.split('@')[0];
  }

  /** dimensione salvata nella chiave, se valida */
  public static DimensioneDi(chiave: string): WidgetSize | undefined {
    const d = chiave.split('@')[1] as WidgetSize | undefined;
    return d && WidgetService.Dimensioni.includes(d) ? d : undefined;
  }

  /** taglie che l'utente puo' scegliere: tutte (XS, S, M, L); il widget "in cima" non si ridimensiona */
  public static DimensioniAmmesse(w: WidgetDefinition): WidgetSize[] {
    return w.inCima ? [w.size] : [...WidgetService.Dimensioni];
  }

  /** taglia predefinita dei collegamenti alle voci di menu */
  public static readonly TagliaCollegamento: WidgetSize = 'xsmall';

  /** taglie che si possono scegliere per l'elemento (collegamenti: tutte) */
  public static TaglieAmmesse(e: ElementoDashboard): WidgetSize[] {
    return e.widget ? WidgetService.DimensioniAmmesse(e.widget) : e.voce ? [...WidgetService.Dimensioni] : [];
  }

  /** dimensione con cui il widget si mostra: quella scelta, se ammessa, altrimenti la predefinita */
  public static DimensioneEffettiva(e: ElementoDashboard): WidgetSize | undefined {
    if (e.voce)
      return e.size && WidgetService.Dimensioni.includes(e.size) ? e.size : WidgetService.TagliaCollegamento;
    if (!e.widget)
      return undefined;
    return e.size && WidgetService.DimensioniAmmesse(e.widget).includes(e.size) ? e.size : e.widget.size;
  }

  /** chiavi da salvare, nell'ordine, con la taglia solo se diversa dalla predefinita (widget: la sua; collegamenti: XS) */
  public static ChiaviDa(elementi: ElementoDashboard[]): string[] {
    return elementi.map(e => {
      const d = WidgetService.DimensioneEffettiva(e);
      const predefinita = e.widget ? e.widget.size : WidgetService.TagliaCollegamento;
      return d && d !== predefinita ? `${e.key}@${d}` : e.key;
    });
  }

  public static IsChiaveMenu(chiave: string): boolean {
    return chiave.startsWith(WidgetService.PrefissoMenu);
  }

  /** voci di menu che l'utente puo' collegare alla dashboard, ognuna con la sua chiave (esclusi dashboard e uscita) */
  public get VociMenuDisponibili(): (VoceNavigabile & { key: string })[] {
    const voci: (VoceNavigabile & { key: string })[] = [];
    for (const v of this.mainMenuService.VociNavigabiliSignal()) {
      const key = WidgetService.ChiaveMenu(v.url);
      if (key && !WidgetService.MenuEsclusi.includes(key) && !voci.some(x => x.key === key))
        voci.push({ ...v, key });
    }
    return voci;
  }

  /** voci di menu collegate alla dashboard, nell'ordine scelto (solo quelle oggi nel menu dell'utente) */
  public Collegamenti(stato: DashboardStato): (VoceNavigabile & { key: string })[] {
    const disponibili = this.VociMenuDisponibili;
    return stato.chiavi
      .filter(k => WidgetService.IsChiaveMenu(k))
      .map(k => disponibili.find(v => v.key === k))
      .filter((v): v is VoceNavigabile & { key: string } => !!v);
  }

  /** tutti i widget del ramo compilato, ognuno con il suo applicativo */
  public get Catalogo(): WidgetDefinition[] {
    const conApplicativo = (widgets: WidgetDefinition[], application: ApplicationType) =>
      widgets.map(w => ({ ...w, application: w.application ?? application }));
    return [
      ...this.widgetInfrastructureService.Widgets,
      ...conApplicativo(this.widgetAttendanceTrackingService.Widgets, ApplicationType.AttendanceTracking),
      ...conApplicativo(this.widgetCrmService.Widgets, ApplicationType.Crm),
      ...conApplicativo(this.widgetDocumentManagementService.Widgets, ApplicationType.DocumentManagement),
      ...conApplicativo(this.widgetHumanResourcesService.Widgets, ApplicationType.HumanResources),
      ...conApplicativo(this.widgetComplianceService.Widgets, ApplicationType.Compliance),
      ...conApplicativo(this.widgetAssetsService.Widgets, ApplicationType.Assets),
    ].sort((a, b) => a.zorder - b.zorder);
  }

  /** widget che l'utente corrente puo' usare */
  public get Disponibili(): WidgetDefinition[] {
    const ruoli = this.authService.RoleNames;
    return this.Catalogo.filter(w =>
      (w.application == null || this.authService.hasApplication(w.application)) &&
      (!w.anyApplication || w.anyApplication.some(a => this.authService.hasApplication(a))) &&
      (!w.roles || w.roles.length === 0 || w.roles.some(r => ruoli.includes(r))));
  }

  /** widget predefiniti (dashboard mai configurata) */
  public get Predefiniti(): WidgetDefinition[] {
    return this.Disponibili.filter(w => w.default);
  }

  /** stato salvato sul server; in errore si comporta come una dashboard mai configurata */
  public Carica(): Observable<DashboardStato> {
    return this.userDashboardService.UserDashboardGet(new GenericRequest<UserDashboardGetInModel>(UserDashboardGetInModel)).pipe(
      map(res => {
        if (!res.success || !res.data)
          return { configurabile: false, configurata: false, chiavi: [] };
        this.ultimeChiavi = res.data.configurata ? (res.data.widgets ?? []) : this.Predefiniti.map(w => w.key);
        return { configurabile: res.data.configurabile, configurata: res.data.configurata, chiavi: res.data.widgets ?? [] };
      }),
      catchError(() => of({ configurabile: false, configurata: false, chiavi: [] })));
  }

  /** widget da mostrare, nell'ordine scelto: i predefiniti se la dashboard non e' mai stata configurata */
  public Dashboard(stato: DashboardStato): WidgetDefinition[] {
    return this.Elementi(stato).map(e => e.widget).filter((w): w is WidgetDefinition => !!w);
  }

  /** widget e collegamenti da mostrare, mescolati nell'ordine scelto: i widget predefiniti se mai configurata */
  public Elementi(stato: DashboardStato): ElementoDashboard[] {
    return WidgetService.InCimaPrima(this.elementiSalvati(stato));
  }

  /** i widget "in cima" (es. assistente con il saluto) prima di tutto il resto, nell'ordine */
  public static InCimaPrima(elementi: ElementoDashboard[]): ElementoDashboard[] {
    return [...elementi.filter(e => e.widget?.inCima), ...elementi.filter(e => !e.widget?.inCima)];
  }

  private elementiSalvati(stato: DashboardStato): ElementoDashboard[] {
    const disponibili = this.Disponibili;
    if (!stato.configurata)
      return disponibili.filter(w => w.default).map(w => ({ key: w.key, widget: w }));
    const voci = this.VociMenuDisponibili;
    const elementi: ElementoDashboard[] = [];
    for (const chiave of stato.chiavi) {
      const k = WidgetService.ChiaveBase(chiave);
      if (elementi.some(e => e.key === k))
        continue;
      if (WidgetService.IsChiaveMenu(k)) {
        const voce = voci.find(v => v.key === k);
        if (voce) elementi.push({ key: k, voce, size: WidgetService.DimensioneDi(chiave) });
      } else {
        const widget = disponibili.find(w => w.key === k);
        if (widget) elementi.push({ key: k, widget, size: WidgetService.DimensioneDi(chiave) });
      }
    }
    return elementi;
  }

  /** elementi in blocchi dello stesso tipo, nell'ordine: ogni cambio di tipo va a capo */
  public Blocchi(stato: DashboardStato): BloccoDashboard[] {
    return WidgetService.BlocchiDa(this.Elementi(stato));
  }

  /** blocchi da un elenco di elementi (es. quello in modifica sulla dashboard) */
  public static BlocchiDa(elementi: ElementoDashboard[]): BloccoDashboard[] {
    const blocchi: BloccoDashboard[] = [];
    let widgets: WidgetDefinition[] = [];
    let voci: { elemento: VoceNavigabile & { key: string }, taglia: WidgetSize }[] = [];
    let corrente: BloccoDashboard | null = null;
    const chiudi = () => {
      if (corrente?.tipo === 'widget')
        corrente.righe = disponiWidget(widgets);
      if (corrente?.tipo === 'menu')
        corrente.righeVoci = disponi(voci);
      widgets = [];
      voci = [];
    };
    for (const e of WidgetService.InCimaPrima(elementi)) {
      const tipo = e.widget ? 'widget' : 'menu';
      // un widget "in cima" sta da solo nel suo blocco (prima riga); dopo di lui si va comunque a capo
      const daSolo = !!e.widget?.inCima || !!corrente?.inCima;
      if (!corrente || corrente.tipo !== tipo || daSolo) {
        chiudi();
        corrente = { tipo, key: e.key, righe: [], righeVoci: [], inCima: !!e.widget?.inCima };
        blocchi.push(corrente);
      }
      // la disposizione usa la dimensione scelta dall'utente
      if (e.widget) widgets.push({ ...e.widget, size: WidgetService.DimensioneEffettiva(e) ?? e.widget.size });
      else if (e.voce) voci.push({ elemento: e.voce, taglia: WidgetService.DimensioneEffettiva(e) ?? WidgetService.TagliaCollegamento });
    }
    chiudi();
    return blocchi;
  }

  /** salva l'elenco (chiavi nell'ordine); restituisce lo stato salvato, null in caso di errore */
  public Salva(chiavi: string[]): Observable<DashboardStato | null> {
    const request = new GenericRequest<UserDashboardPutInModel>(UserDashboardPutInModel);
    request.data.widgets = chiavi;
    return this.userDashboardService.UserDashboardPut(request).pipe(
      map(res => {
        if (!res.success || !res.data)
          return null;
        this.allineaPeriodoElaborazione(res.data.widgets ?? []);
        return { configurabile: res.data.configurabile, configurata: res.data.configurata, chiavi: res.data.widgets ?? [] };
      }));
  }

  /** pagina in cui l'utente corrente configura la dashboard (la pagina del suo ruolo), null se non puo' */
  public get PaginaConfigurazione(): string | null {
    if (this.authService.IsCompanyPowerAdmin) return '/companypoweradmin';
    if (this.authService.IsCompanyAdmin) return '/companyadmin';
    if (this.authService.IsUser) return '/user';
    return null;
  }
}
