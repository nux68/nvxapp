import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { IonCard, IonCardContent, IonContent, IonItem, IonLabel } from '@ionic/angular';
import { RouterModule } from '@angular/router';
import { DashboardConfigPageComponent } from './dashboard-config-page.component';
import { SharedComponentInfrastructureModule } from '../../../shared/shared-component-infrastructure.module';
import { WidgetConfigComponent } from '../../../shared/components/infrastructure/widgets/widget-config/widget-config.component';

// personalizzazione della dashboard dei ruoli senza azienda (rotta dashboardconfig)
@NgModule({
  imports: [
    CommonModule,
    IonCard, IonCardContent, IonContent, IonItem, IonLabel,
    RouterModule.forChild([
      {
        path: '',
        component: DashboardConfigPageComponent
      }
    ]),
    SharedComponentInfrastructureModule,
    WidgetConfigComponent
  ],
  declarations: [DashboardConfigPageComponent]
})
export class DashboardConfigPageModule { }
