import { OfflineIdentity } from './offline-store.service';

/*
 Lavoro senza rete: contratto tra la parte comune (Infrastructure) e i moduli (ANALISI_INFRASTRUCTURE_OFFLINE.md, sezione 5).
 La parte comune non conosce nessun modulo: ogni modulo che sa lavorare senza rete dichiara, con un fornitore
 iOfflineUiProvider (offline-ui-<ramo>.service.ts, come i fornitori delle richieste), cosa offre.

   - Actions: le azioni della pagina "Lavoro senza rete" (titolo, icona, route). La route e' del modulo e deve funzionare
     senza login: si protegge con offlineIdentityGuard, non con authenticatedGuard.
   - Senders: gli "inviatori" della coda. Quando la rete torna (e c'e' una credenziale valida) la parte comune li chiama uno
     dopo l'altro; ognuno invia quello che ha in coda con la credenziale offline (context.http) a endpoint [OfflineDeviceOnly].
*/

/** azione della pagina "Lavoro senza rete" */
export interface OfflineUiAction {
  /** identificativo univoco dell'azione (es. "<modulo>.<azione>") */
  key: string;
  /** chiave transloco del titolo */
  title: string;
  /** chiave transloco di una riga di spiegazione (facoltativa) */
  description?: string;
  /** nome ionicon (default "create-outline") */
  icon?: string;
  /** route del modulo (deve funzionare senza login) */
  url: string;
}

/** cosa riceve un inviatore: chi sta inviando e come chiamare il server */
export interface OfflineSendContext {
  /** identita' offline dell'utente a cui appartiene la credenziale: invia SOLO gli elementi di questo utente (identity.userId) */
  identity: OfflineIdentity;
  /** chiama le API del server con la credenziale offline (solo endpoint [OfflineDeviceOnly]) */
  http: {
    post<T>(path: string, body: unknown): Promise<T>;
  };
}

/** esito di un invio, per l'avviso all'utente */
export interface OfflineSendResult {
  /** elementi inviati e tolti dalla coda */
  sent: number;
  /** elementi rimasti in coda perche' l'invio e' fallito (verranno ritentati) */
  failed: number;
}

/** inviatore della coda di un modulo */
export interface OfflineQueueSender {
  /** identificativo univoco (es. "<modulo>.<coda>") */
  key: string;
  /** chiave transloco del nome della coda */
  title: string;
  /** elementi in coda (di qualsiasi utente: serve a mostrare il contatore); 0 = niente da inviare */
  pending: () => number | Promise<number>;
  /** invia gli elementi in coda dell'utente del contesto; non deve lanciare: gli errori si contano in "failed" */
  send: (context: OfflineSendContext) => Promise<OfflineSendResult>;
}

export interface iOfflineUiProvider {
  readonly Actions: OfflineUiAction[];
  readonly Senders: OfflineQueueSender[];
}
