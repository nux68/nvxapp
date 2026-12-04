import { Injectable, inject } from '@angular/core';
import { IS_BROWSER } from './platform';
import { SwUpdate, VersionReadyEvent } from '@angular/service-worker';
import { ToastController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { filter } from 'rxjs';

/*
 Aggiornamento dell'app con il service worker (ANALISI_INFRASTRUCTURE_OFFLINE.md, sezione 2.3): il service worker tiene in cache la
 shell, quindi una nuova versione si attiva solo al riavvio. Si controlla all'avvio, ogni volta che si torna sull'app
 (pagina di nuovo visibile, rete tornata) e ogni ora. Quando la nuova versione e' pronta (VERSION_READY):
   - entro il primo minuto dall'apertura dell'app si ricarica da sola (non c'e' ancora lavoro in corso da perdere)
   - dopo, si avvisa con "Nuova versione disponibile" e il pulsante "Aggiorna" che ricarica la pagina
 Attivo solo in produzione (SwUpdate.isEnabled).
*/
@Injectable({
  providedIn: 'root'
})
export class OfflineUpdateService {

  private readonly swUpdate = inject(SwUpdate, { optional: true });
  /** entro questo tempo dall'apertura una nuova versione pronta si attiva da sola */
  private static readonly AggiornaSubitoEntroMs = 60000;
  private readonly apertaIl = Date.now();
  private ultimoControllo = 0;
  private avvisoAperto = false;

  constructor(private toastController: ToastController, private transloco: TranslocoService) {
    if (!IS_BROWSER || !this.swUpdate?.isEnabled) // prerender (fase F3 SEO) o service worker spento
      return;

    this.swUpdate.versionUpdates
      .pipe(filter((e): e is VersionReadyEvent => e.type === 'VERSION_READY'))
      .subscribe(() => {
        if (Date.now() - this.apertaIl < OfflineUpdateService.AggiornaSubitoEntroMs)
          document.location.reload();
        else
          void this.avvisa();
      });

    // controllo all'avvio, ogni ora e al ritorno sull'app
    this.controlla();
    setInterval(() => this.controlla(), 60 * 60 * 1000);
    document.addEventListener('visibilitychange', () => { if (document.visibilityState === 'visible') this.controlla(); });
    window.addEventListener('online', () => this.controlla());
  }

  // al massimo un controllo ogni 30 secondi (gli eventi del browser possono arrivare a raffica)
  private controlla(): void {
    if (!navigator.onLine || Date.now() - this.ultimoControllo < 30000)
      return;
    this.ultimoControllo = Date.now();
    this.swUpdate!.checkForUpdate().catch(() => false);
  }

  private async avvisa(): Promise<void> {
    if (this.avvisoAperto)
      return;
    this.avvisoAperto = true;
    const toast = await this.toastController.create({
      message: this.transloco.translate('common.updateAvailable.message'),
      position: 'bottom',
      color: 'primary',
      buttons: [
        { text: this.transloco.translate('common.updateAvailable.update'), role: 'update' },
        { text: this.transloco.translate('common.updateAvailable.later'), role: 'cancel' }
      ]
    });
    await toast.present();
    const { role } = await toast.onDidDismiss();
    this.avvisoAperto = false;
    if (role === 'update')
      document.location.reload();
  }
}
