import { Injectable } from '@angular/core';
import { LoadingController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';

/** esito di una chiamata con tempo limite: risposta arrivata, oppure tempo scaduto (la chiamata prosegue in secondo piano: `tardiva`) */
export interface EsitoConLimite<T> {
  scaduto: boolean;
  /** risposta (solo se non e' scaduto il tempo) */
  valore?: T;
  /** risposta in arrivo della chiamata ancora viva (solo se e' scaduto il tempo) */
  tardiva?: Promise<T>;
}

/*
 Riscontro all'utente durante l'attesa delle richieste che si possono fare anche senza rete (timbrature, note spese, kiosk):
   - un indicatore di caricamento Ionic con messaggio (che cambia con la fase) copre la pagina dal tocco alla fine: niente doppi tocchi
   - conLimite: la chiamata al server aspetta al massimo LimiteServerMs; scaduto il tempo la richiesta va in coda sul dispositivo,
     ma la chiamata NON si interrompe (potrebbe essere gia' stata registrata dal server): se risponde in ritardo si toglie dalla coda.
 Testi: attendance.offline.attesa.* (it/en).
*/
@Injectable({
  providedIn: 'root'
})
export class AttesaOfflineService {

  /** attesa massima della risposta del server prima di salvare sul dispositivo */
  public static readonly LimiteServerMs = 8000;
  /** dopo questo tempo il messaggio dice che il server tarda a rispondere */
  private static readonly SogliaLentoMs = 3000;

  private indicatore: Promise<HTMLIonLoadingElement> | null = null;

  constructor(private loadingCtrl: LoadingController,
              private transloco: TranslocoService) { }

  private testo(chiave: string): string {
    return this.transloco.translate('attendance.offline.attesa.' + chiave);
  }

  /** mostra l'indicatore con il messaggio della fase (se e' gia' visibile cambia solo il messaggio) */
  public mostra(chiave: string): void {
    if (this.indicatore) {
      this.messaggio(chiave);
      return;
    }
    const nuovo = this.loadingCtrl.create({ message: this.testo(chiave), backdropDismiss: false, spinner: 'crescent' })
      .then(async l => { await l.present(); return l; });
    nuovo.catch((): void => undefined);
    this.indicatore = nuovo;
  }

  /** cambia il messaggio dell'indicatore visibile */
  public messaggio(chiave: string): void {
    this.indicatore?.then(l => { l.message = this.testo(chiave); }).catch((): void => undefined);
  }

  /** toglie l'indicatore (puo' essere chiamato piu' volte) */
  public async nascondi(): Promise<void> {
    const corrente = this.indicatore;
    this.indicatore = null;
    if (!corrente)
      return;
    try { await (await corrente).dismiss(); } catch { /* indicatore gia' chiuso */ }
  }

  /**
   * Aspetta la chiamata al massimo `ms`. Con una risposta o un errore della chiamata si comporta come il suo await (l'errore si rilancia);
   * allo scadere del tempo ritorna `scaduto` e la chiamata resta viva: `tardiva` e' la sua risposta (mai un errore non gestito).
   */
  public async conLimite<T>(chiamata: Promise<T>, ms: number = AttesaOfflineService.LimiteServerMs): Promise<EsitoConLimite<T>> {
    let timerScaduto: any;
    let timerLento: any;
    const scadenza = new Promise<null>(resolve => { timerScaduto = setTimeout(() => resolve(null), ms); });
    if (this.indicatore && ms > AttesaOfflineService.SogliaLentoMs)
      timerLento = setTimeout(() => this.messaggio('lento'), AttesaOfflineService.SogliaLentoMs);
    try {
      const r = await Promise.race([chiamata.then(valore => ({ valore })), scadenza]);
      if (r === null) {
        chiamata.catch((): void => undefined);
        return { scaduto: true, tardiva: chiamata };
      }
      return { scaduto: false, valore: r.valore };
    }
    finally {
      clearTimeout(timerScaduto);
      clearTimeout(timerLento);
    }
  }
}
