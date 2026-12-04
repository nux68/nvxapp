import { Injectable } from '@angular/core';
import { IS_BROWSER } from '../infrastructure/platform';
import { BehaviorSubject, firstValueFrom } from 'rxjs';
import { GenericRequest } from '../../ClientServer-Service/ModelsBase/generic-request';
import { GenericResult } from '../../ClientServer-Service/ModelsBase/generic-result';
import { TimbraturaEvolutaService } from '../../ClientServer-Service/GestionePresenze/TimbraturaEvoluta/timbratura-evoluta.service';
import {
  KioskOfflineEsito, TimbraturaEvoluta_KioskOfflineStampInModel, TimbraturaEvoluta_KioskOfflineStampOutModel,
  TimbraturaEvoluta_KioskOpzioniSedeInModel, TimbraturaOpzioneModel
} from '../../ClientServer-Service/GestionePresenze/TimbraturaEvoluta/Models/timbratura-evoluta-model';
import { OfflineSendContext, OfflineSendResult } from '../infrastructure/offline-ui.model';
import { AuthService } from '../infrastructure/auth.service';
import { PresenzeOfflineDb } from './presenze-offline-db';
import { StatoCodaOffline, TimbraturaOfflineService } from './timbratura-offline.service';

/** registrazione del kiosk su questo dispositivo: sede, token della sede e amministratore con cui e' stato registrato */
export interface KioskRegistrazione {
  idAz_Sedi: number;
  token: string;
  /** amministratore (AspNetUsers.Id) con cui il kiosk e' collegato: la sua credenziale offline invia la coda; assente nelle registrazioni piu' vecchie */
  idUtente?: string | null;
}

/** timbratura del kiosk in coda: PIN o badge NON verificati (li verifica il server all'invio), ora del dispositivo, sede, attivita' */
export interface KioskInCoda {
  /** id univoco generato dal dispositivo (anti-doppione sul server) */
  id: string;
  idAz_Sedi: number;
  /** PIN o badge digitati, CIFRATI (AES-GCM, chiave non estraibile in IndexedDB): restano sul dispositivo solo finche' la timbratura e' in coda, poi si cancellano */
  segreto: string | null;
  idAz_SubCommessaAttivita: number;
  idAz_SediReparto: number | null;
  dataDispositivo: string;
  stato: StatoCodaOffline;
  /** esito o motivo dello scarto, dal server (mai il nome del dipendente: sul dispositivo non ci sono dati dei dipendenti) */
  motivo?: string;
  inviataIl?: string;
}

/** elenco reparto - attivita' della sede salvato sul kiosk con la rete: nessun dato dei dipendenti */
export interface KioskOpzioniCopia {
  idAz_Sedi: number;
  aggiornataIl: string;
  validitaGiorni: number;
  opzioni: TimbraturaOpzioneModel[];
}

/*
 Kiosk senza rete, variante B "fiducia differita" (ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md §3.7, OFF.18):
   - senza rete il kiosk accetta PIN o badge SENZA verificarli e li mette in coda sul dispositivo con ora del dispositivo, sede, id univoco
     e attivita' (scelta dall'elenco della sede salvato quando c'era la rete, altrimenti quella di default del dipendente)
   - sul dispositivo non si salva nessun dato dei dipendenti: solo la coda (PIN o badge digitati, cancellati appena la timbratura e' stata
     inviata o scartata) e l'elenco reparto - attivita' della sede
   - al ritorno della rete la coda parte da sola: con il login dell'amministratore (inviaConSessione) oppure, senza login, con la credenziale
     offline di quell'amministratore (inviaConCredenziale, inviatore del registro comune); in entrambi i casi il server vuole anche il token del
     kiosk della sede, quindi la coda vale solo per il kiosk registrato (annullato con KioskAnnulla, le timbrature in coda vengono scartate)
   - il server verifica PIN e badge, ora e controlli come per la timbratura del kiosk; non riconosciuti = scartata (l'HR e' avvisato)
   - inviate e scartate restano visibili 7 giorni (pagina Timbratura della sede)
*/
@Injectable({
  providedIn: 'root'
})
export class KioskOfflineService {

  /** registrazione del kiosk su questo dispositivo (la scrive la pagina Kiosk) */
  public static readonly ChiaveRegistrazione = 'nvx.kiosk';
  private static readonly ChiaveCoda = 'nvx.kiosk.offline.coda';
  private static readonly ChiaveOpzioni = 'nvx.kiosk.offline.opzioni';
  private static readonly GiorniStorico = 7;
  private static readonly OpzioniIntervalloMinimoMs = 30 * 60 * 1000;
  private invioInCorso = false;
  private ultimoAggiornamentoOpzioni = 0;
  public readonly coda$ = new BehaviorSubject<KioskInCoda[]>(this.leggi());

  constructor(private timbraturaEvolutaService: TimbraturaEvolutaService,
              private authService: AuthService) {
    // rete tornata: con il login dell'amministratore si invia da qui; senza login ci pensa l'inviatore del registro offline comune
    if (IS_BROWSER) // nel prerender (fase F3 SEO) non c'e' window
      window.addEventListener('online', () => { void this.inviaConSessione(); });
  }

  /** registrazione del kiosk su questo dispositivo; null = il dispositivo non e' un kiosk */
  public Registrazione(): KioskRegistrazione | null {
    try {
      const r = JSON.parse(localStorage.getItem(KioskOfflineService.ChiaveRegistrazione) ?? 'null');
      return r?.token && r?.idAz_Sedi ? r as KioskRegistrazione : null;
    }
    catch { return null; }
  }

  private leggi(): KioskInCoda[] {
    try {
      const elementi = JSON.parse(localStorage.getItem(KioskOfflineService.ChiaveCoda) ?? '[]') as KioskInCoda[];
      const limite = Date.now() - KioskOfflineService.GiorniStorico * 86400000;
      return elementi.filter(x => x.stato === 'inCoda' || !x.inviataIl || new Date(x.inviataIl).getTime() >= limite);
    }
    catch { return []; }
  }

  private scrivi(coda: KioskInCoda[]) {
    try { localStorage.setItem(KioskOfflineService.ChiaveCoda, JSON.stringify(coda)); } catch { }
    this.coda$.next(coda);
  }

  private static nuovoId(): string {
    const casuale = typeof crypto !== 'undefined' && crypto.randomUUID ? crypto.randomUUID() : Date.now().toString(16) + Math.random().toString(16).slice(2);
    return casuale.replace(/[^A-Za-z0-9-]/g, '').slice(0, 64);
  }

  /** timbrature ancora da inviare */
  public get DaInviare(): number {
    return this.coda$.value.filter(x => x.stato === 'inCoda').length;
  }

  /** mette in coda la timbratura (PIN o badge NON verificati); null se il dispositivo non e' un kiosk registrato */
  public async accoda(pin: string | null, badge: string | null, opzione: TimbraturaOpzioneModel | null, quando: Date = new Date(), id?: string): Promise<KioskInCoda | null> {
    const reg = this.Registrazione();
    if (!reg || (!pin && !badge))
      return null;
    void PresenzeOfflineDb.richiediPersistenza();
    // PIN e badge solo cifrati: se non si puo' cifrare (WebCrypto o archivio non disponibili) la timbratura NON si salva in chiaro
    let segreto: string;
    try { segreto = await PresenzeOfflineDb.cifra(JSON.stringify({ pin: badge ? null : pin, badge: badge || null })); }
    catch { return null; }
    const item: KioskInCoda = {
      // `id` = lo stesso id del tentativo diretto al server (il server riconosce il doppione)
      id: id || KioskOfflineService.nuovoId(),
      idAz_Sedi: reg.idAz_Sedi,
      segreto,
      idAz_SubCommessaAttivita: opzione?.idAz_SubCommessaAttivita ?? 0,
      idAz_SediReparto: opzione?.idAz_SediReparto ?? null,
      dataDispositivo: TimbraturaOfflineService.oraLocale(quando),
      stato: 'inCoda'
    };
    this.scrivi([...this.leggi(), item]);
    return item;
  }

  /** toglie dalla lista un elemento (inviato o scartato) */
  public togli(id: string) {
    this.scrivi(this.leggi().filter(x => x.id !== id));
  }

  /** toglie l'elemento solo se e' ancora in coda (il tentativo diretto ha risposto in ritardo: la timbratura e' gia' sul server) */
  public togliSeInCoda(id: string) {
    this.scrivi(this.leggi().filter(x => !(x.id === id && x.stato === 'inCoda')));
  }

  /** toglie tutti gli elementi gia' inviati o scartati */
  public svuotaStorico() {
    this.scrivi(this.leggi().filter(x => x.stato === 'inCoda'));
  }

  // ── elenco reparto - attivita' della sede (copia con la rete) ──────

  private leggiOpzioni(): KioskOpzioniCopia | null {
    try { return JSON.parse(localStorage.getItem(KioskOfflineService.ChiaveOpzioni) ?? 'null') as KioskOpzioniCopia | null; }
    catch { return null; }
  }

  /** elenco della sede del kiosk ancora valido; null = nessun elenco (si timbra con l'attivita' di default del dipendente) */
  public Opzioni(): TimbraturaOpzioneModel[] | null {
    const reg = this.Registrazione();
    const copia = this.leggiOpzioni();
    if (!reg || !copia || copia.idAz_Sedi !== reg.idAz_Sedi)
      return null;
    const eta = Date.now() - new Date(copia.aggiornataIl).getTime();
    return eta >= 0 && eta <= copia.validitaGiorni * 86400000 && copia.opzioni.length > 1 ? copia.opzioni : null;
  }

  /** scarica e salva l'elenco della sede (solo con il login e la rete; non lancia, nessun dialog); al massimo ogni 30 minuti salvo `forza` */
  public async AggiornaOpzioni(forza = false): Promise<void> {
    const reg = this.Registrazione();
    if (!reg || this.authService.Token == null || !navigator.onLine)
      return;
    if (!forza && Date.now() - this.ultimoAggiornamentoOpzioni < KioskOfflineService.OpzioniIntervalloMinimoMs)
      return;
    this.ultimoAggiornamentoOpzioni = Date.now();
    try {
      const request = new GenericRequest<TimbraturaEvoluta_KioskOpzioniSedeInModel>(TimbraturaEvoluta_KioskOpzioniSedeInModel);
      request.data.idAz_Sedi = reg.idAz_Sedi;
      request.data.kioskToken = reg.token;
      const res = await firstValueFrom(this.timbraturaEvolutaService.KioskOpzioniSede(request, true));
      if (!res.success || !res.data)
        return;
      const copia: KioskOpzioniCopia = { idAz_Sedi: reg.idAz_Sedi, aggiornataIl: new Date().toISOString(), validitaGiorni: res.data.validitaGiorni, opzioni: res.data.opzioni };
      localStorage.setItem(KioskOfflineService.ChiaveOpzioni, JSON.stringify(copia));
    }
    catch { /* senza rete: resta la copia precedente */ }
  }

  /** cancella l'elenco (registrazione dimenticata) */
  public CancellaOpzioni() {
    try { localStorage.removeItem(KioskOfflineService.ChiaveOpzioni); } catch { }
  }

  // ── invio ──────

  /** invio con il login dell'amministratore con cui il kiosk e' collegato (rete tornata) */
  public async inviaConSessione(): Promise<void> {
    if (this.invioInCorso || !navigator.onLine || this.authService.Token == null || !this.Registrazione())
      return;
    this.invioInCorso = true;
    try {
      await this.inviaElementi(request => firstValueFrom(this.timbraturaEvolutaService.KioskOfflineStampSessione(request, true)));
    }
    finally {
      this.invioInCorso = false;
    }
  }

  /** invio con la credenziale offline (inviatore del registro comune): solo se la credenziale e' dell'amministratore con cui il kiosk e' registrato */
  public async inviaConCredenziale(context: OfflineSendContext): Promise<OfflineSendResult> {
    const reg = this.Registrazione();
    if (this.invioInCorso || !reg || !reg.idUtente || reg.idUtente !== context.identity.userId)
      return { sent: 0, failed: 0 };
    this.invioInCorso = true;
    try {
      return await this.inviaElementi(request => context.http.post<GenericResult<TimbraturaEvoluta_KioskOfflineStampOutModel>>('TimbraturaEvoluta/KioskOfflineStamp', request));
    }
    finally {
      this.invioInCorso = false;
    }
  }

  private async inviaElementi(invia: (request: GenericRequest<TimbraturaEvoluta_KioskOfflineStampInModel>) => Promise<GenericResult<TimbraturaEvoluta_KioskOfflineStampOutModel>>): Promise<OfflineSendResult> {
    const risultato: OfflineSendResult = { sent: 0, failed: 0 };
    const reg = this.Registrazione();
    if (!reg)
      return risultato;
    // in ordine di ora del dispositivo, solo quelli della sede di questo kiosk
    const ordinati = this.leggi().filter(x => x.stato === 'inCoda' && x.idAz_Sedi === reg.idAz_Sedi).sort((a, b) => a.dataDispositivo.localeCompare(b.dataDispositivo));
    for (let i = 0; i < ordinati.length; i++) {
      const item = ordinati[i];
      try {
        const request = new GenericRequest<TimbraturaEvoluta_KioskOfflineStampInModel>(TimbraturaEvoluta_KioskOfflineStampInModel);
        request.data.idAz_Sedi = item.idAz_Sedi;
        request.data.kioskToken = reg.token;
        const { pin, badge } = JSON.parse(await PresenzeOfflineDb.decifra(item.segreto ?? '')) as { pin: string | null, badge: string | null };
        request.data.pin = pin;
        request.data.badge = badge;
        request.data.idAz_SubCommessaAttivita = item.idAz_SubCommessaAttivita;
        request.data.idAz_SediReparto = item.idAz_SediReparto;
        request.data.dataDispositivo = item.dataDispositivo;
        request.data.idDispositivo = item.id;
        const res = await invia(request);
        const testo = res.messages?.filter(m => m.text).map(m => m.text).join(' ') || undefined;
        // troppi PIN o badge non riconosciuti da questo kiosk: la coda resta, si riprova piu' tardi
        if (res.success && res.data?.esito === KioskOfflineEsito.Riprova) {
          risultato.failed += ordinati.length - i;
          break;
        }
        // errore del server senza esito (database, timeout...): temporaneo, la timbratura resta in coda e si riprova; si scarta solo con un esito esplicito
        if (!res.success || !res.data) {
          risultato.failed++;
          continue;
        }
        const scartata = res.data.esito === KioskOfflineEsito.NonRiconosciuto || res.data.esito === KioskOfflineEsito.Scartata;
        const adesso = new Date().toISOString();
        // PIN e badge si cancellano subito: sul dispositivo restano solo ora, sede ed esito
        this.scrivi(this.leggi().map(x => x.id !== item.id ? x
          : { ...x, segreto: null, stato: (scartata ? 'scartata' : 'inviata') as StatoCodaOffline, inviataIl: adesso, motivo: testo || (scartata ? 'KO' : undefined) }));
        if (!scartata)
          risultato.sent++;
      }
      catch {
        // senza rete, server non raggiungibile, credenziale rifiutata o troppe richieste: gli altri restano in coda, si riprova
        risultato.failed += ordinati.length - i;
        break;
      }
    }
    return risultato;
  }
}
