import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TipoTimbraturaToLongTextPipe } from './pipe/GestionePresenze/tipo-timbratura-to-long-text.pipe';
import { TipoTimbraturaToShortTextPipe } from './pipe/GestionePresenze/tipo-timbratura-to-short-text.pipe';
import { ParGiustificativiToLongTextPipe } from './pipe/GestionePresenze/par-giustificativi-to-long-text.pipe';
import { ParGiustificativiToShortTextPipe } from './pipe/GestionePresenze/par-giustificativi-to-short-text.pipe';
import { StatoRichiestaLongTextPipe } from './pipe/GestionePresenze/stato-richiesta-long-text.pipe';
import { StatoRichiestaShortTextPipe } from './pipe/GestionePresenze/stato-richiesta-short-text.pipe';
import { TipoRichiestaToLongTextPipe } from './pipe/GestionePresenze/tipo-richiesta-to-long-text.pipe';
import { TipoRichiestaToShortTextPipe } from './pipe/GestionePresenze/tipo-richiesta-to-short-text.pipe';
import { IdDipRapportoLavoroToCognomePipe } from './pipe/GestionePresenze/id-dip-rapporto-lavoro-to-cognome.pipe';
import { IdDipRapportoLavoroToNomePipe } from './pipe/GestionePresenze/id-dip-rapporto-lavoro-to-nome.pipe';
import { IdAspNetUsersToCognomePipe } from './pipe/GestionePresenze/id-asp-net-users-to-cognome.pipe';
import { IdAspNetUsersToNomePipe } from './pipe/GestionePresenze/id-asp-net-users-to-nome.pipe';
import { ParAttivitaToLongTextPipe } from './pipe/GestionePresenze/par-attivita-to-long-text.pipe';
import { ParCompetenzaToLongTextPipe } from './pipe/GestionePresenze/par-competenza-to-long-text.pipe';
import { AzCommessaToLongTextPipe } from './pipe/GestionePresenze/az-commessa-to-long-text.pipe';
import { AzClienteToLongTextPipe } from './pipe/GestionePresenze/az-cliente-to-long-text.pipe';
import { SediRepartoUserNavigationComponent } from './components/GestionePresenze/sedi-reparto-user-navigation/sedi-reparto-user-navigation.component';
import { IonButton, IonButtons, IonCard, IonCardContent, IonCardHeader, IonCardTitle, IonCheckbox, IonChip, IonCol, IonContent, IonDatetime, IonDatetimeButton, IonGrid, IonHeader, IonIcon, IonInput, IonItem, IonLabel, IonList, IonModal, IonNote, IonRadio, IonRadioGroup, IonRange, IonRow, IonSearchbar, IonSegment, IonSegmentButton, IonSelect, IonSelectOption, IonText, IonTextarea, IonTitle, IonToggle, IonToolbar } from '@ionic/angular';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { AzSediRepartoToLongTextPipe } from './pipe/GestionePresenze/az-sedireparto-to-long-text.pipe';
import { SeletionSediRepartoDialogComponent } from './components/GestionePresenze/seletion-sedi-reparto-dialog/seletion-sedi-reparto-dialog.component';
import { SeletionSediRepartoUserDialogComponent } from './components/GestionePresenze/seletion-sedi-reparto-user-dialog/seletion-sedi-reparto-user-dialog.component';
import { SharedComponentInfrastructureModule } from './shared-component-infrastructure.module';
import { SeletionParAttivitaDialogComponent } from './components/GestionePresenze/seletion-par-attivita-dialog/seletion-par-attivita-dialog.component';
import { SeletionParCompetenzaDialogComponent } from './components/GestionePresenze/seletion-par-competenza-dialog/seletion-par-competenza-dialog.component';
import { SeletionParTurnoDialogComponent } from './components/GestionePresenze/seletion-par-turno-dialog/seletion-par-turno-dialog.component';
import { SeletionPeriodoDialogComponent } from './components/GestionePresenze/seletion-periodo-dialog/seletion-periodo-dialog.component';
import { AzSediRepartoToShortTextPipe } from './pipe/GestionePresenze/az-sedireparto-to-short-text.pipe';
import { EditDipProfiloOrarioDialogComponent } from './components/GestionePresenze/edit-dip-profilo-orario-dialog/edit-dip-profilo-orario-dialog.component';
import { EditParProfiloFormuleDettDialogComponent } from './components/GestionePresenze/edit-par-profilo-formule-dett-dialog/edit-par-profilo-formule-dett-dialog.component';
import { EditDipProfiloFormuleDialogComponent } from './components/GestionePresenze/edit-dip-profilo-formule-dialog/edit-dip-profilo-formule-dialog.component';
import { ParProfiloOrarioToLongTextPipePipe } from './pipe/GestionePresenze/par-profilo-orario-to-long-text-pipe.pipe';
import { SediRepartoUserSelectionComponent } from './components/GestionePresenze/sedi-reparto-user-selection/sedi-reparto-user-selection.component';
import { ParOrarioToCodicePipe } from './pipe/GestionePresenze/par-orario-to-codice.pipe';
import { ParOrarioToLongTextPipe } from './pipe/GestionePresenze/par-orario-to-long-text.pipe';
import { EditParProfiloOrarioDettaglioOrarioDialogComponent } from './components/GestionePresenze/edit-par-profilo-orario-dettaglio-orario-dialog/edit-par-profilo-orario-dettaglio-orario-dialog.component';
import { EditParOrarioDettaglioOrarioIntervalloHHDialogComponent } from './components/GestionePresenze/edit-par-orario-dettaglio-orario-intervallo-hhdialog/edit-par-orario-dettaglio-orario-intervallo-hhdialog.component';
import { TimeSheetEngineCallerComponent } from './components/GestionePresenze/time-sheet-engine-caller/time-sheet-engine-caller.component';
import { ParCausaliToLongTextPipe } from './pipe/GestionePresenze/par-causali-to-long-text.pipe';
import { ParCausaliToShortTextPipe } from './pipe/GestionePresenze/par-causali-to-short-text.pipe';
import { EditDipGGCausaliDialogComponent } from './components/GestionePresenze/edit-dip-gg-causali-dialog/edit-dip-gg-causali-dialog.component';
import { EditDipGGTimbraturaDialogComponent } from './components/GestionePresenze/edit-dip-gg-timbratura-dialog/edit-dip-gg-timbratura-dialog.component';
import { EditDipGGGiustificativiDialogComponent } from './components/GestionePresenze/edit-dip-gg-giustificativi-dialog/edit-dip-gg-giustificativi-dialog.component';
import { ImportoEuroPipe } from './pipe/GestionePresenze/importo-euro.pipe';
import { EditParExportCauCausaliComponentComponent } from './components/GestionePresenze/edit-par-export-cau-causali-component/edit-par-export-cau-causali-component.component';
import { TipoContatoreToLongTextPipe } from './pipe/GestionePresenze/tipo-contatore-to-long-text.pipe';
import { CartellinoQuadraturaComponent } from './components/GestionePresenze/cartellino-quadratura/cartellino-quadratura.component';
import { EditDipRapportoAutovettureDialogComponent } from './components/GestionePresenze/edit-dip-rapporto-autovetture-dialog/edit-dip-rapporto-autovetture-dialog.component';
import { RimborsoKmDialogComponent } from './components/GestionePresenze/rimborso-km-dialog/rimborso-km-dialog.component';
import { AnnullaRichiestaDialogComponent } from './components/GestionePresenze/annulla-richiesta-dialog/annulla-richiesta-dialog.component';
import { ParametroSelectorModalComponent } from './components/GestionePresenze/parametro-selector-modal/parametro-selector-modal.component';

@NgModule({
  declarations: [
    SediRepartoUserNavigationComponent, SediRepartoUserSelectionComponent,
    SeletionSediRepartoDialogComponent,
    SeletionSediRepartoUserDialogComponent,
    SeletionParAttivitaDialogComponent,
    SeletionParCompetenzaDialogComponent,
    SeletionParTurnoDialogComponent,
    SeletionPeriodoDialogComponent,
    EditDipProfiloOrarioDialogComponent, EditParProfiloOrarioDettaglioOrarioDialogComponent,
    EditParProfiloFormuleDettDialogComponent, EditDipProfiloFormuleDialogComponent,
    EditParOrarioDettaglioOrarioIntervalloHHDialogComponent, TimeSheetEngineCallerComponent,
    EditDipGGCausaliDialogComponent, EditDipGGTimbraturaDialogComponent,
    EditDipGGGiustificativiDialogComponent, EditParExportCauCausaliComponentComponent,
    CartellinoQuadraturaComponent,
    EditDipRapportoAutovettureDialogComponent, RimborsoKmDialogComponent, AnnullaRichiestaDialogComponent,
  ],
  imports: [
    SharedComponentInfrastructureModule,
    CommonModule,
    ParametroSelectorModalComponent,
    IonButton, IonButtons, IonCard, IonCardContent, IonCardHeader, IonCardTitle, IonCheckbox, IonChip, IonCol, IonContent, IonDatetime, IonDatetimeButton, IonGrid, IonHeader, IonIcon, IonInput, IonItem, IonLabel, IonList, IonModal, IonNote, IonRadio, IonRadioGroup, IonRange, IonRow, IonSearchbar, IonSegment, IonSegmentButton, IonSelect, IonSelectOption, IonText, IonTextarea, IonTitle, IonToggle, IonToolbar,
    FormsModule,
    ReactiveFormsModule,
    TipoTimbraturaToLongTextPipe, TipoTimbraturaToShortTextPipe, ParGiustificativiToLongTextPipe, ParGiustificativiToShortTextPipe, ParCausaliToShortTextPipe, ParCausaliToLongTextPipe,
    TipoRichiestaToShortTextPipe, TipoRichiestaToLongTextPipe, StatoRichiestaLongTextPipe, StatoRichiestaShortTextPipe,
    IdDipRapportoLavoroToNomePipe, IdDipRapportoLavoroToCognomePipe,
    IdAspNetUsersToCognomePipe, IdAspNetUsersToNomePipe,
    ParAttivitaToLongTextPipe, ParCompetenzaToLongTextPipe, AzCommessaToLongTextPipe, AzClienteToLongTextPipe,
    AzSediRepartoToLongTextPipe, AzSediRepartoToShortTextPipe, ParProfiloOrarioToLongTextPipePipe,
    ParOrarioToCodicePipe, ParOrarioToLongTextPipe, ImportoEuroPipe,
    TipoContatoreToLongTextPipe
  ],
  exports: [
    TipoTimbraturaToLongTextPipe, TipoTimbraturaToShortTextPipe, ParGiustificativiToLongTextPipe, ParGiustificativiToShortTextPipe, ParCausaliToShortTextPipe, ParCausaliToLongTextPipe,
    TipoRichiestaToShortTextPipe, TipoRichiestaToLongTextPipe, StatoRichiestaLongTextPipe, StatoRichiestaShortTextPipe,
    IdDipRapportoLavoroToNomePipe, IdDipRapportoLavoroToCognomePipe,
    IdAspNetUsersToCognomePipe, IdAspNetUsersToNomePipe,
    ParAttivitaToLongTextPipe, ParCompetenzaToLongTextPipe, AzCommessaToLongTextPipe, AzClienteToLongTextPipe,
    SediRepartoUserNavigationComponent, SediRepartoUserSelectionComponent , SeletionSediRepartoDialogComponent, SeletionSediRepartoUserDialogComponent, SeletionParAttivitaDialogComponent, SeletionParCompetenzaDialogComponent, SeletionParTurnoDialogComponent, SeletionPeriodoDialogComponent, AzSediRepartoToLongTextPipe,
    EditDipProfiloOrarioDialogComponent, ParProfiloOrarioToLongTextPipePipe, EditParProfiloOrarioDettaglioOrarioDialogComponent,
    EditParProfiloFormuleDettDialogComponent, EditDipProfiloFormuleDialogComponent,
    EditParOrarioDettaglioOrarioIntervalloHHDialogComponent, TimeSheetEngineCallerComponent, EditParExportCauCausaliComponentComponent,
    EditDipGGCausaliDialogComponent, EditDipGGTimbraturaDialogComponent,
    EditDipGGGiustificativiDialogComponent, CartellinoQuadraturaComponent,
    EditDipRapportoAutovettureDialogComponent, RimborsoKmDialogComponent, AnnullaRichiestaDialogComponent,
    ParametroSelectorModalComponent,
    ParOrarioToCodicePipe, ParOrarioToLongTextPipe, ImportoEuroPipe,
    TipoContatoreToLongTextPipe
  ]
})
export class SharedComponentGestionePresenzeModuleModule { }
