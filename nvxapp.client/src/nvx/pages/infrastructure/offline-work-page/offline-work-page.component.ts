import { ChangeDetectionStrategy, ChangeDetectorRef, Component, OnDestroy } from '@angular/core';
import { NavController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { Subscription } from 'rxjs';
import { OfflineIdentity, OfflineStoreService } from '../../../Utility/infrastructure/offline-store.service';
import { OfflineService } from '../../../Utility/infrastructure/offline.service';
import { OfflineUiService } from '../../../Utility/infrastructure/offline-ui.service';
import { OfflineUiAction } from '../../../Utility/infrastructure/offline-ui.model';

/*
 "Lavoro senza rete" (ANALISI_INFRASTRUCTURE_OFFLINE.md, sezione 3.4): pagina che si apre al posto del login quando
 manca la rete e sul dispositivo c'e' un'identita' offline valida.
   - mostra il nome dell'utente e le azioni che i moduli hanno registrato (OfflineUiService.Actions)
   - mostra le code dei moduli (OfflineUiService.Senders) con quanto c'e' da inviare e, a rete tornata, "Invia ora"
   - a rete tornata avvisa e offre il login normale
 Non conosce nessun modulo: azioni e code arrivano dal registro.
*/
@Component({
  selector: 'app-offline-work-page',
  templateUrl: './offline-work-page.component.html',
  styleUrls: ['./offline-work-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class OfflineWorkPageComponent implements OnDestroy {

  public title: string;
  public identity: OfflineIdentity | null = null;
  public online = false;
  public actions: OfflineUiAction[] = [];
  public code: { title: string; pending: number }[] = [];
  public sending = false;
  public sendMessage = '';

  private subs: Subscription[] = [];

  constructor(private navCtrl: NavController,
              private store: OfflineStoreService,
              private offlineService: OfflineService,
              private offlineUi: OfflineUiService,
              private transloco: TranslocoService,
              private cdr: ChangeDetectorRef) {
    this.title = this.transloco.translate('pages.offlineWork.title');
  }

  ionViewWillEnter() {
    this.subs.forEach(s => s.unsubscribe());
    this.subs = [
      this.store.Identity$.subscribe(() => { this.identity = this.store.Identity; void this.aggiorna(); }),
      this.offlineService.Online$.subscribe(online => { this.online = online; void this.aggiorna(); }),
    ];
  }

  ionViewWillLeave() {
    this.subs.forEach(s => s.unsubscribe());
    this.subs = [];
  }

  ngOnDestroy() {
    this.subs.forEach(s => s.unsubscribe());
  }

  // azioni dei moduli e quante cose ci sono in coda
  private async aggiorna(): Promise<void> {
    this.actions = this.offlineUi.Actions;
    const code: { title: string; pending: number }[] = [];
    for (const sender of this.offlineUi.Senders)
      code.push({ title: sender.title, pending: Math.max(0, await sender.pending()) });
    this.code = code;
    this.cdr.detectChanges();
  }

  public get totaleInCoda(): number {
    return this.code.reduce((n, c) => n + c.pending, 0);
  }

  public iconOf(action: OfflineUiAction): string {
    return action.icon || 'create-outline';
  }

  public apri(action: OfflineUiAction): void {
    this.navCtrl.navigateForward(action.url);
  }

  /** rete tornata: login normale (l'invio delle code parte comunque da solo, con la credenziale) */
  public accedi(): void {
    this.navCtrl.navigateRoot('/login');
  }

  public async inviaOra(): Promise<void> {
    this.sending = true;
    this.sendMessage = '';
    try {
      const result = await this.offlineService.SendAll();
      this.sendMessage = result == null
        ? this.transloco.translate('pages.offlineWork.sendNotPossible')
        : this.transloco.translate('pages.offlineWork.sendResult', { sent: result.sent, failed: result.failed });
    } finally {
      this.sending = false;
      await this.aggiorna();
    }
  }
}
