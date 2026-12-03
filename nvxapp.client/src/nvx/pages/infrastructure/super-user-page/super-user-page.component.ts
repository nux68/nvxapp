import { Component, ChangeDetectionStrategy, ViewChild } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { NavController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { Observable, catchError, map, of, switchMap } from 'rxjs';
import { WidgetConfigComponent } from '../../../shared/components/infrastructure/widgets/widget-config/widget-config.component';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { BaseConfigurationService } from '../../../ClientServer-Service/Infrastructure/BaseConfiguration/base-configuration.service';
import {
  BaseConfigurationGetInModel, BaseConfigurationModel, BaseConfigurationPutInModel, PlansMode
} from '../../../ClientServer-Service/Infrastructure/BaseConfiguration/Models/base-configuration-model';

/*
 Configurazione di base dell'installazione (solo SuperUser): una sola riga sul server, un solo Conferma e un solo Annulla
 (BasePageConfirmCancelComponent) per tutta la configurazione. Oggi contiene la modalita' piani ("Tutti i piani" / "Solo Free")
 e i dati del promotore delle pagine legali pubbliche (nome, email, PEC, indirizzo, data di inizio, nome del servizio; vuoti = "in corso di definizione");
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
  // personalizzazione della dashboard del SuperUser: si salva con lo stesso Conferma
  @ViewChild(WidgetConfigComponent) widgetConfig?: WidgetConfigComponent;
  // misurati dal server (sola lettura)
  public diskUsedPercent: number | null = null;
  public diskAlertActive = false;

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
      // dati del promotore (pagine legali pubbliche): tutti facoltativi
      promoterName: ['', [Validators.maxLength(200)]],
      contactEmail: ['', [Validators.email, Validators.maxLength(200)]],
      pecEmail: ['', [Validators.email, Validators.maxLength(200)]],
      promoterAddress: ['', [Validators.maxLength(300)]],
      projectStartDate: [''],
      serviceName: ['', [Validators.maxLength(100)]],
      // protezioni del gestore (BETA53): iscrizioni chiuse e soglia di avviso del disco (%)
      freeSignupsClosed: [false],
      diskAlertThresholdPercent: [80, [Validators.required, Validators.min(1), Validators.max(99)]],
    });
  }

  LoadData = (): Observable<BaseConfigurationModel | null> =>
    this.baseConfigurationService.BaseConfigurationGet(new GenericRequest<BaseConfigurationGetInModel>(BaseConfigurationGetInModel)).pipe(
      map(res => {
        if (!res.data?.configuration)
          return null;
        this.diskUsedPercent = res.data.configuration.diskUsedPercent;
        this.diskAlertActive = res.data.configuration.diskAlertActive;
        return this.perForm(res.data.configuration);
      }),
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return of(null);
      })
    );

  SaveData = (editModel: BaseConfigurationModel): Observable<boolean> => {
    const request = new GenericRequest<BaseConfigurationPutInModel>(BaseConfigurationPutInModel);
    request.data.configuration = {
      plansMode: Number(editModel.plansMode),
      promoterName: this.testo(editModel.promoterName),
      contactEmail: this.testo(editModel.contactEmail),
      pecEmail: this.testo(editModel.pecEmail),
      promoterAddress: this.testo(editModel.promoterAddress),
      projectStartDate: this.testo(editModel.projectStartDate),
      serviceName: this.testo(editModel.serviceName),
      freeSignupsClosed: !!editModel.freeSignupsClosed,
      diskAlertThresholdPercent: Number(editModel.diskAlertThresholdPercent),
      diskUsedPercent: null,
      diskAlertActive: false
    };
    return this.baseConfigurationService.BaseConfigurationPut(request).pipe(
      map(res => {
        // la modalita' vale subito anche sulle altre pagine, senza ricaricare l'app
        if (res.success && res.data) {
          this.baseConfigurationService.apply(res.data.configuration.plansMode);
          this.baseConfigurationService.applySignupsClosed(res.data.configuration.freeSignupsClosed);
        }
        return res.success;
      }),
      // poi la dashboard personale (widget e voci di menu)
      switchMap(ok => ok && this.widgetConfig ? this.widgetConfig.salva() : of(ok)),
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return of(false);
      })
    );
  };

  public get diskText(): string {
    return this.diskUsedPercent == null ? this.transloco.translate('pages.superUser.diskUnknown')
                                        : this.transloco.translate('pages.superUser.diskUsed', { percent: this.diskUsedPercent });
  }

  // i campi vuoti del form viaggiano come null; la data come "aaaa-mm-gg"
  private testo(valore: string | null | undefined): string | null {
    const t = (valore ?? '').trim();
    return t === '' ? null : t;
  }

  // il server restituisce la data con l'ora: l'input date vuole solo "aaaa-mm-gg"
  private perForm(c: BaseConfigurationModel): BaseConfigurationModel {
    return { ...c, projectStartDate: c.projectStartDate ? c.projectStartDate.substring(0, 10) : null };
  }

  override AfterSave(saved: boolean): void {
    if (saved)
      this.navCtrl.back();
  }
}
