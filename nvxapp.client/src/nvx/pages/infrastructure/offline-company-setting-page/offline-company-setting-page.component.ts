import { Component, ChangeDetectionStrategy } from '@angular/core';
import { FormBuilder, FormGroup } from '@angular/forms';
import { NavController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { Observable, catchError, map, of } from 'rxjs';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { OfflineCompanySettingGetInModel, OfflineCompanySettingModel, OfflineCompanySettingPutInModel } from '../../../ClientServer-Service/Infrastructure/Offline/Models/offline-access-model';
import { OfflineAccessService } from '../../../ClientServer-Service/Infrastructure/Offline/offline-access.service';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';

/*
 Lavoro senza rete dell'azienda (ANALISI_INFRASTRUCTURE_OFFLINE.md, sezione 3.6), solo CompanyPowerAdmin.
   - attivo di default (siamo in beta): con la funzione attiva i dispositivi degli utenti ricevono, dopo il login, una
     credenziale per lavorare senza rete con le funzioni dei moduli
   - spegnendola, le credenziali gia' rilasciate nell'azienda non valgono piu' subito
   - PIN locale (spento di default): se attivo, al prossimo login ogni utente sceglie sul dispositivo un PIN di 4-6 cifre
     (il server non lo conosce) che serve per aprire le pagine del lavoro senza rete
*/
@Component({
  selector: 'app-offline-company-setting-page',
  templateUrl: './offline-company-setting-page.component.html',
  styleUrls: ['./offline-company-setting-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class OfflineCompanySettingPageComponent extends BasePageConfirmCancelComponent<OfflineCompanySettingModel> {

  constructor(protected override navCtrl: NavController,
              protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              private offlineAccessService: OfflineAccessService,
              private transloco: TranslocoService) {
    super(navCtrl, userInterfaceService, fb);
  }

  get Title(): string { return this.transloco.translate('pages.offlineCompanySetting.title'); }

  get EditForm(): FormGroup {
    return this.fb.group({
      enabled: [true],
      pinRequired: [false],
    });
  }

  LoadData = (): Observable<OfflineCompanySettingModel | null> =>
    this.offlineAccessService.OfflineCompanySettingGet(new GenericRequest<OfflineCompanySettingGetInModel>(OfflineCompanySettingGetInModel)).pipe(
      map(res => res.success && res.data ? (res.data.offlineCompanySetting ?? new OfflineCompanySettingModel()) : null),
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return of(null);
      })
    );

  SaveData = (editModel: OfflineCompanySettingModel): Observable<boolean> => {
    const request = new GenericRequest<OfflineCompanySettingPutInModel>(OfflineCompanySettingPutInModel);
    request.data.offlineCompanySetting = { enabled: !!editModel.enabled, pinRequired: !!editModel.pinRequired };
    return this.offlineAccessService.OfflineCompanySettingPut(request).pipe(
      map(res => res.success),
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return of(false);
      })
    );
  };

  override AfterSave(saved: boolean): void {
    if (saved)
      this.navCtrl.back();
  }
}
