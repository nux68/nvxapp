import { Injectable } from '@angular/core';
import { IS_BROWSER } from '../infrastructure/platform';
import { BehaviorSubject, firstValueFrom } from 'rxjs';
import { GenericRequest } from '../../ClientServer-Service/ModelsBase/generic-request';
import { GenericResult } from '../../ClientServer-Service/ModelsBase/generic-result';
import { TimbraturaEvolutaService } from '../../ClientServer-Service/GestionePresenze/TimbraturaEvoluta/timbratura-evoluta.service';
import { TimbraturaEvoluta_StampInModel, TimbraturaEvoluta_StampOutModel } from '../../ClientServer-Service/GestionePresenze/TimbraturaEvoluta/Models/timbratura-evoluta-model';
import { OfflineSendContext, OfflineSendResult } from '../infrastructure/offline-ui.model';
import { AuthService } from '../infrastructure/auth.service';
import { PresenzeOfflineDatiService } from './presenze-offline-dati.service';
import { PresenzeOfflineDb } from './presenze-offline-db';

/** stato di un elemento della coda: da inviare, inviato (resta visibile qualche giorno) o scartato dal server (con il motivo) */
export type StatoCodaOffline = 'inCoda' | 'inviata' | 'scartata';

/** timbratura in coda: dati della richiesta con l'ora del dispositivo, legata all'utente che l'ha fatta */
export interface TimbraturaInCoda {
  /** id univoco generato dal dispositivo: va al server (anti-doppione) */
  id: string;
  /** utente (AspNetUsers.Id) che ha timbrato; vuoto = elemento della versione precedente, senza utente */
  idUtente: string;
  /** "sede" = Timbratura in sede, "normale" = pagina Timbratura */
  tipo: 'sede' | 'normale';
  dati: TimbraturaEvoluta_StampInModel;
  dataDispositivo: string;
  stato: StatoCodaOffline;
  /** motivo del rifiuto del server (stato "scartata") o avviso dell'invio: resta visibile finche' l'utente non la toglie */
  motivo?: string;
  inviataIl?: string;
}

/*
 Timbrature senza rete (ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md, OFF.1-OFF.9): se la chiamata fallisce per la rete
 (o il browser e' offline, anche senza login) la timbratura resta nel localStorage con l'ora del dispositivo, l'utente e un id univoco.
   - la coda e' legata all'utente: si inviano solo gli elementi dell'utente collegato (o della credenziale del dispositivo);
     quelli di un altro utente restano e si mostrano come tali; quelli della versione precedente (senza utente) non partono da soli:
     l'utente li invia "come utente attuale" o li toglie
   - invio con il login (sessione) quando c'e', altrimenti con la credenziale offline del dispositivo (inviatore registrato nel
     registro comune): API TimbraturaEvoluta/OfflineStamp, [OfflineDeviceOnly]
   - il server rifa tutti i controlli: duplicati (stesso id) ignorati, attivita' non piu' valida o mancante -> attivita' di default + anomalia
     (la timbratura non si scarta), oltre il limite delle differite o QR non valido -> scartata con il motivo
   - inviate e scartate restano visibili 7 giorni; un errore di rete o un rifiuto della credenziale lascia l'elemento in coda
*/
@Injectable({
  providedIn: 'root'
})
export class TimbraturaOfflineService {

  private static readonly Chiave = 'nvx.timbrature.offline';
  private static readonly GiorniStorico = 7;
  private invioInCorso = false;
  public readonly coda$ = new BehaviorSubject<TimbraturaInCoda[]>(this.leggi());

  constructor(private timbraturaEvolutaService: TimbraturaEvolutaService,
              private authService: AuthService,
              private dati: PresenzeOfflineDatiService) {
    // rete tornata: con il login si invia da qui; senza login ci pensa l'inviatore del registro offline comune (OfflineService.SendAll)
    if (IS_BROWSER) // nel prerender (fase F3 SEO) non c'e' window
      window.addEventListener('online', () => { void this.inviaCoda(); });
  }

  private leggi(): TimbraturaInCoda[] {
    try {
      const elementi = JSON.parse(localStorage.getItem(TimbraturaOfflineService.Chiave) ?? '[]') as any[];
      const limite = Date.now() - TimbraturaOfflineService.GiorniStorico * 86400000;
      return elementi
        // elementi della versione precedente: {id, dati, dataDispositivo, scartata?} senza utente
        .map(x => ({
          ...x,
          idUtente: x.idUtente ?? '',
          tipo: x.tipo ?? 'sede',
          stato: x.stato ?? (x.scartata ? 'scartata' : 'inCoda'),
          motivo: x.motivo ?? x.scartata
        } as TimbraturaInCoda))
        .filter(x => x.stato === 'inCoda' || !x.inviataIl || new Date(x.inviataIl).getTime() >= limite);
    }
    catch { return []; }
  }

  private scrivi(coda: TimbraturaInCoda[]) {
    try { localStorage.setItem(TimbraturaOfflineService.Chiave, JSON.stringify(coda)); } catch { }
    this.coda$.next(coda);
  }

  static oraLocale(d: Date): string {
    const p = (n: number) => n.toString().padStart(2, '0');
    return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}T${p(d.getHours())}:${p(d.getMinutes())}:${p(d.getSeconds())}`;
  }

  static nuovoId(): string {
    const casuale = typeof crypto !== 'undefined' && crypto.randomUUID ? crypto.randomUUID() : Date.now().toString(16) + Math.random().toString(16).slice(2);
    return casuale.replace(/[^A-Za-z0-9-]/g, '').slice(0, 64);
  }

  /** utente a cui si legano le timbrature in coda: quello che sta lavorando; null = nessun utente noto (non si puo' accodare) */
  public get IdUtente(): string | null {
    return this.dati.IdUtente();
  }

  /** elementi dell'utente che sta lavorando */
  public Miei(coda: TimbraturaInCoda[] = this.coda$.value): TimbraturaInCoda[] {
    const idUtente = this.IdUtente;
    return coda.filter(x => !!idUtente && x.idUtente === idUtente);
  }

  /** elementi di un altro utente: non si inviano, partono al suo prossimo collegamento */
  public DiAltri(coda: TimbraturaInCoda[] = this.coda$.value): TimbraturaInCoda[] {
    const idUtente = this.IdUtente;
    return coda.filter(x => x.idUtente !== '' && x.idUtente !== idUtente);
  }

  /** elementi della versione precedente, senza utente: serve una scelta dell'utente */
  public SenzaUtente(coda: TimbraturaInCoda[] = this.coda$.value): TimbraturaInCoda[] {
    return coda.filter(x => x.idUtente === '');
  }

  /** elementi ancora da inviare (di qualsiasi utente) */
  public get DaInviare(): number {
    return this.coda$.value.filter(x => x.stato === 'inCoda' && x.idUtente !== '').length;
  }

  /**
   * mette in coda una timbratura dell'utente che sta lavorando; `dati` ha gia' il codice del QR (non il ticket, che vale 3 minuti).
   * Se `dati.idDispositivo` e' valorizzato (lo stesso id del tentativo diretto al server) resta quello: il server riconosce il doppione.
   */
  accoda(dati: TimbraturaEvoluta_StampInModel, tipo: 'sede' | 'normale' = 'sede', quando?: Date): TimbraturaInCoda | null {
    const idUtente = this.IdUtente;
    if (!idUtente)
      return null;
    // archivio del sito persistente (anche il localStorage): il browser non lo cancella sotto pressione di spazio
    void PresenzeOfflineDb.richiediPersistenza();
    const ora = TimbraturaOfflineService.oraLocale(quando ?? new Date());
    const id = dati.idDispositivo || TimbraturaOfflineService.nuovoId();
    const copia: TimbraturaEvoluta_StampInModel = { ...dati, ticket: null, offline: true, dataDispositivo: ora, idDispositivo: id, normale: tipo === 'normale' };
    const item: TimbraturaInCoda = { id, idUtente, tipo, dati: copia, dataDispositivo: ora, stato: 'inCoda' };
    this.scrivi([...this.leggi(), item]);
    return item;
  }

  togli(id: string) {
    this.scrivi(this.leggi().filter(x => x.id !== id));
  }

  /** toglie l'elemento solo se e' ancora in coda (il tentativo diretto ha risposto in ritardo: la timbratura e' gia' sul server) */
  togliSeInCoda(id: string) {
    this.scrivi(this.leggi().filter(x => !(x.id === id && x.stato === 'inCoda')));
  }

  /** elemento della versione precedente (senza utente): si manda come utente attuale */
  assegnaAUtenteAttuale(id: string) {
    const idUtente = this.IdUtente;
    if (!idUtente)
      return;
    this.scrivi(this.leggi().map(x => x.id === id && x.idUtente === '' ? { ...x, idUtente } : x));
    void this.inviaCoda();
  }

  /** riprova un elemento scartato */
  riprova(id: string) {
    this.scrivi(this.leggi().map(x => x.id === id && x.stato === 'scartata' ? { ...x, stato: 'inCoda' as StatoCodaOffline, motivo: undefined, inviataIl: undefined } : x));
    void this.inviaCoda();
  }

  /** invia, con il login, le timbrature in coda dell'utente collegato, in ordine di ora; si ferma al primo errore di rete */
  async inviaCoda(): Promise<void> {
    if (this.invioInCorso || !navigator.onLine || this.authService.Token == null || !this.IdUtente)
      return;
    this.invioInCorso = true;
    try {
      await this.inviaElementi(this.Miei().filter(x => x.stato === 'inCoda'), request => firstValueFrom(this.timbraturaEvolutaService.Stamp(request, true)));
    }
    finally {
      this.invioInCorso = false;
    }
  }

  /** invio con la credenziale offline del dispositivo (inviatore del registro comune): solo gli elementi dell'utente della credenziale */
  async inviaConCredenziale(context: OfflineSendContext): Promise<OfflineSendResult> {
    if (this.invioInCorso)
      return { sent: 0, failed: 0 };
    this.invioInCorso = true;
    try {
      const daInviare = this.leggi().filter(x => x.stato === 'inCoda' && x.idUtente === context.identity.userId);
      return await this.inviaElementi(daInviare, request => context.http.post<GenericResult<TimbraturaEvoluta_StampOutModel>>('TimbraturaEvoluta/OfflineStamp', request));
    }
    finally {
      this.invioInCorso = false;
    }
  }

  private async inviaElementi(elementi: TimbraturaInCoda[],
                              invia: (request: GenericRequest<TimbraturaEvoluta_StampInModel>) => Promise<GenericResult<TimbraturaEvoluta_StampOutModel>>): Promise<OfflineSendResult> {
    const risultato: OfflineSendResult = { sent: 0, failed: 0 };
    // in ordine di ora del dispositivo (il ricalcolo del giorno si fa dopo ogni timbratura)
    const ordinati = [...elementi].sort((a, b) => a.dataDispositivo.localeCompare(b.dataDispositivo));
    for (let i = 0; i < ordinati.length; i++) {
      const item = ordinati[i];
      try {
        const request = new GenericRequest<TimbraturaEvoluta_StampInModel>(TimbraturaEvoluta_StampInModel);
        request.data = { ...item.dati, idDispositivo: item.id, offline: true };
        const res = await invia(request);
        const testo = res.messages?.filter(m => m.text).map(m => m.text).join(' ') || undefined;
        // errore senza esito del server (database, timeout...): temporaneo, resta in coda e si riprova; si scarta solo con uno scarto esplicito (Scartata)
        if (!res.success || !res.data) {
          risultato.failed++;
          continue;
        }
        const adesso = new Date().toISOString();
        const scartata = res.data.scartata === true;
        this.scrivi(this.leggi().map(x => x.id !== item.id ? x
          : !scartata ? { ...x, stato: 'inviata' as StatoCodaOffline, inviataIl: adesso, motivo: testo }
                      : { ...x, stato: 'scartata' as StatoCodaOffline, inviataIl: adesso, motivo: testo || 'KO' }));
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
