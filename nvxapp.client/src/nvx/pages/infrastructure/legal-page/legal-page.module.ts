import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { IonContent, IonIcon } from '@ionic/angular';
import { RouterModule } from '@angular/router';
import { LegalPageComponent } from './legal-page.component';
import { SharedComponentInfrastructureModule } from '../../../shared/shared-component-infrastructure.module';
import { SharedShowcaseModule } from '../../../shared/shared-showcase.module';

// pagine legali pubbliche: /legal (elenco) e /legal/<id> (una pagina), vedi legal-documents.ts
@NgModule({
  imports: [
    CommonModule,
    IonContent, IonIcon,
    RouterModule.forChild([
      {
        path: '',
        component: LegalPageComponent
      }
    ]),
    SharedComponentInfrastructureModule,
    SharedShowcaseModule
  ],
  declarations: [LegalPageComponent]
})
export class LegalPageModule { }
