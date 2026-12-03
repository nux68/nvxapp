import { Injectable } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { NVX_SENZA_DIALOG_ERRORI } from '../../http/http-interceptor';
import { GenericRequest } from '../../ClientServer-Service/ModelsBase/generic-request';
import { GenericResult } from '../../ClientServer-Service/ModelsBase/generic-result';
import { TimbraturaEvolutaService } from '../../ClientServer-Service/GestionePresenze/TimbraturaEvoluta/timbratura-evoluta.service';
import { ApplicationType } from '../../ClientServer-Service/Infrastructure/Account/Models/user-load-model';
import { TimbraturaEvoluta_OfflineDatiInModel, TimbraturaEvoluta_OfflineDatiOutModel } from '../../ClientServer-Service/GestionePresenze/TimbraturaEvoluta/Models/timbratura-evoluta-model';
import { Par_TipoSpesaInModel, Par_TipoSpesaModel, Par_TipoSpesaOutModel } from '../../ClientServer-Service/GestionePresenze/Par_TipoSpesa/Models/par-tipo-spesa-model';
import { Dip_RapportoAutovetture_GetAll4User_InModel, Dip_RapportoAutovetture_GetAll4User_OutModel, Dip_RapportoAutovettureModel } from '../../ClientServer-Service/GestionePresenze/Dip_RapportoAutovetture/Models/dip-rapporto-autovetture-model';
import { AuthService } from '../infrastructure/auth.service';
import { OfflineStoreService } from '../infrastructure/offline-store.service';
import { UserNavigationService } from '../infrastructure/user-navigation.service';

/** copia, sul dispositivo, dei dati di supporto per lavorare senza rete (ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md §3.4) */
export interface CopiaPresenzeOffline {
  /** utente a cui appartiene la copia: di nessun altro */
  idUtente: string;
  /** quando e' stata scaricata (ISO) */
  aggiornataIl: string;
  /** giorni di validita' (decide il server, default 7) */
  validitaGiorni: number;
  /** timbrature: sedi, opzioni reparto - attivita', attivita' della timbratura normale */
  timbratura: TimbraturaEvoluta_OfflineDatiOutModel;
  /** note spese: tipi di spesa e autovetture del dipendente */
  tipiSpesa: Par_TipoSpesaModel[];
  autovetture: Dip_RapportoAutovettureModel[];
}

/*
 Dati di supporto del lavoro senza rete delle Presenze: si scaricano quando c'e' il login e la rete (apertura delle pagine di
 timbratura e note spese, dopo il login, al ritorno della rete) e si salvano nel localStorage con la data. Una sola copia, di UN utente:
 al cambio utente la copia dell'altro si cancella. Dopo ValiditaGiorni la copia non si usa piu': si puo' lavorare lo stesso, ma senza
 le liste (le timbrature arrivano al server "da completare"; per le note spese non ci sono tipi di spesa e non si compila).
 Qui non c'e' nessun dato di altri dipendenti.
*/
@Injectable({
  providedIn: 'root'
})
export class PresenzeOfflineDatiService {

  private static readonly Chiave = 'nvx.presenze.offline.copia';
  private static readonly IntervalloMinimoMs = 10 * 60 * 1000;
  private inCorso: Promise<boolean> | null = null;
  private ultimoTentativo = 0;

  constructor(private http: HttpClient,
              private timbraturaEvolutaService: TimbraturaEvolutaService,
              private authService: AuthService,
              private offlineStore: OfflineStoreService,
              private userNavigationService: UserNavigationService) { }

  /** id dell'utente che sta lavorando: collegato (anche se impersona un altro), altrimenti quello dell'identita' offline del dispositivo */
  public IdUtente(): string | null {
    if (this.authService.Token != null) {
      const cronologia = this.userNavigationService.userCronology;
      const corrente = cronologia?.[cronologia.length - 1]?.userData?.id;
      if (corrente)
        return corrente;
    }
    return this.offlineStore.Identity?.userId ?? null;
  }

  /** c'e' un login (sessione normale) */
  public get HaSessione(): boolean {
    return this.authService.Token != null;
  }

  /** si lavora con la copia locale: nessun login (pagine offline) o rete assente (le chiamate fallirebbero) */
  public get UsaCopiaLocale(): boolean {
    return this.authService.Token == null || (typeof navigator !== 'undefined' && !navigator.onLine);
  }

  private leggi(): CopiaPresenzeOffline | null {
    try {
      const testo = localStorage.getItem(PresenzeOfflineDatiService.Chiave);
      return testo ? JSON.parse(testo) as CopiaPresenzeOffline : null;
    } catch {
      return null;
    }
  }

  /** copia dell'utente che sta lavorando (anche scaduta: vedi Valida); quella di un altro utente si cancella e non si restituisce */
  public Copia(): CopiaPresenzeOffline | null {
    const copia = this.leggi();
    if (!copia)
      return null;
    const idUtente = this.IdUtente();
    if (!idUtente || copia.idUtente !== idUtente) {
      if (idUtente)
        this.Cancella();    // un altro utente sta lavorando su questo dispositivo: i dati del precedente non servono piu'
      return null;
    }
    return copia;
  }

  /** copia dell'utente e ancora entro i giorni di validita' */
  public CopiaValida(): CopiaPresenzeOffline | null {
    const copia = this.Copia();
    return copia && this.Valida(copia) ? copia : null;
  }

  public Valida(copia: CopiaPresenzeOffline): boolean {
    const eta = Date.now() - new Date(copia.aggiornataIl).getTime();
    return eta >= 0 && eta <= copia.validitaGiorni * 86400000;
  }

  public Cancella(): void {
    try { localStorage.removeItem(PresenzeOfflineDatiService.Chiave); } catch { /* storage non disponibile */ }
  }

  /**
   * Scarica e salva la copia. Solo con il login e la rete; non lancia e non disturba l'utente (nessun dialog degli errori).
   * `forza = false`: al massimo una volta ogni 10 minuti. Ritorna true se la copia e' stata aggiornata.
   */
  public Aggiorna(forza = false): Promise<boolean> {
    if (this.inCorso)
      return this.inCorso;
    if (this.authService.Token == null || (typeof navigator !== 'undefined' && !navigator.onLine))
      return Promise.resolve(false);
    // solo chi lavora in un'azienda con le Presenze attive: SuperUser, centro e studio non hanno dati da copiare
    if (!this.authService.hasApplication(ApplicationType.AttendanceTracking))
      return Promise.resolve(false);
    if (!forza && Date.now() - this.ultimoTentativo < PresenzeOfflineDatiService.IntervalloMinimoMs && this.Copia())
      return Promise.resolve(false);

    this.ultimoTentativo = Date.now();
    this.inCorso = this.scarica().catch(() => false).finally(() => { this.inCorso = null; });
    return this.inCorso;
  }

  private async scarica(): Promise<boolean> {
    const timbratura = await firstValueFrom(this.timbraturaEvolutaService.OfflineDati(new GenericRequest<TimbraturaEvoluta_OfflineDatiInModel>(TimbraturaEvoluta_OfflineDatiInModel), true));
    // non e' un dipendente (o funzione non disponibile): niente copia
    if (!timbratura.success || !timbratura.data?.idAspNetUsers)
      return false;

    const tipi = await firstValueFrom(this.http.post<GenericResult<Par_TipoSpesaOutModel>>(environment.remoteData.apiUri + 'Par_TipoSpesa/GetAll',
      new GenericRequest<Par_TipoSpesaInModel>(Par_TipoSpesaInModel), { context: new HttpContext().set(NVX_SENZA_DIALOG_ERRORI, true) }));
    const auto = await firstValueFrom(this.http.post<GenericResult<Dip_RapportoAutovetture_GetAll4User_OutModel>>(environment.remoteData.apiUri + 'Dip_RapportoAutovetture/GetAll4User',
      new GenericRequest<Dip_RapportoAutovetture_GetAll4User_InModel>(Dip_RapportoAutovetture_GetAll4User_InModel), { context: new HttpContext().set(NVX_SENZA_DIALOG_ERRORI, true) }));

    const copia: CopiaPresenzeOffline = {
      idUtente: timbratura.data.idAspNetUsers,
      aggiornataIl: new Date().toISOString(),
      validitaGiorni: timbratura.data.validitaGiorni || 7,
      timbratura: timbratura.data,
      tipiSpesa: tipi.success ? (tipi.data?.par_TipoSpesa ?? []) : (this.Copia()?.tipiSpesa ?? []),
      autovetture: auto.success ? (auto.data?.dip_RapportoAutovetture ?? []) : (this.Copia()?.autovetture ?? [])
    };
    try {
      // la copia di un altro utente viene sostituita: i suoi dati non restano sul dispositivo
      localStorage.setItem(PresenzeOfflineDatiService.Chiave, JSON.stringify(copia));
    } catch {
      return false;   // spazio esaurito: si lavora senza copia
    }
    return true;
  }
}
