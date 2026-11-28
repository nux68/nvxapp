import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { IonButton, IonCard, IonCardContent, IonContent, IonIcon, IonItem, IonLabel, IonList, IonNote } from '@ionic/angular';
import { RouterModule } from '@angular/router';
import { SharedComponentInfrastructureModule } from '../../../shared/shared-component-infrastructure.module';
import { OfflineWorkPageComponent } from './offline-work-page.component';

@NgModule({
  imports: [
    CommonModule,
    FormsModule,
    IonButton, IonCard, IonCardContent, IonContent, IonIcon, IonItem, IonLabel, IonList, IonNote,
    RouterModule.forChild([{ path: '', component: OfflineWorkPageComponent }]),
    SharedComponentInfrastructureModule
  ],
  declarations: [OfflineWorkPageComponent],
})
export class OfflineWorkPageModule { }
