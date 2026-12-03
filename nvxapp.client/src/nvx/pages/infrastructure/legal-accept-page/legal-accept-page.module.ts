import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { IonCard, IonCardContent, IonCheckbox, IonContent, IonItem, IonLabel, IonNote } from '@ionic/angular';
import { RouterModule } from '@angular/router';
import { LegalAcceptPageComponent } from './legal-accept-page.component';
import { SharedComponentInfrastructureModule } from '../../../shared/shared-component-infrastructure.module';

// accettazione dei documenti legali al primo accesso (BETA64, BETA65): vi porta legalAcceptanceGuard
@NgModule({
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    IonCard, IonCardContent, IonCheckbox, IonContent, IonItem, IonLabel, IonNote,
    RouterModule.forChild([
      {
        path: '',
        component: LegalAcceptPageComponent
      }
    ]),
    SharedComponentInfrastructureModule
  ],
  declarations: [LegalAcceptPageComponent]
})
export class LegalAcceptPageModule { }
