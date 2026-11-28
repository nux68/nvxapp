/*
 Archivio locale del lavoro senza rete delle Presenze (IndexedDB): serve alle note spese, perche' con gli allegati
 (foto e PDF dei giustificativi, fino a 15 MB a nota) il localStorage (circa 5 MB per sito) non basta.
 Le timbrature sono pochi byte e restano nel localStorage (TimbraturaOfflineService).
 Ogni chiamata puo' fallire (browser in navigazione privata, spazio esaurito, archivio bloccato): chi chiama gestisce l'errore
 e, per una nota spese, dice all'utente che NON e' stata salvata.
 Archivio persistente (NS.12): navigator.storage.persist() chiede al browser di non cancellare i dati del sito (IndexedDB e localStorage,
 quindi anche la coda delle timbrature e del kiosk) quando lo spazio scarseggia; si chiede alla prima apertura dell'archivio e quando si accoda
 qualcosa. Il browser puo' rifiutare (o chiedere il permesso all'utente): in quel caso si lavora lo stesso.
*/

const DB_NAME = 'nvx-presenze-offline';
const DB_VERSION = 2;

export type PresenzeOfflineStore = 'noteSpese' | 'chiavi';

export class PresenzeOfflineDb {

  private static aperto: Promise<IDBDatabase> | null = null;
  private static persistenza: Promise<boolean> | null = null;

  /** chiede al browser di rendere persistente l'archivio del sito; true = concesso (si chiede una sola volta se concesso, altrimenti si riprova alla chiamata successiva) */
  public static richiediPersistenza(): Promise<boolean> {
    if (!PresenzeOfflineDb.persistenza) {
      PresenzeOfflineDb.persistenza = (async () => {
        try {
          if (typeof navigator === 'undefined' || !navigator.storage?.persist)
            return false;
          if (await navigator.storage.persisted?.())
            return true;
          return await navigator.storage.persist();
        }
        catch { return false; }
      })().then(concessa => {
        if (!concessa)
          PresenzeOfflineDb.persistenza = null;
        return concessa;
      });
    }
    return PresenzeOfflineDb.persistenza;
  }

  /** spazio ancora disponibile per il sito (byte, stima del browser); null = non noto */
  public static async spazioDisponibile(): Promise<number | null> {
    try {
      const stima = await navigator.storage?.estimate?.();
      return stima?.quota != null && stima.usage != null ? Math.max(0, stima.quota - stima.usage) : null;
    }
    catch { return null; }
  }

  private static apri(): Promise<IDBDatabase> {
    void PresenzeOfflineDb.richiediPersistenza();
    if (!PresenzeOfflineDb.aperto) {
      PresenzeOfflineDb.aperto = new Promise<IDBDatabase>((resolve, reject) => {
        if (typeof indexedDB === 'undefined') {
          reject(new Error('IndexedDB non disponibile'));
          return;
        }
        const richiesta = indexedDB.open(DB_NAME, DB_VERSION);
        richiesta.onupgradeneeded = () => {
          const db = richiesta.result;
          if (!db.objectStoreNames.contains('noteSpese'))
            db.createObjectStore('noteSpese', { keyPath: 'id' });
          if (!db.objectStoreNames.contains('chiavi'))
            db.createObjectStore('chiavi', { keyPath: 'id' });
        };
        richiesta.onsuccess = () => resolve(richiesta.result);
        richiesta.onerror = () => reject(richiesta.error ?? new Error('Apertura dell\'archivio locale non riuscita'));
        richiesta.onblocked = () => reject(new Error('Archivio locale bloccato'));
      }).catch(errore => {
        PresenzeOfflineDb.aperto = null;   // alla prossima chiamata si riprova
        throw errore;
      });
    }
    return PresenzeOfflineDb.aperto;
  }

  private static esegui<T>(store: PresenzeOfflineStore, modo: IDBTransactionMode, operazione: (s: IDBObjectStore) => IDBRequest<T>): Promise<T> {
    return PresenzeOfflineDb.apri().then(db => new Promise<T>((resolve, reject) => {
      const tx = db.transaction(store, modo);
      const richiesta = operazione(tx.objectStore(store));
      let risultato: T;
      richiesta.onsuccess = () => { risultato = richiesta.result; };
      tx.oncomplete = () => resolve(risultato);
      tx.onerror = () => reject(tx.error ?? richiesta.error);
      tx.onabort = () => reject(tx.error ?? new Error('Salvataggio nell\'archivio locale annullato'));
    }));
  }

  /**
   Cifratura di dati riservati della coda (PIN e badge del kiosk): AES-GCM con una chiave WebCrypto NON estraibile (extractable: false) salvata in
   IndexedDB. Chi legge il localStorage (o ne copia il contenuto) non puo' ricavare il PIN: la chiave non si puo' esportare, si usa solo dal browser
   di questo dispositivo. Non protegge da chi esegue codice nella pagina. Senza WebCrypto o IndexedDB lancia: il chiamante NON salva in chiaro.
  */
  private static chiaveCifratura(): Promise<CryptoKey> {
    return PresenzeOfflineDb.esegui<{ id: string, key: CryptoKey } | undefined>('chiavi', 'readonly', s => s.get('kiosk') as IDBRequest<{ id: string, key: CryptoKey } | undefined>)
      .then(async trovata => {
        if (trovata?.key)
          return trovata.key;
        const key = await crypto.subtle.generateKey({ name: 'AES-GCM', length: 256 }, false, ['encrypt', 'decrypt']);
        await PresenzeOfflineDb.esegui('chiavi', 'readwrite', s => s.put({ id: 'kiosk', key }));
        return key;
      });
  }

  public static async cifra(testo: string): Promise<string> {
    if (typeof crypto === 'undefined' || !crypto.subtle)
      throw new Error('WebCrypto non disponibile');
    const key = await PresenzeOfflineDb.chiaveCifratura();
    const iv = crypto.getRandomValues(new Uint8Array(12));
    const cifrato = new Uint8Array(await crypto.subtle.encrypt({ name: 'AES-GCM', iv }, key, new TextEncoder().encode(testo)));
    const tutto = new Uint8Array(iv.length + cifrato.length);
    tutto.set(iv);
    tutto.set(cifrato, iv.length);
    let s = '';
    tutto.forEach(b => s += String.fromCharCode(b));
    return btoa(s);
  }

  public static async decifra(b64: string): Promise<string> {
    const key = await PresenzeOfflineDb.chiaveCifratura();
    const tutto = Uint8Array.from(atob(b64), c => c.charCodeAt(0));
    const chiaro = await crypto.subtle.decrypt({ name: 'AES-GCM', iv: tutto.slice(0, 12) }, key, tutto.slice(12));
    return new TextDecoder().decode(chiaro);
  }

  public static tutti<T>(store: PresenzeOfflineStore): Promise<T[]> {
    return PresenzeOfflineDb.esegui<T[]>(store, 'readonly', s => s.getAll() as IDBRequest<T[]>);
  }

  public static salva<T extends { id: string }>(store: PresenzeOfflineStore, elemento: T): Promise<void> {
    return PresenzeOfflineDb.esegui(store, 'readwrite', s => s.put(elemento)).then((): void => undefined);
  }

  public static togli(store: PresenzeOfflineStore, id: string): Promise<void> {
    return PresenzeOfflineDb.esegui(store, 'readwrite', s => s.delete(id)).then((): void => undefined);
  }
}
