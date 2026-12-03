import { Component, ChangeDetectionStrategy } from '@angular/core';
import { NavController } from '@ionic/angular';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { DashboardConfigPageBase } from '../../../shared/components/infrastructure/widgets/widget-config/dashboard-config-page.base';

/*
 Personalizzazione della dashboard per i ruoli senza azienda: SuperUser, PowerAdmin, Admin, centri e studi
 (ANALISI_INFRASTRUCTURE_DASHBOARD.md §6b). Pagina dedicata, separata dalle pagine di configurazione dei ruoli:
 la apre "Aggiungi…" della modalita' modifica della dashboard. Conferma salva e torna alla dashboard, Annulla torna
 alla dashboard senza salvare. I ruoli d'azienda personalizzano dalla pagina del loro ruolo (Preferenze).
*/
@Component({
  selector: 'app-dashboard-config-page',
  templateUrl: './dashboard-config-page.component.html',
  styleUrls: ['./dashboard-config-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class DashboardConfigPageComponent extends DashboardConfigPageBase {

  /** chiave di traduzione del titolo (tradotto nel template) */
  public readonly title = 'widgets.config.pageTitle';

  constructor(navCtrl: NavController,
              userInterfaceService: UserInterfaceService) {
    super(navCtrl, userInterfaceService);
  }
}
