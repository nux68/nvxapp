import { Injectable, inject } from '@angular/core';
import { SwUpdate, VersionReadyEvent } from '@angular/service-worker';
import { ToastController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { filter } from 'rxjs';

/*
 Aggiornamento dell'app con il service worker (ANALISI_INFRASTRUCTURE_OFFLINE.md, sezione 2.3): il service worker tiene in cache la
 shell, quindi una nuova versione si attiva solo al riavvio. Quando e' pronta (VERSION_READY) si avvisa l'utente con
 "Nuova versione disponibile" e un pulsante "Aggiorna" che ricarica la pagina. Attivo solo in produzione (SwUpdate.isEnabled).
*/
@Injectable({
  providedIn: 'root'
})
export class OfflineUpdateService {

  private readonly swUpdate = inject(SwUpdate, { optional: true });

  constructor(private toastController: ToastController, private transloco: TranslocoService) {
    if (!this.swUpdate?.isEnabled)
      return;

    this.swUpdate.versionUpdates
      .pipe(filter((e): e is VersionReadyEvent => e.type === 'VERSION_READY'))
      .subscribe(() => void this.avvisa());

    // controllo periodico: ogni ora, e al ritorno sull'app
    setInterval(() => { this.swUpdate!.checkForUpdate().catch(() => false); }, 60 * 60 * 1000);
  }

  private async avvisa(): Promise<void> {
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
    if (role === 'update')
      document.location.reload();
  }
}
