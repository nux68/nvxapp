import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { IonContent, IonCard, IonCardContent, IonItem, IonLabel } from '@ionic/angular';
import { RouterModule } from '@angular/router';
import { PowerAdminPageComponent } from './power-admin-page.component';
import { WidgetConfigComponent } from '../../../shared/components/infrastructure/widgets/widget-config/widget-config.component';
import { SharedComponentInfrastructureModule } from '../../../shared/shared-component-infrastructure.module';



@NgModule({
  imports: [
    CommonModule,
    FormsModule,
    IonContent, IonCard, IonCardContent, IonItem, IonLabel,
    RouterModule.forChild([
      {
        path: '',
        component: PowerAdminPageComponent
      }
    ]),
    SharedComponentInfrastructureModule,
    WidgetConfigComponent
  ],
  declarations: [PowerAdminPageComponent]
})
export class PowerAdminPageModule { }
