import { Component, ChangeDetectionStrategy } from '@angular/core';
import { formatDate } from '@angular/common';
import { TranslocoService } from '@jsverse/transloco';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { OfflineDeviceListInModel, OfflineDeviceModel, OfflineDeviceRevokeInModel } from '../../../ClientServer-Service/Infrastructure/Offline/Models/offline-access-model';
import { OfflineAccessService } from '../../../ClientServer-Service/Infrastructure/Offline/offline-access.service';
import { CollectionDialogService } from '../../../shared/components/infrastructure/generic-dialog/collection-dialog.service';
import { NvxListAction, NvxListColumn } from '../../../shared/components/infrastructure/nvx-list/nvx-list.component';
import { LanguageService } from '../../../Utility/infrastructure/language.service';
import { OfflinePinService } from '../../../Utility/infrastructure/offline-pin.service';
import { OfflineStoreService } from '../../../Utility/infrastructure/offline-store.service';
import { ButtonItem, UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';

/** filtro della lista: solo le credenziali attive o anche quelle revocate e scadute */
type OfflineDeviceFilter = 'active' | 'all';

/*
 "I miei dispositivi" (ANALISI_INFRASTRUCTURE_OFFLINE.md, sezione 3.5): i dispositivi su cui l'utente puo' lavorare senza rete.
   - ogni riga e' la credenziale offline di un dispositivo, rilasciata dopo un login (30 giorni, rinnovati a ogni login)
   - "Revoca" la spegne subito e non si puo' annullare; il dispositivo potra' di nuovo lavorare senza rete dopo il prossimo login
   - il dispositivo in uso e' segnalato
 - se l'azienda ha attivato il PIN locale, qui si cambia il PIN di questo dispositivo (resta solo sul dispositivo)
 La pagina non conosce nessun modulo.
*/
@Component({
  selector: 'app-offline-device-list-page',
  templateUrl: './offline-device-list-page.component.html',
  styleUrls: ['./offline-device-list-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class OfflineDeviceListPageComponent {

  public title: string;
  public searchText!: string;
  public deviceList: OfflineDeviceModel[] | null = null;
  public filtro: OfflineDeviceFilter = 'active';
  public readonly filtri: OfflineDeviceFilter[] = ['active', 'all'];

  public buttonbar: ButtonItem[] = [];
  public readonly columns: NvxListColumn<OfflineDeviceModel>[];
  public readonly actions: NvxListAction<OfflineDeviceModel>[];
  public readonly highlight = (item: OfflineDeviceModel) => item.state === 'active';
  public readonly iconOf = (item: OfflineDeviceModel) => item.state === 'active' ? 'phone-portrait-outline' : 'close-circle-outline';
  public readonly sortByCreazione = (a: OfflineDeviceModel, b: OfflineDeviceModel) => (b.createdAt ?? '').localeCompare(a.createdAt ?? '');

  constructor(private userInterfaceService: UserInterfaceService,
              private offlineAccessService: OfflineAccessService,
              private offlineStore: OfflineStoreService,
              private offlinePin: OfflinePinService,
              private collectionDialogService: CollectionDialogService,
              private languageService: LanguageService,
              private transloco: TranslocoService) {

    this.title = this.transloco.translate('pages.offlineDeviceList.title');

    this.columns = [
      { key: 'name', title: this.transloco.translate('pages.offlineDeviceList.columnName'), mobile: 'title',
        value: d => this.nome(d) },
      { key: 'lastUsedAt', title: this.transloco.translate('pages.offlineDeviceList.columnLastUsed'), width: '150px', mobile: 'note',
        value: d => d.lastUsedAt ? this.formatData(d.lastUsedAt, 'short') : this.transloco.translate('pages.offlineDeviceList.never'),
        sortValue: d => d.lastUsedAt ? new Date(d.lastUsedAt) : null },
      { key: 'createdAt', title: this.transloco.translate('pages.offlineDeviceList.columnCreated'), width: '120px', mobile: 'hidden',
        value: d => this.formatData(d.createdAt, 'shortDate'),
        sortValue: d => d.createdAt ? new Date(d.createdAt) : null },
      { key: 'expiresAt', title: this.transloco.translate('pages.offlineDeviceList.columnExpires'), width: '120px',
        value: d => this.formatData(d.expiresAt, 'shortDate'),
        sortValue: d => d.expiresAt ? new Date(d.expiresAt) : null },
      { key: 'state', title: this.transloco.translate('pages.offlineDeviceList.columnState'), width: '110px',
        value: d => this.transloco.translate('pages.offlineDeviceList.state.' + (d.state || 'active')) },
    ];

    const btnRevoca = userInterfaceService.Btn_Revoca;
    btnRevoca.event = (item: OfflineDeviceModel) => this.revoca(item);
    this.actions = [
      // desktop: solo icona, il testo compare nel popup al passaggio del mouse
      { button: btnRevoca, visible: d => d.state === 'active', iconOnly: true },
    ];
  }

  ionViewWillEnter() {
    this.aggiornaBottoni();
    this.load();
  }

  // PIN locale: se questo dispositivo ne ha uno, qui si cambia (si e' collegati, quindi non serve il vecchio)
  private aggiornaBottoni() {
    const btnPin = new ButtonItem(this.transloco.translate('pages.offlineDeviceList.changePin'), 'keypad-outline', 'medium', false, () => { void this.cambiaPin(); });
    btnPin.fill = 'outline';
    this.buttonbar = this.offlinePin.HasPin ? [btnPin] : [];
  }

  private async cambiaPin() {
    const identity = this.offlineStore.Identity;
    if (!identity)
      return;
    if (await this.offlinePin.ChooseAndSave(identity.userId))
      await this.offlinePin.Info(this.transloco.translate('pages.offlinePin.changedTitle'), this.transloco.translate('pages.offlinePin.changedMessage'));
  }

  load() {
    const request = new GenericRequest<OfflineDeviceListInModel>(OfflineDeviceListInModel);
    request.data.showAll = this.filtro === 'all';
    this.offlineAccessService.OfflineDeviceList(request).subscribe(res => {
      this.deviceList = res.success && res.data ? res.data.offlineDevice : [];
    });
  }

  filtroChanged(value: any) {
    this.filtro = (value ?? 'active') as OfflineDeviceFilter;
    this.deviceList = null;
    this.load();
  }

  private async revoca(item: OfflineDeviceModel) {
    if (!await this.collectionDialogService.ConfirmCancelDialog(this.transloco.translate('pages.offlineDeviceList.confirmRevoke', { name: item.name })))
      return;
    const request = new GenericRequest<OfflineDeviceRevokeInModel>(OfflineDeviceRevokeInModel);
    request.data.id = item.id;
    this.offlineAccessService.OfflineDeviceRevoke(request).subscribe(res => {
      if (res.success) {
        // e' il dispositivo in uso: la credenziale salvata non serve piu'
        if (item.deviceId && item.deviceId === this.offlineStore.DeviceId)
          this.offlineStore.Clear();
        this.load();
      }
    });
  }

  // il dispositivo in uso e' segnalato nel nome
  private nome(d: OfflineDeviceModel): string {
    return d.deviceId && d.deviceId === this.offlineStore.DeviceId
      ? `${d.name} · ${this.transloco.translate('pages.offlineDeviceList.thisDevice')}`
      : d.name;
  }

  private formatData(value: string | null, format: string): string {
    return value ? formatDate(value, format, this.languageService.locale) : '';
  }

  Filter(CurrFilter: any) {
    this.searchText = CurrFilter;
  }
}
