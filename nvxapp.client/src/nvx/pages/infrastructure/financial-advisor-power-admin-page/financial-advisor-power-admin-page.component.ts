import { Component, ChangeDetectionStrategy } from '@angular/core';
import { NavController } from '@ionic/angular';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { DashboardConfigPageBase } from '../../../shared/components/infrastructure/widgets/widget-config/dashboard-config-page.base';

/*
 Pagina del ruolo: personalizzazione della propria dashboard (widget e voci di menu), come per aziende e utenti
 (ANALISI_INFRASTRUCTURE_DASHBOARD.md §6b). Conferma salva e apre la dashboard, Annulla torna alla dashboard.
*/
@Component({
  selector: 'app-financial-advisor-power-admin-page',
  templateUrl: './financial-advisor-power-admin-page.component.html',
  styleUrls: ['./financial-advisor-power-admin-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class FinancialAdvisorPowerAdminPageComponent extends DashboardConfigPageBase {

  /** chiave di traduzione del titolo (tradotto nel template) */
  public readonly title = 'menu.financialAdvisorPowerAdmin';

  constructor(navCtrl: NavController,
              userInterfaceService: UserInterfaceService) {
    super(navCtrl, userInterfaceService);
  }
}
