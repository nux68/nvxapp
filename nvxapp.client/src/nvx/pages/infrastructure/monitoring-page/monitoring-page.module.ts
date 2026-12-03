import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import {
  IonBadge, IonButton, IonCard, IonCardContent, IonCardHeader, IonCardTitle, IonContent, IonIcon, IonInput, IonLabel, IonNote,
  IonProgressBar, IonSegment, IonSegmentButton, IonSelect, IonSelectOption
} from '@ionic/angular';
import { SharedComponentInfrastructureModule } from '../../../shared/shared-component-infrastructure.module';

import { MonitoringPageComponent } from './monitoring-page.component';

// Monitoraggio dell'utilizzo (ANALISI_INFRASTRUCTURE_MONITORAGGIO.md): rotta monitoring/:scheda
@NgModule({
  imports: [
    CommonModule,
    IonBadge, IonButton, IonCard, IonCardContent, IonCardHeader, IonCardTitle, IonContent, IonIcon, IonInput, IonLabel, IonNote,
    IonProgressBar, IonSegment, IonSegmentButton, IonSelect, IonSelectOption,
    RouterModule.forChild([
      {
        path: '',
        component: MonitoringPageComponent
      }
    ]),
    SharedComponentInfrastructureModule,
  ],

  declarations: [MonitoringPageComponent],

})
export class MonitoringPageModule { }
