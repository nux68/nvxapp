import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { IonCard, IonCardContent, IonContent, IonItem, IonLabel } from '@ionic/angular';
import { RouterModule } from '@angular/router';
import { DealerPowerAdminPageComponent } from './dealer-power-admin-page.component';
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
        component: DealerPowerAdminPageComponent
      }
    ]),
    SharedComponentInfrastructureModule,
    WidgetConfigComponent
  ],
  declarations: [DealerPowerAdminPageComponent]
})
export class DealerPowerAdminPageModule { }



