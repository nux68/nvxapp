import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { IonContent, IonIcon } from '@ionic/angular';
import { RouterModule } from '@angular/router';
import { DashboardPageComponent } from './dashboard-page.component';
import { SharedComponentInfrastructureModule } from '../../../shared/shared-component-infrastructure.module';
import { WidgetSizeHelpComponent } from '../../../shared/components/infrastructure/widgets/widget-size-help/widget-size-help.component';



@NgModule({
  imports: [
    CommonModule,
    FormsModule,
    IonContent, IonIcon,
    RouterModule.forChild([
      {
        path: '',
        component: DashboardPageComponent
      }
    ]),
    SharedComponentInfrastructureModule,
    WidgetSizeHelpComponent
  ],
  declarations: [DashboardPageComponent]
})
export class DashboardPageModule { }
