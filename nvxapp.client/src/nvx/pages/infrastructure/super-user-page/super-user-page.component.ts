import { Component, ChangeDetectionStrategy } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { NavController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { Observable, catchError, map, of } from 'rxjs';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { BaseConfigurationService } from '../../../ClientServer-Service/Infrastructure/BaseConfiguration/base-configuration.service';
import {
  BaseConfigurationGetInModel, BaseConfigurationModel, BaseConfigurationPutInModel, PlansMode
} from '../../../ClientServer-Service/Infrastructure/BaseConfiguration/Models/base-configuration-model';

/*
 Configurazione di base dell'installazione (solo SuperUser): una sola riga sul server, un solo Conferma e un solo Annulla
 (BasePageConfirmCancelComponent) per tutta la configurazione. Oggi contiene la modalita' piani ("Tutti i piani" / "Solo Free");
 le prossime configurazioni si aggiungono come nuovi campi del form e del modello (ANALISI_INFRASTRUCTURE_LICENZE.md).
*/
@Component({
  selector: 'app-super-user-page',
  templateUrl: './super-user-page.component.html',
  styleUrls: ['./super-user-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class SuperUserPageComponent extends BasePageConfirmCancelComponent<BaseConfigurationModel> {

  public readonly PlansMode = PlansMode;

  constructor(protected override navCtrl: NavController,
              protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              private baseConfigurationService: BaseConfigurationService,
              private transloco: TranslocoService) {
    super(navCtrl, userInterfaceService, fb);
  }

  get Title(): string { return this.transloco.translate('pages.superUser.title'); }

  get EditForm(): FormGroup {
    return this.fb.group({
      plansMode: [PlansMode.AllPlans, [Validators.required]],
    });
  }

  LoadData = (): Observable<BaseConfigurationModel | null> =>
    this.baseConfigurationService.BaseConfigurationGet(new GenericRequest<BaseConfigurationGetInModel>(BaseConfigurationGetInModel)).pipe(
      map(res => res.data?.configuration ?? null),
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return of(null);
      })
    );

  SaveData = (editModel: BaseConfigurationModel): Observable<boolean> => {
    const request = new GenericRequest<BaseConfigurationPutInModel>(BaseConfigurationPutInModel);
    request.data.configuration = { plansMode: Number(editModel.plansMode) };
    return this.baseConfigurationService.BaseConfigurationPut(request).pipe(
      map(res => {
        // la modalita' vale subito anche sulle altre pagine, senza ricaricare l'app
        if (res.success && res.data)
          this.baseConfigurationService.apply(res.data.configuration.plansMode);
        return res.success;
      }),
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
