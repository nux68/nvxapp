import { Injectable } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { NVX_OFFLINE_CREDENTIAL, NVX_SENZA_DIALOG_ERRORI, OFFLINE_CREDENTIAL_HEADER } from '../../http/http-interceptor';
import { OfflineStoreService } from './offline-store.service';

/*
 Chiamate al server con la credenziale offline del dispositivo (ANALISI_INFRASTRUCTURE_OFFLINE.md, sezione 5).
 Servono ai moduli per inviare i dati raccolti senza rete, quando la rete e' tornata e non c'e' un login.
   - la credenziale va nell'intestazione "X-Offline-Credential" (OFFLINE_CREDENTIAL_HEADER); l'intestazione Authorization non si manda
   - il server la accetta SOLO su endpoint marcati [OfflineDeviceOnly]; ogni altra API risponde 401
   - un 401 toglie l'identita' dal dispositivo (credenziale revocata o scaduta); la sessione di login non si tocca
   - nessun dialog degli errori: l'esito (success=false, messages) lo gestisce chi chiama
 Il path e' relativo all'indirizzo delle API (es. 'Modulo/Invia').
*/
@Injectable({
  providedIn: 'root'
})
export class OfflineHttpService {

  constructor(private http: HttpClient, private store: OfflineStoreService) { }

  /** intestazioni da usare se il modulo preferisce fare la chiamata da solo (es. fetch / sendBeacon); null = nessuna identita' valida */
  public Headers(): Record<string, string> | null {
    const identity = this.store.Identity;
    return identity ? { [OFFLINE_CREDENTIAL_HEADER]: identity.credential } : null;
  }

  /** POST con la credenziale; lancia se non c'e' un'identita' valida o se la chiamata fallisce (rete, 401, 429...) */
  public async post<T>(path: string, body: unknown): Promise<T> {
    const identity = this.store.Identity;
    if (!identity)
      throw new Error('Nessuna credenziale offline valida su questo dispositivo');
    return firstValueFrom(this.http.post<T>(environment.remoteData.apiUri + path, body, {
      context: new HttpContext().set(NVX_OFFLINE_CREDENTIAL, identity.credential).set(NVX_SENZA_DIALOG_ERRORI, true)
    }));
  }
}
