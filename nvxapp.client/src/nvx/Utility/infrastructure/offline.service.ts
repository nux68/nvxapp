import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable, firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { GenericRequest } from '../../ClientServer-Service/ModelsBase/generic-request';
import { OfflineDeviceRegisterInModel, OfflineDeviceRevokeInModel } from '../../ClientServer-Service/Infrastructure/Offline/Models/offline-access-model';
import { OfflineAccessService } from '../../ClientServer-Service/Infrastructure/Offline/offline-access.service';
import { UserDataModel } from '../../ClientServer-Service/Infrastructure/Account/Models/user-load-model';
import { OfflineSendResult } from './offline-ui.model';
import { OfflineHttpService } from './offline-http.service';
import { OfflinePinService } from './offline-pin.service';
import { TranslocoService } from '@jsverse/transloco';
import { OfflineStoreService } from './offline-store.service';
import { OfflineUiService } from './offline-ui.service';

/*
 Lavoro senza rete (ANALISI_INFRASTRUCTURE_OFFLINE.md): coordina rete, credenziale del dispositivo e code dei moduli.
   - IsOnline / Online$: la rete c'e' (navigator.onLine e gli eventi del browser; IsServerReachable la verifica davvero)
   - RegisterAfterLogin: dopo un login riuscito chiede la credenziale al server (se l'azienda ha la funzione attiva) e la salva
   - RevokeOnLogout: al logout esplicito la credenziale si revoca sul server e si toglie dal dispositivo
   - SendAll: al ritorno della rete chiama gli inviatori dei moduli (OfflineUiService.Senders) con la credenziale
 Decisione sul logout: SOLO il logout esplicito (pagina /logout) revoca la credenziale. Una sessione scaduta (401) non la tocca,
 altrimenti chi resta senza rete dopo la scadenza del login non potrebbe piu' lavorare. Al cambio utente la credenziale
 del precedente e' sostituita dalla nuova registrazione (stesso dispositivo = una sola credenziale, anche sul server).
*/
@Injectable({
  providedIn: 'root'
})
export class OfflineService {

  private online$ = new BehaviorSubject<boolean>(typeof navigator === 'undefined' ? true : navigator.onLine);
  private sending = false;

  constructor(private store: OfflineStoreService,
              private offlineAccess: OfflineAccessService,
              private offlineHttp: OfflineHttpService,
              private offlineUi: OfflineUiService,
              private pin: OfflinePinService,
              private transloco: TranslocoService) {
    if (typeof window !== 'undefined') {
      window.addEventListener('online', () => this.setOnline(true));
      window.addEventListener('offline', () => this.setOnline(false));
    }
    // la rete torna: si inviano le code dei moduli (se c'e' una credenziale valida)
    this.online$.subscribe(online => {
      if (online)
        void this.SendAll();
    });
    // nuovo tentativo periodico: l'evento "online" arriva una volta sola, ma il server puo' non essere ancora raggiungibile
    // (rete senza internet, server giu'): finche' c'e' qualcosa in coda si riprova ogni minuto (SendAll esce subito se non c'e' nulla)
    if (typeof window !== 'undefined')
      window.setInterval(() => {
        if (this.IsOnline && this.store.Identity)
          void this.SendAll();
      }, OfflineService.RiprovaOgniMs);
  }

  private static readonly RiprovaOgniMs = 60000;

  private setOnline(value: boolean): void {
    if (this.online$.getValue() !== value)
      this.online$.next(value);
  }

  public get Online$(): Observable<boolean> {
    return this.online$.asObservable();
  }

  /** il browser dice che c'e' la rete (puo' essere una rete senza internet: per esserne certi IsServerReachable) */
  public get IsOnline(): boolean {
    return this.online$.getValue();
  }

  /** il server risponde davvero: ogni risposta HTTP (anche 401) vale, solo un errore di rete o il tempo scaduto no */
  public async IsServerReachable(timeoutMs = 4000): Promise<boolean> {
    if (!this.IsOnline)
      return false;
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), timeoutMs);
    try {
      await fetch(environment.remoteData.apiUri + 'OfflineAccess/OfflineDevicePing', {
        method: 'POST', headers: { 'Content-Type': 'application/json' }, body: '{"data":{}}', signal: controller.signal, cache: 'no-store'
      });
      return true;
    } catch {
      return false;
    } finally {
      clearTimeout(timer);
    }
  }

  /**
   * Dopo un login riuscito: chiede la credenziale offline e salva l'identita' sul dispositivo.
   * Non lancia mai e non disturba l'utente: se il server non la rilascia (funzione spenta per l'azienda, utente che
   * impersona, errore) l'identita' eventualmente presente di questo dispositivo si toglie.
   */
  public async RegisterAfterLogin(userData: UserDataModel): Promise<void> {
    try {
      // utente diverso da quello salvato: l'identita' precedente va via SUBITO, prima della chiamata al server (che puo' fallire o essere lenta)
      if (userData?.id) {
        this.store.ClearIfOtherUser(userData.id);
        this.pin.RemoveIfOtherUser(userData.id);
      }

      const deviceId = this.store.DeviceId;
      if (!deviceId || !userData?.id)
        return;

      const displayName = [userData.cognome, userData.nome].filter(x => !!x).join(' ') || userData.userName || '';
      const request = new GenericRequest<OfflineDeviceRegisterInModel>(OfflineDeviceRegisterInModel);
      request.data.deviceId = deviceId;
      request.data.name = this.deviceName(displayName);

      const res = await firstValueFrom(this.offlineAccess.OfflineDeviceRegister(request));
      if (!res.success || !res.data?.enabled || !res.data.token || !res.data.offlineDevice) {
        this.store.Clear();
        return;
      }

      // PIN locale (se l'azienda lo chiede): si sceglie ora, una volta; senza PIN il lavoro senza rete non si attiva su questo dispositivo.
      // Se l'azienda non lo chiede (piu') quello salvato si toglie. Il login con la rete vale come sblocco.
      if (res.data.pinRequired) {
        if (this.pin.HasPinOf(userData.id))
          this.pin.MarkUnlocked();
        else if (!await this.pin.ChooseAndSave(userData.id)) {
          this.store.Clear();
          await this.revokeDevice(deviceId);
          await this.pin.Info(this.transloco.translate('pages.offlinePin.notActiveTitle'),
            this.transloco.translate(this.pin.Available ? 'pages.offlinePin.notActiveMessage' : 'pages.offlinePin.notAvailableMessage'));
          return;
        }
      } else {
        this.pin.Remove();
        this.pin.MarkUnlocked();
      }

      this.store.Save({
        deviceId,
        credential: res.data.token,
        expiresAt: res.data.offlineDevice.expiresAt ?? new Date(Date.now() + 30 * 86400000).toISOString(),
        userId: userData.id,
        displayName,
        userName: userData.userName ?? '',
        idCompany: res.data.offlineDevice.idCompany,
        savedAt: new Date().toISOString()
      });

      // eventuale coda rimasta da una sessione senza rete
      void this.SendAll();
    } catch (error) {
      console.warn('Registrazione del dispositivo per il lavoro senza rete non riuscita', error);
    }
  }

  /**
   * Logout esplicito: revoca la credenziale di questo dispositivo sul server (con il login ancora valido) e toglie
   * l'identita' dal dispositivo. Va chiamato PRIMA di UserNavigationService.LogOut(). Non lancia mai: se la revoca
   * sul server non riesce (rete assente) l'identita' si toglie comunque dal dispositivo e la credenziale scade da sola.
   * I dati in coda dei moduli non si toccano.
   */
  public async RevokeOnLogout(): Promise<void> {
    try {
      if (this.store.Identity || this.store.DeviceId)
        await this.revokeDevice(this.store.DeviceId);
    } finally {
      this.store.Clear();
    }
  }

  // revoca sul server la credenziale di un dispositivo (login ancora valido); non lancia mai
  private async revokeDevice(deviceId: string): Promise<void> {
    try {
      if (!deviceId)
        return;
      const request = new GenericRequest<OfflineDeviceRevokeInModel>(OfflineDeviceRevokeInModel);
      request.data.deviceId = deviceId;
      await firstValueFrom(this.offlineAccess.OfflineDeviceRevoke(request, true));
    } catch (error) {
      console.warn('Revoca della credenziale offline non riuscita', error);
    }
  }

  /**
   * Chiama gli inviatori dei moduli, uno dopo l'altro, con la credenziale del dispositivo. Parte da sola quando la rete
   * torna e dopo il login; la pagina "Lavoro senza rete" lo offre anche a mano. Verifica prima la credenziale: se il
   * server la rifiuta, l'identita' viene tolta e non si invia nulla.
   */
  public async SendAll(): Promise<OfflineSendResult | null> {
    const identity = this.store.Identity;
    const senders = this.offlineUi.Senders;
    if (this.sending || !identity || senders.length === 0 || !this.IsOnline)
      return null;

    this.sending = true;
    try {
      let totale = 0;
      for (const sender of senders)
        totale += Math.max(0, await sender.pending());
      if (totale === 0)
        return { sent: 0, failed: 0 };

      const ping = await firstValueFrom(this.offlineAccess.OfflineDevicePing(identity.credential));
      if (!ping.success)
        return null;

      const summary: OfflineSendResult = { sent: 0, failed: 0 };
      for (const sender of senders) {
        if (Math.max(0, await sender.pending()) === 0)
          continue;
        try {
          const result = await sender.send({ identity, http: this.offlineHttp });
          summary.sent += result.sent;
          summary.failed += result.failed;
        } catch (error) {
          console.warn('Invio della coda non riuscito: ' + sender.key, error);
          summary.failed++;
        }
      }
      return summary;
    } catch (error) {
      // rete caduta o credenziale rifiutata (401: l'identita' e' gia' stata tolta dall'interceptor)
      console.warn('Invio delle code offline interrotto', error);
      return null;
    } finally {
      this.sending = false;
    }
  }

  // nome leggibile del dispositivo: "Mario Rossi (Chrome, Windows)"
  private deviceName(displayName: string): string {
    const ua = typeof navigator === 'undefined' ? '' : navigator.userAgent;
    const browser = /Edg\//.test(ua) ? 'Edge' : /OPR\//.test(ua) ? 'Opera' : /Firefox\//.test(ua) ? 'Firefox'
      : /Chrome\//.test(ua) ? 'Chrome' : /Safari\//.test(ua) ? 'Safari' : '';
    const os = /Android/.test(ua) ? 'Android' : /iPhone|iPad|iPod/.test(ua) ? 'iOS' : /Windows/.test(ua) ? 'Windows'
      : /Mac OS X/.test(ua) ? 'macOS' : /Linux/.test(ua) ? 'Linux' : '';
    const dettaglio = [browser, os].filter(x => !!x).join(', ');
    return (displayName ? displayName + (dettaglio ? ` (${dettaglio})` : '') : dettaglio).slice(0, 100);
  }
}
