import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule } from '@angular/forms';
import { IonBadge, IonCard, IonCardContent, IonContent, IonInput, IonItem, IonLabel, IonNote, IonSelect, IonSelectOption, IonSpinner, IonText, IonToggle } from '@ionic/angular';
import { RouterModule } from '@angular/router';
import { LicenseForcingPageComponent } from './license-forcing-page.component';
import { SharedComponentInfrastructureModule } from '../../../shared/shared-component-infrastructure.module';

@NgModule({
  imports: [
    CommonModule,
    ReactiveFormsModule,
    IonBadge, IonCard, IonCardContent, IonContent, IonInput, IonItem, IonLabel, IonNote, IonSelect, IonSelectOption, IonSpinner, IonText, IonToggle,
    RouterModule.forChild([
      {
        path: '',
        component: LicenseForcingPageComponent
      }
    ]),
    SharedComponentInfrastructureModule
  ],
  declarations: [LicenseForcingPageComponent]
})
export class LicenseForcingPageModule { }
