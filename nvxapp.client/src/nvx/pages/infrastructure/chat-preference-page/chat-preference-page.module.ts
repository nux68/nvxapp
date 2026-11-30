import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { IonCard, IonCardContent, IonContent, IonItem, IonNote, IonSelect, IonSelectOption } from '@ionic/angular';
import { RouterModule } from '@angular/router';
import { SharedComponentInfrastructureModule } from '../../../shared/shared-component-infrastructure.module';
import { ChatPreferencePageComponent } from './chat-preference-page.component';

@NgModule({
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    IonCard, IonCardContent, IonContent, IonItem, IonNote, IonSelect, IonSelectOption,
    RouterModule.forChild([{ path: '', component: ChatPreferencePageComponent }]),
    SharedComponentInfrastructureModule
  ],
  declarations: [ChatPreferencePageComponent],
})
export class ChatPreferencePageModule { }
