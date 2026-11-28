import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { IonCard, IonCardContent, IonContent, IonItem, IonLabel, IonNote, IonToggle } from '@ionic/angular';
import { RouterModule } from '@angular/router';
import { SharedComponentInfrastructureModule } from '../../../shared/shared-component-infrastructure.module';
import { OfflineCompanySettingPageComponent } from './offline-company-setting-page.component';

@NgModule({
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    IonCard, IonCardContent, IonContent, IonItem, IonLabel, IonNote, IonToggle,
    RouterModule.forChild([{ path: '', component: OfflineCompanySettingPageComponent }]),
    SharedComponentInfrastructureModule
  ],
  declarations: [OfflineCompanySettingPageComponent],
})
export class OfflineCompanySettingPageModule { }
