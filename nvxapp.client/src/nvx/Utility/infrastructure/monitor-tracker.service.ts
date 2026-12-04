import { Injectable, NgZone } from '@angular/core';
import { IS_BROWSER } from './platform';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';
import { environment } from '../../../environments/environment';
import { MonitoringTrackEvent, MonitoringTrackInModel } from '../../ClientServer-Service/Infrastructure/Monitoring/Models/monitoring-model';
import { AuthService } from './auth.service';
import { MainMenuService } from './main-menu.service';

/** intestazione aggiunta dall'interceptor a ogni chiamata: app installata o browser */
export const MONITOR_DISPLAY_HEADER = 'X-Nvx-Display';

/*
 Raccolta per il monitoraggio dell'utilizzo (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_MONITORAGGIO.md, M2 e M5).
   - pagine visitate: rotta senza parametri e applicativo della voce di menu (le viste lato server sono solo per azienda)
   - fine sessione (logout o token scaduto) e errori non gestiti del browser (MonitorErrorHandler)
 Gli eventi si accumulano e partono a gruppi ogni 30 secondi e quando la pagina si chiude (fetch con keepalive), fuori
 dall'interceptor: niente indicatore di caricamento, niente dialog di errore, niente rinnovo del token.
 Senza rete o senza login gli eventi restano in coda (al massimo 300).
*/
@Injectable({
  providedIn: 'root'
})
export class MonitorTrackerService {

  private static readonly MaxCoda = 300;
  private static readonly Intervallo = 30000;
  private static readonly MaxErroriSessione = 20;

  private coda: MonitoringTrackEvent[] = [];
  private avviato = false;
  private ultimoToken: string | null = null;
  private applicativi: Map<string, number> | null = null;
  private erroriInviati = new Set<string>();
  private invioInCorso = false;

  constructor(private authService: AuthService,
              private router: Router,
              private mainMenuService: MainMenuService,
              private zone: NgZone) { }

  /** "standalone" se l'app e' installata (schermata home), altrimenti "browser" */
  public static Display(): string {
    try {
      const standalone = window.matchMedia?.('(display-mode: standalone)').matches || (navigator as any).standalone === true;
      return standalone ? 'standalone' : 'browser';
    } catch {
      return 'browser';
    }
  }

  /** avvio (una volta, da AppComponent) */
  public Start(): void {
    if (this.avviato || !IS_BROWSER) return; // nel prerender (fase F3 SEO) niente monitoraggio
    this.avviato = true;

    this.router.events.pipe(filter((e): e is NavigationEnd => e instanceof NavigationEnd))
      .subscribe(e => this.paginaVisitata(e.urlAfterRedirects));

    // fine sessione: il token passa da valorizzato a null (logout o scadenza); si invia subito con il vecchio token
    this.authService.Token$.subscribe(token => {
      if (!token && this.ultimoToken) {
        this.aggiungi({ type: 'logout', at: new Date().toISOString(), route: null, application: null, message: null, signature: null });
        this.invia(this.ultimoToken);
      }
      if (token !== this.ultimoToken) this.applicativi = null;
      this.ultimoToken = token;
    });

    this.zone.runOutsideAngular(() => {
      setInterval(() => this.invia(), MonitorTrackerService.Intervallo);
      window.addEventListener('pagehide', () => this.invia());
      document.addEventListener('visibilitychange', () => { if (document.visibilityState === 'hidden') this.invia(); });
    });
  }

  /** errore non gestito del browser (una volta per firma e sessione, al massimo 20) */
  public Errore(error: any): void {
    try {
      const messaggio = String(error?.message ?? error ?? '').slice(0, 500);
      const pila = String(error?.stack ?? '').split('\n').map(r => r.trim()).filter(r => r.length > 0);
      // firma: tipo e prima riga dello stack senza numeri di riga/colonna (stesso errore = stesso gruppo)
      const firma = `${error?.name ?? 'Error'}: ${(pila[1] ?? pila[0] ?? messaggio)}`.replace(/:\d+:\d+\)?$/, '').slice(0, 250);
      if (!messaggio || this.erroriInviati.has(firma) || this.erroriInviati.size >= MonitorTrackerService.MaxErroriSessione) return;
      this.erroriInviati.add(firma);
      this.aggiungi({ type: 'error', at: new Date().toISOString(), route: this.router.url, application: null, message: messaggio, signature: firma });
    } catch {
      // mai un errore dal registro degli errori
    }
  }

  private paginaVisitata(url: string): void {
    if (!this.authService.Token) return;
    const rotta = AuthService.normalizeMenuUrl(url);
    this.aggiungi({ type: 'page', at: new Date().toISOString(), route: rotta, application: this.applicativoDi(rotta), message: null, signature: null });
  }

  private aggiungi(evento: MonitoringTrackEvent): void {
    this.coda.push(evento);
    if (this.coda.length > MonitorTrackerService.MaxCoda)
      this.coda.splice(0, this.coda.length - MonitorTrackerService.MaxCoda);
  }

  /** applicativo della voce di menu con questa rotta (o con la rotta piu' lunga che la precede), null = funzioni base */
  private applicativoDi(rotta: string): number | null {
    if (!this.applicativi) {
      this.applicativi = new Map<string, number>();
      try {
        const m = this.mainMenuService;
        for (const elenco of [m.Pages4User, m.Pages4CompanyAdmin, m.Pages4FinancialAdvisorAdmin, m.Pages4DealerAdmin, m.Pages4Admin, m.Pages4SuperUser, m.Pages4Support])
          for (const voce of elenco)
            if (voce.url && voce.application != null)
              this.applicativi.set(AuthService.normalizeMenuUrl(voce.url), voce.application);
      } catch {
        // menu non ancora pronto: si riprova alla prossima pagina
        this.applicativi = null;
        return null;
      }
    }
    let r = rotta;
    while (r.length > 1) {
      const app = this.applicativi.get(r);
      if (app != null) return app;
      r = r.substring(0, r.lastIndexOf('/')) || '/';
    }
    return null;
  }

  private invia(token: string | null = this.authService.Token): void {
    if (this.coda.length === 0 || !token || this.invioInCorso || (typeof navigator !== 'undefined' && navigator.onLine === false))
      return;

    const eventi = this.coda.splice(0, 200);
    const corpo = new MonitoringTrackInModel();
    corpo.events = eventi;
    corpo.display = MonitorTrackerService.Display();
    corpo.version = (environment as any).version ?? null;

    this.invioInCorso = true;
    fetch(environment.remoteData.apiUri + 'Monitoring/MonitoringTrack', {
      method: 'POST',
      keepalive: true,
      headers: { 'Content-Type': 'application/json', 'Authorization': `Bearer ${token}`, [MONITOR_DISPLAY_HEADER]: corpo.display },
      body: JSON.stringify({ data: corpo })
    }).then(r => {
      // non autorizzato (token scaduto): gli eventi si perdono; altri errori: si rimettono in coda
      if (!r.ok && r.status !== 401) this.coda.unshift(...eventi);
    }).catch(() => {
      this.coda.unshift(...eventi);
    }).finally(() => {
      this.invioInCorso = false;
      if (this.coda.length > MonitorTrackerService.MaxCoda)
        this.coda.splice(0, this.coda.length - MonitorTrackerService.MaxCoda);
    });
  }
}
