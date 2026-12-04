import { Injectable } from '@angular/core';
import { IS_BROWSER } from '../infrastructure/platform';
import { HttpClient, HttpContext } from '@angular/common/http';
import { BehaviorSubject, firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { NVX_SENZA_DIALOG_ERRORI } from '../../http/http-interceptor';
import { GenericRequest } from '../../ClientServer-Service/ModelsBase/generic-request';
import { GenericResult } from '../../ClientServer-Service/ModelsBase/generic-result';
import { ModelResult } from '../../ClientServer-Service/ModelsBase/model-result';
import { Dip_GG_Richiesta_Body_NotaSpesa } from '../../ClientServer-Service/GestionePresenze/Dip_GG_Richiesta/Models/dip-gg-richiesta-model';
import { OfflineSendContext, OfflineSendResult } from '../infrastructure/offline-ui.model';
import { AuthService } from '../infrastructure/auth.service';
import { PresenzeOfflineDb } from './presenze-offline-db';
import { PresenzeOfflineDatiService } from './presenze-offline-dati.service';
import { StatoCodaOffline, TimbraturaOfflineService } from './timbratura-offline.service';

/** coda piena: la nota non si salva e l'utente ne sa il motivo (numero di note, peso degli allegati o spazio del dispositivo) */
export class NotaSpesaCodaLimiteError extends Error {
  constructor(public readonly motivo: 'numero' | 'byte' | 'spazio', public readonly totaleMb: number = 0) {
    super('Coda delle note spese al limite: ' + motivo);
  }
}

/** corpo dell'invio (stesso schema del server: Dip_GG_NotaSpesaOffline_InviaInModel) */
export class NotaSpesaOffline_InviaInModel {
  public idDispositivo: string = '';
  /** Dip_GG_Richiesta_Body_NotaSpesa in JSON, con gli allegati in base64 */
  public dati: string = '';
  public dataDispositivo: string | null = null;
}
export class NotaSpesaOffline_InviaOutModel extends ModelResult {
  public duplicato: boolean = false;
  /** lo stesso id e' in elaborazione adesso: non e' scartata, si riprova piu' tardi */
  public inCorso: boolean = false;
  /** rifiuto definitivo del server (con il motivo): ogni altro errore e' temporaneo e la nota resta in coda */
  public scartata: boolean = false;
  public idDip_GG_Richiesta: number | null = null;
}

/** nota spese in coda: dati, spese e allegati (contenuto in base64), legata all'utente che l'ha compilata */
export interface NotaSpesaInCoda {
  /** id univoco generato dal dispositivo: va al server (anti-doppione) */
  id: string;
  idUtente: string;
  stato: StatoCodaOffline;
  dataDispositivo: string;
  descrizione: string;
  totale: number;
  numeroSpese: number;
  /** dimensione degli allegati (byte) */
  byteAllegati: number;
  /** corpo della nota; a invio riuscito gli allegati si svuotano (non servono piu') */
  dati: Dip_GG_Richiesta_Body_NotaSpesa;
  motivo?: string;
  inviataIl?: string;
}

/*
 Note spese senza rete (ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OFFLINE.md): la nota compilata senza rete (con le sue spese e gli allegati: foto e PDF
 dei giustificativi) resta sul dispositivo, in IndexedDB (il localStorage non basta per gli allegati), legata all'utente. Al ritorno della rete
 parte da sola: con il login se c'e' (Dip_GG_NotaSpesaOffline/InviaConSessione), altrimenti con la credenziale del dispositivo (inviatore
 registrato nel registro offline comune, Dip_GG_NotaSpesaOffline/Invia). Il server rifa gli stessi controlli della richiesta online e ignora un
 secondo invio dello stesso id. Inviate e scartate (con il motivo) restano visibili 7 giorni; gli allegati delle inviate si cancellano subito.
 Limiti della coda (NS.12): al massimo MaxNote note in attesa (di tutti gli utenti del dispositivo) e MaxMb MB di allegati in tutto, e comunque lo
 spazio del browser; oltre, la nota non si salva e si dice perche' (NotaSpesaCodaLimiteError). Archivio persistente: PresenzeOfflineDb.richiediPersistenza().
*/
@Injectable({
  providedIn: 'root'
})
export class NotaSpesaOfflineService {

  private static readonly GiorniStorico = 7;
  /** note in attesa di invio sul dispositivo (di tutti gli utenti) */
  public static readonly MaxNote = 20;
  /** allegati in attesa di invio sul dispositivo, in MB (di tutte le note in coda) */
  public static readonly MaxMb = 100;
  private invioInCorso = false;
  public readonly coda$ = new BehaviorSubject<NotaSpesaInCoda[]>([]);

  constructor(private http: HttpClient,
              private authService: AuthService,
              private dati: PresenzeOfflineDatiService) {
    void this.carica();
    if (IS_BROWSER) // nel prerender (fase F3 SEO) non c'e' window
      window.addEventListener('online', () => { void this.inviaCoda(); });
  }

  /** rilegge la coda dall'archivio locale (e toglie le inviate/scartate oltre i 7 giorni) */
  public async carica(): Promise<NotaSpesaInCoda[]> {
    try {
      const limite = Date.now() - NotaSpesaOfflineService.GiorniStorico * 86400000;
      const tutte = await PresenzeOfflineDb.tutti<NotaSpesaInCoda>('noteSpese');
      const vive: NotaSpesaInCoda[] = [];
      for (const n of tutte) {
        if (n.stato !== 'inCoda' && n.inviataIl && new Date(n.inviataIl).getTime() < limite)
          await PresenzeOfflineDb.togli('noteSpese', n.id).catch((): void => undefined);
        else
          vive.push(n);
      }
      vive.sort((a, b) => a.dataDispositivo.localeCompare(b.dataDispositivo));
      this.coda$.next(vive);
      return vive;
    } catch {
      return this.coda$.value;
    }
  }

  public get IdUtente(): string | null {
    return this.dati.IdUtente();
  }

  public Miei(coda: NotaSpesaInCoda[] = this.coda$.value): NotaSpesaInCoda[] {
    const idUtente = this.IdUtente;
    return coda.filter(x => !!idUtente && x.idUtente === idUtente);
  }

  public DiAltri(coda: NotaSpesaInCoda[] = this.coda$.value): NotaSpesaInCoda[] {
    const idUtente = this.IdUtente;
    return coda.filter(x => x.idUtente !== idUtente);
  }

  /** note ancora da inviare (di qualsiasi utente), per il contatore del registro comune */
  public async DaInviare(): Promise<number> {
    return (await this.carica()).filter(x => x.stato === 'inCoda').length;
  }

  /**
   * Salva la nota nell'archivio locale. Lancia se il salvataggio non riesce (archivio non disponibile o pieno): la nota NON e' salvata
   * e il chiamante deve dirlo all'utente senza svuotare il modulo.
   */
  public async accoda(corpo: Dip_GG_Richiesta_Body_NotaSpesa, byteAllegati: number, id?: string): Promise<NotaSpesaInCoda> {
    const idUtente = this.IdUtente;
    if (!idUtente)
      throw new Error('Utente non noto: la nota non si puo\' salvare');
    void PresenzeOfflineDb.richiediPersistenza();
    // limiti complessivi della coda: numero di note e peso degli allegati (le note gia' inviate o scartate non contano: gli allegati delle inviate sono cancellati)
    const inCoda = (await this.carica()).filter(x => x.stato === 'inCoda');
    if (inCoda.length >= NotaSpesaOfflineService.MaxNote)
      throw new NotaSpesaCodaLimiteError('numero');
    const totaleByte = inCoda.reduce((t, x) => t + (x.byteAllegati || 0), 0) + byteAllegati;
    if (totaleByte > NotaSpesaOfflineService.MaxMb * 1024 * 1024)
      throw new NotaSpesaCodaLimiteError('byte', Math.ceil(totaleByte / (1024 * 1024)));
    // spazio del browser: gli allegati sono in base64 (circa 4/3 del peso)
    const libero = await PresenzeOfflineDb.spazioDisponibile();
    if (libero != null && libero < byteAllegati * 1.4 + 1024 * 1024)
      throw new NotaSpesaCodaLimiteError('spazio');
    const spese = corpo.spese ?? [];
    const item: NotaSpesaInCoda = {
      // `id` = lo stesso id del tentativo diretto al server (il server riconosce il doppione)
      id: id || TimbraturaOfflineService.nuovoId(),
      idUtente,
      stato: 'inCoda',
      dataDispositivo: TimbraturaOfflineService.oraLocale(new Date()),
      descrizione: corpo.descrizione ?? '',
      totale: Math.round(spese.reduce((t, s) => t + (Number(s.importo) || 0), 0) * 100) / 100,
      numeroSpese: spese.length,
      byteAllegati,
      dati: corpo
    };
    await PresenzeOfflineDb.salva('noteSpese', item);
    this.coda$.next([...this.coda$.value, item]);
    return item;
  }

  /** toglie la nota solo se e' ancora in coda (il tentativo diretto ha risposto in ritardo: la nota e' gia' sul server) */
  public async togliSeInCoda(id: string): Promise<void> {
    if ((await this.carica()).some(x => x.id === id && x.stato === 'inCoda'))
      await this.togli(id);
  }

  public async togli(id: string): Promise<void> {
    await PresenzeOfflineDb.togli('noteSpese', id);
    this.coda$.next(this.coda$.value.filter(x => x.id !== id));
  }

  public async riprova(id: string): Promise<void> {
    const item = this.coda$.value.find(x => x.id === id);
    if (!item || item.stato !== 'scartata')
      return;
    await this.aggiorna({ ...item, stato: 'inCoda', motivo: undefined, inviataIl: undefined });
    void this.inviaCoda();
  }

  private async aggiorna(item: NotaSpesaInCoda): Promise<void> {
    await PresenzeOfflineDb.salva('noteSpese', item);
    this.coda$.next(this.coda$.value.map(x => x.id === item.id ? item : x));
  }

  /** invio con il login: le note dell'utente collegato, in ordine di compilazione */
  public async inviaCoda(): Promise<void> {
    if (this.invioInCorso || !navigator.onLine || this.authService.Token == null || !this.IdUtente)
      return;
    this.invioInCorso = true;
    try {
      const miei = this.Miei(await this.carica()).filter(x => x.stato === 'inCoda');
      await this.inviaElementi(miei, request => firstValueFrom(this.http.post<GenericResult<NotaSpesaOffline_InviaOutModel>>(
        environment.remoteData.apiUri + 'Dip_GG_NotaSpesaOffline/InviaConSessione', request, { context: new HttpContext().set(NVX_SENZA_DIALOG_ERRORI, true) })));
    } finally {
      this.invioInCorso = false;
    }
  }

  /** invio con la credenziale offline del dispositivo (inviatore del registro comune): solo le note dell'utente della credenziale */
  public async inviaConCredenziale(context: OfflineSendContext): Promise<OfflineSendResult> {
    if (this.invioInCorso)
      return { sent: 0, failed: 0 };
    this.invioInCorso = true;
    try {
      const daInviare = (await this.carica()).filter(x => x.stato === 'inCoda' && x.idUtente === context.identity.userId);
      return await this.inviaElementi(daInviare, request => context.http.post<GenericResult<NotaSpesaOffline_InviaOutModel>>('Dip_GG_NotaSpesaOffline/Invia', request));
    } finally {
      this.invioInCorso = false;
    }
  }

  private async inviaElementi(elementi: NotaSpesaInCoda[],
                              invia: (request: GenericRequest<NotaSpesaOffline_InviaInModel>) => Promise<GenericResult<NotaSpesaOffline_InviaOutModel>>): Promise<OfflineSendResult> {
    const risultato: OfflineSendResult = { sent: 0, failed: 0 };
    for (let i = 0; i < elementi.length; i++) {
      const item = elementi[i];
      try {
        const request = new GenericRequest<NotaSpesaOffline_InviaInModel>(NotaSpesaOffline_InviaInModel);
        request.data.idDispositivo = item.id;
        request.data.dati = JSON.stringify(item.dati);
        request.data.dataDispositivo = item.dataDispositivo;
        const res = await invia(request);
        if (res.success && res.data?.inCorso) {
          risultato.failed++;   // stesso id in elaborazione sul server: si riprova al prossimo invio
          continue;
        }
        const adesso = new Date().toISOString();
        const testo = res.messages?.filter(m => m.text).map(m => m.text).join(' ') || undefined;
        // errore senza esito del server (database, timeout...): temporaneo, resta in coda e si riprova; si scarta solo con uno scarto esplicito
        if (!res.success || !res.data) {
          risultato.failed++;
          continue;
        }
        if (!res.data.scartata) {
          // inviata: gli allegati non servono piu' (si libera lo spazio), la nota resta visibile qualche giorno
          const senzaAllegati: Dip_GG_Richiesta_Body_NotaSpesa = { ...item.dati, spese: (item.dati.spese ?? []).map(s => ({ ...s, allegati: s.allegati.map(a => ({ ...a, contenuto: '' })) })) };
          await this.aggiorna({ ...item, stato: 'inviata', inviataIl: adesso, motivo: testo, dati: senzaAllegati });
          risultato.sent++;
        } else
          await this.aggiorna({ ...item, stato: 'scartata', inviataIl: adesso, motivo: testo || 'KO' });
      } catch {
        // senza rete, server non raggiungibile, credenziale rifiutata o troppe richieste: resta in coda, si riprova
        risultato.failed += elementi.length - i;
        break;
      }
    }
    return risultato;
  }
}
