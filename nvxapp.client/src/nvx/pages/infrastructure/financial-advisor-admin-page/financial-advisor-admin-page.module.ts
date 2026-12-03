import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { IonCard, IonCardContent, IonContent, IonItem, IonLabel } from '@ionic/angular';
import { RouterModule } from '@angular/router';
import { FinancialAdvisorAdminPageComponent } from './financial-advisor-admin-page.component';
import { WidgetConfigComponent } from '../../../shared/components/infrastructure/widgets/widget-config/widget-config.component';
import { SharedComponentInfrastructureModule } from '../../../shared/shared-component-infrastructure.module';


@NgModule({
  imports: [
    CommonModule,
    FormsModule,
    IonCard, IonCardContent, IonContent, IonItem, IonLabel,
    RouterModule.forChild([
      {
        path: '',
        component: FinancialAdvisorAdminPageComponent
      }
    ]),
    SharedComponentInfrastructureModule,
    WidgetConfigComponent
  ],
  declarations: [FinancialAdvisorAdminPageComponent]
})
export class FinancialAdvisorAdminPageModule { }


