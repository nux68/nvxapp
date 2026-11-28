import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable } from 'rxjs';

/*
 Lavoro senza rete (ANALISI_INFRASTRUCTURE_OFFLINE.md): cio' che resta sul dispositivo dopo un login, per poter
 lavorare quando la rete non c'e'.

 Si salvano (localStorage, per questo browser/dispositivo):
   - l'identificativo del dispositivo: generato una volta, resta anche dopo il logout (una nuova registrazione
     dallo stesso dispositivo sostituisce la credenziale precedente sul server)
   - l'identita' offline: credenziale, utente (id, nome visualizzato), azienda, date
 La credenziale NON e' il login: il server la accetta solo sugli endpoint che i moduli marcano come "DeviceOffline" e
 ogni altra API la rifiuta. Resta comunque un segreto: chi ha accesso al browser del dispositivo la puo' leggere
 (come per qualsiasi dato salvato nel browser); per questo ha una scadenza (30 giorni, rinnovata a ogni login) e si
 revoca da "I miei dispositivi", dall'HR, al cambio password e alla disattivazione dell'utente.
 I dati in coda dei moduli NON sono qui: li salvano e li cancellano i moduli.
*/

/** identita' salvata sul dispositivo dopo un login riuscito, usabile senza rete */
export interface OfflineIdentity {
  /** identificativo del dispositivo (OfflineStoreService.DeviceId) */
  deviceId: string;
  /** credenziale offline: va solo nell'intestazione dedicata (OfflineHttpService), mai altrove */
  credential: string;
  /** scadenza della credenziale (ISO) */
  expiresAt: string;
  /** id dell'utente (AspNetUsers.Id): i moduli lo salvano negli elementi in coda per sapere di chi sono */
  userId: string;
  /** nome da mostrare (Cognome Nome se noto, altrimenti il nome utente) */
  displayName: string;
  userName: string;
  /** azienda per cui e' stata rilasciata la credenziale */
  idCompany: number;
  /** quando e' stata salvata (ISO) */
  savedAt: string;
}

@Injectable({
  providedIn: 'root'
})
export class OfflineStoreService {

  private static readonly IdentityKey = 'nvx-offline-identity';
  private static readonly DeviceKey = 'nvx-offline-device-id';

  private identitySubject = new BehaviorSubject<OfflineIdentity | null>(null);

  constructor() {
    this.identitySubject.next(this.read());
  }

  /** identificativo di questo dispositivo: lo si crea alla prima richiesta e non cambia piu' */
  public get DeviceId(): string {
    try {
      let id = localStorage.getItem(OfflineStoreService.DeviceKey);
      if (!id || id.length < 16) {
        id = (crypto?.randomUUID ? crypto.randomUUID() : Date.now().toString(16) + Math.random().toString(16).slice(2) + '0000000000000000').replace(/[^A-Za-z0-9-]/g, '').slice(0, 64);
        localStorage.setItem(OfflineStoreService.DeviceKey, id);
      }
      return id;
    } catch {
      // senza storage il dispositivo non si puo' riconoscere: nessuna credenziale utile (RegisterAfterLogin lo gestisce)
      return '';
    }
  }

  public get Identity$(): Observable<OfflineIdentity | null> {
    return this.identitySubject.asObservable();
  }

  /** identita' offline valida (esiste e non e' scaduta); null = non si puo' lavorare senza rete */
  public get Identity(): OfflineIdentity | null {
    const identity = this.identitySubject.getValue();
    return identity && new Date(identity.expiresAt).getTime() > Date.now() ? identity : null;
  }

  public get HasValidIdentity(): boolean {
    return this.Identity != null;
  }

  public Save(identity: OfflineIdentity): void {
    try { localStorage.setItem(OfflineStoreService.IdentityKey, JSON.stringify(identity)); } catch { /* storage non disponibile */ }
    this.identitySubject.next(identity);
  }

  /** entra un utente diverso da quello dell'identita' salvata (anche scaduta): l'identita' precedente si toglie subito */
  public ClearIfOtherUser(userId: string): void {
    const identity = this.identitySubject.getValue();
    if (identity && identity.userId !== userId)
      this.Clear();
  }

  /** toglie l'identita' dal dispositivo (logout, credenziale revocata o scaduta); l'identificativo del dispositivo resta */
  public Clear(): void {
    try { localStorage.removeItem(OfflineStoreService.IdentityKey); } catch { /* storage non disponibile */ }
    this.identitySubject.next(null);
  }

  /** il server ha rifiutato questa credenziale: se e' quella salvata, non serve piu' */
  public Invalidate(credential: string): void {
    if (this.identitySubject.getValue()?.credential === credential)
      this.Clear();
  }

  private read(): OfflineIdentity | null {
    try {
      const text = localStorage.getItem(OfflineStoreService.IdentityKey);
      if (!text)
        return null;
      const identity = JSON.parse(text) as OfflineIdentity;
      return identity?.credential && identity.userId && identity.expiresAt ? identity : null;
    } catch {
      return null;
    }
  }
}
