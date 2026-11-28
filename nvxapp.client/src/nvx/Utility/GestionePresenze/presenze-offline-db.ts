/*
 Archivio locale del lavoro senza rete delle Presenze (IndexedDB): serve alle note spese, perche' con gli allegati
 (foto e PDF dei giustificativi, fino a 15 MB a nota) il localStorage (circa 5 MB per sito) non basta.
 Le timbrature sono pochi byte e restano nel localStorage (TimbraturaOfflineService).
 Ogni chiamata puo' fallire (browser in navigazione privata, spazio esaurito, archivio bloccato): chi chiama gestisce l'errore
 e, per una nota spese, dice all'utente che NON e' stata salvata.
*/

const DB_NAME = 'nvx-presenze-offline';
const DB_VERSION = 1;

export type PresenzeOfflineStore = 'noteSpese';

export class PresenzeOfflineDb {

  private static aperto: Promise<IDBDatabase> | null = null;

  private static apri(): Promise<IDBDatabase> {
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
