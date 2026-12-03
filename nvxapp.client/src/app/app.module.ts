import { NgModule, importProvidersFrom } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { RouteReuseStrategy } from '@angular/router';
import { provideHttpClient, withInterceptorsFromDi, withXhr } from '@angular/common/http';

import { IonAccordion, IonAccordionGroup, IonApp, IonBadge, IonButton, IonButtons, IonCard, IonCardContent, IonCardHeader, IonCardTitle, IonChip, IonContent, IonFab, IonFabButton, IonFabList, IonFooter, IonHeader, IonIcon, IonItem, IonLabel, IonList, IonMenu, IonMenuToggle, IonModal, IonNote, IonProgressBar, IonRouterLink, IonRouterOutlet, IonSpinner, IonSplitPane, IonTextarea, IonTitle, IonToolbar, IonicRouteStrategy, provideIonicAngular } from '@ionic/angular';

import { AppComponent } from './app.component';
import { AppRoutingModule } from './app-routing.module';

import { HTTP_INTERCEPTORS } from '@angular/common/http';
import { NvxHttpInterceptor } from '../nvx/http/http-interceptor';
import { HttpBackgroundWorkingComponentComponent } from '../nvx/shared/components/infrastructure/http-background-working-component/http-background-working-component.component';
import { BackgroundWorkingComponent } from '../nvx/shared/components/infrastructure/background-working/background-working.component';
import { FabMenuComponent } from '../nvx/shared/components/infrastructure/fab-menu/fab-menu.component';
import { AssistantWidgetComponent } from '../nvx/shared/components/infrastructure/assistant-avatar/assistant-widget.component';
import { FormsModule } from '@angular/forms';
import { HttpBackgroundErrorDialogComponent } from '../nvx/shared/components/infrastructure/http-background-error-dialog/http-background-error-dialog.component';
import { ParameterLoaderComponent } from '../nvx/shared/components/infrastructure/parameter-loader/parameter-loader.component';
//import { GenericFilterPipe } from '../nvx/pipe/generic-filter.pipe';
import { DIALOG_REDEFINITION } from '../nvx/Utility/infrastructure/dialog-redefinition';
import { DialogRedefinitionAttendanceTrackingService } from '../nvx/Utility/GestionePresenze/dialog-redefinition-attendance-tracking.service';
import { TranslocoPipe } from '@jsverse/transloco';
import { provideNvxI18n } from '../nvx/Utility/infrastructure/i18n.providers';
import { provideServiceWorker } from '@angular/service-worker';
import { environment } from '../environments/environment';
import { ErrorHandler } from '@angular/core';
import { MonitorErrorHandler } from '../nvx/Utility/infrastructure/monitor-error-handler';

@NgModule({
  declarations: [AppComponent,
    HttpBackgroundWorkingComponentComponent,
    HttpBackgroundErrorDialogComponent,
    ParameterLoaderComponent,
    BackgroundWorkingComponent,
    FabMenuComponent
  ],
  imports: [
            BrowserModule,
            IonAccordion, IonAccordionGroup, IonApp, IonBadge, IonButton, IonButtons, IonCard, IonCardContent, IonCardHeader, IonCardTitle, IonChip, IonContent, IonFab, IonFabButton, IonFabList, IonFooter, IonHeader, IonIcon, IonItem, IonLabel, IonList, IonMenu, IonMenuToggle, IonModal, IonNote, IonProgressBar, IonRouterLink, IonRouterOutlet, IonSpinner, IonSplitPane, IonTextarea, IonTitle, IonToolbar,
            AppRoutingModule,
            FormsModule,
            TranslocoPipe,
            AssistantWidgetComponent
  ],
  providers: [
              provideIonicAngular({ mode: 'md' }), // stesso aspetto su desktop, Android e iOS
              provideNvxI18n(), // multilingua: traduzioni, LOCALE_ID e lingua scelta (LanguageService)
              // service worker (lavoro senza rete, ANALISI_INFRASTRUCTURE_OFFLINE.md): solo in produzione; cache della shell e delle traduzioni, mai delle API (ngsw-config.json)
              provideServiceWorker('ngsw-worker.js', { enabled: environment.production, registrationStrategy: 'registerWhenStable:30000' }),
              provideHttpClient(withXhr(), withInterceptorsFromDi()),
              { provide: RouteReuseStrategy, useClass: IonicRouteStrategy },
              { provide: HTTP_INTERCEPTORS, useClass: NvxHttpInterceptor, multi: true },
              // dialog di Infrastructure sostituiti dalla gestione presenze
              { provide: DIALOG_REDEFINITION, useClass: DialogRedefinitionAttendanceTrackingService, multi: true },
              // errori non gestiti del browser anche nel monitoraggio (ANALISI_INFRASTRUCTURE_MONITORAGGIO.md)
              { provide: ErrorHandler, useClass: MonitorErrorHandler },
              //importProvidersFrom(GenericFilterPipe)
  ],
  bootstrap: [AppComponent],
})
export class AppModule {}
