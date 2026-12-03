import { Component, OnDestroy, OnInit, ViewEncapsulation, ChangeDetectionStrategy, HostListener, ElementRef, ViewChild, NgZone, inject, AfterViewInit } from '@angular/core';
import { FestivitaCalendarioService } from '../../../Utility/GestionePresenze/festivita-calendario.service';
import { SediRepartoUserNavigationComponent } from '../../../shared/components/GestionePresenze/sedi-reparto-user-navigation/sedi-reparto-user-navigation.component';
import { ImportoEuroPipe } from '../../../shared/pipe/GestionePresenze/importo-euro.pipe';
import { LanguageService } from '../../../Utility/infrastructure/language.service';
import { UserNavigationService } from '../../../Utility/infrastructure/user-navigation.service';
import { TimeSheetService } from '../../../Utility/GestionePresenze/time-sheet.service';
import { MonthData, SegmentoItem, SegmentoRichiesta } from '../../../Utility/GestionePresenze/time-sheet-common-data';
import { SharedParameterGestionePresenzeService } from '../../../shared/shared-parameter-gestione-presenze.service';
import { Dip_GG_Timbratura_DeleteInModel, Dip_GG_TimbraturaGetInModel, Dip_GG_TimbraturaModel, Dip_GG_TimbraturaPutInModel, TipoTimbratura } from '../../../ClientServer-Service/GestionePresenze/Dip_GG_Timbratura/Models/dip-gg-timbratura-model';
import { Dip_GG_Giustificativi_DeleteInModel, Dip_GG_GiustificativiGetInModel, Dip_GG_GiustificativiModel, Dip_GG_GiustificativiPutInModel } from '../../../ClientServer-Service/GestionePresenze/Dip_GG_Giustificativi/Models/dip-gg-giustificativi-model';
import { Dip_GG_Richiesta_AnnullaApprovata_InModel, Dip_GG_Richiesta_SetState_InModel, Dip_GG_RichiestaModel, StatoRichiesta, TipoRichiesta } from '../../../ClientServer-Service/GestionePresenze/Dip_GG_Richiesta/Models/dip-gg-richiesta-model';
import { DipGGRichiestaService } from '../../../ClientServer-Service/GestionePresenze/Dip_GG_Richiesta/dip-gg-richiesta.service';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { ParGiustificativiToLongTextPipe } from '../../../shared/pipe/GestionePresenze/par-giustificativi-to-long-text.pipe';
import { TipoTimbraturaToLongTextPipe } from '../../../shared/pipe/GestionePresenze/tipo-timbratura-to-long-text.pipe';
import { DateTimeUtilService } from '../../../Utility/infrastructure/date-time-util.service';
import { ModalController, NavController, Platform } from '@ionic/angular';
import { FabMenuItem, FabMenuService } from '../../../Utility/infrastructure/fab-menu.service';
import { RefresherService } from '../../../Utility/GestionePresenze/refresher.service';
import { catchError, map, Subscription } from 'rxjs';
import { DatePipe } from '@angular/common';
import { TimeSheetEngineCallerComponent, TimeSheetEngineCallerData } from '../../../shared/components/GestionePresenze/time-sheet-engine-caller/time-sheet-engine-caller.component';
import { TimeSheetEngineService } from '../../../ClientServer-Service/GestionePresenze/TimeSheet_EngineService/time-sheet-engine.service';
import { Timesheet_AllData_InModel, TimeSheet_CalculateInModel } from '../../../ClientServer-Service/GestionePresenze/TimeSheet_EngineService/Models/time-sheet-engine-model';
import { LongJobNotifierService } from '../../../Utility/infrastructure/long-job-notifier.service';
import { GestionePresenze_JobType } from '../../../Utility/GestionePresenze/GestionePresenze_JobType';
import { Dip_GG_ResultModel, GG_ResultStato } from '../../../ClientServer-Service/GestionePresenze/Dip_GG_Result/Models/dip-gg-result-model';
import { Dip_GG_Causali_DeleteInModel, Dip_GG_CausaliGetInModel, Dip_GG_CausaliModel, Dip_GG_CausaliPutInModel } from '../../../ClientServer-Service/GestionePresenze/Dip_GG_Causali/Models/dip-gg-causali-model';
import { ParCausaliToShortTextPipe } from '../../../shared/pipe/GestionePresenze/par-causali-to-short-text.pipe';
import { Par_Causali_DeleteInModel } from '../../../ClientServer-Service/GestionePresenze/Par_Causali/Models/par-causali-model';
import { CollectionDialogService } from '../../../shared/components/infrastructure/generic-dialog/collection-dialog.service';
import { DipGGCausaliService } from '../../../ClientServer-Service/GestionePresenze/Dip_GG_Causali/dip-gg-causali.service';
import { Par_OrarioIntervalloHHModel } from '../../../ClientServer-Service/GestionePresenze/Par_OrarioIntervalloHH/Models/par-orario-intervallo-hh-model';
import { EditDipGGCausaliDialogComponent } from '../../../shared/components/GestionePresenze/edit-dip-gg-causali-dialog/edit-dip-gg-causali-dialog.component';
import { DipGGTimbraturaService } from '../../../ClientServer-Service/GestionePresenze/Dip_GG_Timbratura/dip-gg-timbratura.service';
import { EditDipGGTimbraturaDialogComponent } from '../../../shared/components/GestionePresenze/edit-dip-gg-timbratura-dialog/edit-dip-gg-timbratura-dialog.component';
import { DipGGGiustificativiService } from '../../../ClientServer-Service/GestionePresenze/Dip_GG_Giustificativi/dip-gg-giustificativi.service';
import { AnnullaRichiestaDialogComponent, AnnullaRichiestaDialogModel } from '../../../shared/components/GestionePresenze/annulla-richiesta-dialog/annulla-richiesta-dialog.component';
import { EditDipGGGiustificativiDialogComponent } from '../../../shared/components/GestionePresenze/edit-dip-gg-giustificativi-dialog/edit-dip-gg-giustificativi-dialog.component';
import { JobNotifierService } from '../../../Utility/infrastructure/job-notifier.service';
import { TranslocoService } from '@jsverse/transloco';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { DipSelectorModalComponent, DipSelectorResult } from '../../../shared/components/infrastructure/dip-selector-modal/dip-selector-modal.component';
import { TimeSheetExportService } from '../../../ClientServer-Service/GestionePresenze/TimeSheet_ExportService/time-sheet-export.service';
import { TimeSheet_ExportPdf_4Admin_InModel } from '../../../ClientServer-Service/GestionePresenze/TimeSheet_ExportService/Models/time-sheet-export-model';


interface DayData {
  date: Date;
  dayOfMonth: number;
  dip_GG_Timbratura: Dip_GG_TimbraturaModel[];
  dip_GG_Giustificativi: Dip_GG_GiustificativiModel[];
  dip_GG_Result: Dip_GG_ResultModel;
  dip_GG_Causali: Dip_GG_CausaliModel[];
}

@Component({
  selector: 'app-time-sheet-power-admin-page',
  templateUrl: './time-sheet-power-admin-page.component.html',
  styleUrls: ['./time-sheet-power-admin-page.component.scss'],
  encapsulation: ViewEncapsulation.None,
  providers: [DatePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class TimeSheetPowerAdminPageComponent implements OnInit, OnDestroy, AfterViewInit {

  // ── dipendente fisso sotto la barra quando la scelta del dipendente esce dalla vista ──
  @ViewChild('navAnchor') private navAnchor?: ElementRef<HTMLElement>;
  @ViewChild('navDipendenti') public navDipendenti?: SediRepartoUserNavigationComponent;
  public navNascosta = false;
  private navObserver?: IntersectionObserver;
  private readonly zone = inject(NgZone);

  ngAfterViewInit(): void {
    if (!this.navAnchor || typeof IntersectionObserver === 'undefined')
      return;
    this.navObserver = new IntersectionObserver(entries => {
      const nascosta = !entries[0].isIntersecting;
      if (nascosta !== this.navNascosta)
        this.zone.run(() => this.navNascosta = nascosta);
    });
    this.navObserver.observe(this.navAnchor.nativeElement);
  }

  /** vai a: apre il dialog standard dei dipendenti del componente di navigazione, che cambia il dipendente come la scelta in alto */
  public vaiADipendente(): void {
    void this.navDipendenti?.openDipSelectorModal();
  }

  /** mese scelto nella fascia fissa: cambia il periodo come la scelta del mese in alto */
  public cambiaMese(mese: number): void {
    const nav = this.navDipendenti;
    if (!nav || mese == null || nav.selectedMonth === mese)
      return;
    nav.selectedMonth = mese;
    nav.onYearOrMonthChange();
  }

  /** cognome e nome del dipendente mostrato */
  public get nomeDipendente(): string {
    if (!this.currUserId)
      return '';
    const dip = this.sharedParameterGestionePresenzeService.DipSelectorItems([this.currUserId])[0];
    return `${dip?.cognome ?? ''} ${dip?.nome ?? ''}`.trim() || (dip?.dettaglio ?? '');
  }

  /** mese mostrato, es. "novembre 2026" */
  public get periodoTesto(): string {
    if (this.currYear === undefined || this.currMonth === undefined)
      return '';
    return new Date(this.currYear, this.currMonth, 1).toLocaleDateString(this.languageService.current || undefined, { month: 'long', year: 'numeric' });
  }



  public loadCounter: boolean;
  public currYear: number;
  public currMonth: number;
  public currUserId: string | undefined;
  public repartoIds: number[];
  // dipendenti della sede/reparto selezionati: tra questi si scelgono quelli da stampare
  private allUsersId: string[] = [];

  public title: string;

  // Valori iniziali opzionali ricevuti via history.state (es. dal ChatAI)
  public initialUserId: string | null = null;
  public initialYear: number | null = null;
  public initialMonth: number | null = null;

  currentMonth: MonthData; // Interfaccia importata per i dati mensili

  /** Pezzi delle richieste su più giorni (inizio/mezzo/fine) e richiesta evidenziata al passaggio del mouse. */
  public segmenti = new Map<SegmentoItem, SegmentoRichiesta>();
  public richiestaEvidenziata: number | null = null;
  currentDays: DayData[] = []; // Array ordinato per i giorni del mese
  public refreshCartellino = 0;  // fa rileggere il riepilogo del mese dopo un ricalcolo

  TipoTimbratura = TipoTimbratura;
  StatoRichiesta = StatoRichiesta;

  private Dip_GG_Richiesta_refreshSub: Subscription;
  private commandExecutedSub: Subscription;

  /*
   Fine del calcolo: la pagina ricarica il mese quando arriva la fine del job (SignalR). Una sola sottoscrizione per i due
   avvisi (Ionic tiene la pagina in memoria: prima ogni ingresso ne aggiungeva altre e un calcolo ricaricava il mese
   molte volte). Se la fine non arriva (connessione caduta) il mese si ricarica comunque dopo qualche secondo.
   Mentre il calcolo lanciato da qui e' in corso non se ne lancia un altro (doppio tocco).
  */
  private jobSubs: Subscription[] = [];
  private attesaFineCalcolo: any = null;
  public calcoloInCorso = false;
  private static readonly AttesaFineCalcoloMs = 15000;

  constructor(private festivitaCalendario: FestivitaCalendarioService, // festivita' dell'azienda evidenziate nel calendario
              private navCtrl: NavController,
              private refresherService: RefresherService,
              public fabMenuService: FabMenuService,
              public timeSheetService: TimeSheetService,
              private dipGGRichiestaService: DipGGRichiestaService,
              public dateTimeUtilService: DateTimeUtilService,
              public userNavigationService: UserNavigationService,
              private modalCtrl: ModalController,
              private dipGGCausaliService: DipGGCausaliService,
              private dipGGTimbraturaService: DipGGTimbraturaService,
              private dipGGGiustificativiService: DipGGGiustificativiService,
              private sharedParameterGestionePresenzeService: SharedParameterGestionePresenzeService,
              private datePipe: DatePipe,
              private collectionDialogService: CollectionDialogService,
              private longJobNotifier: LongJobNotifierService,
              private jobNotifierService: JobNotifierService,
              public timeSheetEngineService: TimeSheetEngineService,
              private platform: Platform,
              private transloco: TranslocoService,
              private userInterfaceService: UserInterfaceService,
              private timeSheetExportService: TimeSheetExportService,
              private languageService: LanguageService
  ) {
    this.title = this.transloco.translate('attendance.pages.timeSheetPowerAdmin.title');
    this.currentMonth = { year: 0, month: 0, days: {}, dip_GG_Richiesta: [], daySlot: [], contatori_Anno_Mese:[] };
  }
  
  // letto una volta e riletto al ridimensionamento della finestra: platform.width() (window.innerWidth)
  // forza il ricalcolo del layout e il template lo usa in ogni riga (lento, es. all'apertura dei dialog)
  private _isMobile: boolean | null = null;
  public get isMobile(): boolean {
    return this._isMobile ??= this.platform.width() < 576;
  }

  @HostListener('window:resize')
  onWindowResize(): void {
    this._isMobile = null;
  }

  ionViewWillEnter() {

    // Legge i valori iniziali passati da history.state (es. dal ChatAI via NavigatePayload)
    const nav = history.state;
    this.initialUserId  = nav?.userId  ?? null;
    this.initialYear    = nav?.year    ?? null;
    this.initialMonth   = nav?.month   ?? null;

    if (this.jobSubs.length === 0) {
      this.jobSubs.push(this.longJobNotifier.jobFinished$.subscribe(jobUpdate => this.fineCalcolo(jobUpdate, true)));
      this.jobSubs.push(this.jobNotifierService.jobFinished$.subscribe(jobUpdate => this.fineCalcolo(jobUpdate, false)));
    }

    this.fabMenuService.fabMenuItem = [

      new FabMenuItem('Elemento 1', 'calendar-number-outline', () => {
        if (this.meseBloccato) { this.avvisoBloccato(); return; }
        this.navCtrl.navigateForward('/requestjustificationuser', {
          state: { currUserId: this.currUserId, fromHR:true }
        });
      }),

      new FabMenuItem('Elemento 1', 'time-outline', () => {
        if (this.meseBloccato) { this.avvisoBloccato(); return; }
        this.navCtrl.navigateForward('/requestclockinguser', {
          state: { currUserId: this.currUserId, fromHR: true }
        });
      }),

      // cartellini del mese in PDF: prima si scelgono i dipendenti, poi parte il job
      new FabMenuItem(this.userInterfaceService.Btn_Pdf.text, this.userInterfaceService.Btn_Pdf.image, () => {
        this.exportPdf();
      }),

    ];
  }



  ionViewWillLeave() {
    this.fabMenuService.fabMenuItem = [];
  }

  async exportPdf() {
    if (this.currYear === undefined || this.currMonth === undefined || this.allUsersId.length === 0)
      return;

    const modal = await this.modalCtrl.create({
      component: DipSelectorModalComponent,
      componentProps: {
        mode: 'multi',
        items: this.sharedParameterGestionePresenzeService.DipSelectorItems(this.allUsersId),
        preselected: this.currUserId ? [this.currUserId] : []
      }
    });
    await modal.present();

    const { data, role } = await modal.onWillDismiss<DipSelectorResult<string>>();
    if (role !== 'confirm' || !data || data.selected.length === 0)
      return;

    const request = new GenericRequest<TimeSheet_ExportPdf_4Admin_InModel>(TimeSheet_ExportPdf_4Admin_InModel);
    request.data.timeSheet_ExportPdf.year = this.currYear;
    request.data.timeSheet_ExportPdf.month = this.currMonth + 1;   // currMonth e' 0-11
    request.data.timeSheet_ExportPdf.selectedUserId = data.selected;

    this.timeSheetExportService.ExportPdf_4Admin(request).subscribe();
  }


  ngOnInit() {
    
    // Registrazione all'observable per ricevere notifiche di ref
    this.Dip_GG_Richiesta_refreshSub = this.refresherService.Dip_GG_Richiesta_refresh$.subscribe(() => {
      this.loadMonth();
    });

    // comando dell'assistente (chat o voce) eseguito: il mese si rilegge subito, senza aspettare
    // la notifica SignalR di fine ricalcolo (che aggiorna poi anche le ore)
    this.commandExecutedSub = this.fabMenuService.commandExecuted$.subscribe(() => {
      if (this.currUserId)
        this.loadMonth();
    });
    
  }

  /** fine di un calcolo (lanciato da qui: lanciatoDaQui = true; da altri: avviso del server): si ricarica il mese se e' quello visualizzato */
  private fineCalcolo(jobUpdate: any, lanciatoDaQui: boolean) {
    if (jobUpdate?.jobType !== GestionePresenze_JobType.TimeSheet_Engine_Calculate)
      return;
    if (lanciatoDaQui) {
      clearTimeout(this.attesaFineCalcolo);
      this.attesaFineCalcolo = null;
      this.calcoloInCorso = false;
    }
    if (this.currUserId &&
        jobUpdate.payload?.year == this.currYear &&
        jobUpdate.payload?.month == (this.currMonth + 1) &&
        jobUpdate.payload?.selectedUserId?.includes(this.currUserId))
      this.loadMonth();
  }

  ngOnDestroy() {
    this.navObserver?.disconnect();
    // Deregistrazione per evitare memory leak
    if (this.Dip_GG_Richiesta_refreshSub) {
      this.Dip_GG_Richiesta_refreshSub.unsubscribe();
    }
    this.commandExecutedSub?.unsubscribe();
    this.jobSubs.forEach(s => s.unsubscribe());
    this.jobSubs = [];
    clearTimeout(this.attesaFineCalcolo);
    
  }

  trackByDay(index: number, day: DayData): number {
    return day.dayOfMonth;
  }

 


  loadMonth() {
    // festivita' dell'azienda per il calendario (rilette a ogni mese caricato: poche righe)
    this.festivitaCalendario.Carica();
    if (!this.currUserId) {
      // Se non c'è un utente selezionato, resettiamo i dati
      this.currentDays = [];
      return;
    }

    // Chiama il servizio per ottenere i dati del mese
    this.timeSheetService.getMonthData(this.currYear, this.currMonth, this.currUserId, this.loadCounter).subscribe(monthData => {

      if (this.loadCounter) {
        // Primo caricamento: prendo tutto
        this.currentMonth = monthData;

      } else {
        // Caricamento successivo: NON sovrascrivo contatori_Anno_Mese
        this.currentMonth = {
          ...monthData,
          contatori_Anno_Mese: this.currentMonth.contatori_Anno_Mese
        };
      }
      
      /*  DISABILIATTO xke manca strategia di refresh efficace */
      //this.loadCounter = false;
      this.buildDaysList();
      this.segmenti = this.timeSheetService.segmentiDelMese(this.currentMonth);
      this.refreshCartellino++;
    });

    //////////////////////////
    //let request: GenericRequest<Timesheet_AllData_InModel> = new GenericRequest<Timesheet_AllData_InModel>(Timesheet_AllData_InModel);
    //request.data = new Timesheet_AllData_InModel();
    //request.data.dal = new Date(Date.UTC(this.currYear, this.currMonth , 1)).toISOString();
    //request.data.al = new Date(Date.UTC(this.currYear, this.currMonth+1, 0)).toISOString();
    //request.data.usersId = [this.currUserId];
    //this.timeSheetEngineService.Get_Timesheet_AllData(request).subscribe(x => {
    //  var c = x;
    //});
    //////////////////////////




  }

  buildDaysList() {
    const daysInMonth = new Date(this.currYear, this.currMonth + 1, 0).getDate();

    // Se il numero di giorni è cambiato (mese diverso), ricrea l'array
    if (this.currentDays.length !== daysInMonth) {
      this.currentDays = [];
      for (let i = 1; i <= daysInMonth; i++) {
        const date = new Date(this.currYear, this.currMonth, i);
        const dayData = this.currentMonth.days[i];
        this.currentDays.push({
          date: date,
          dayOfMonth: i,
          dip_GG_Timbratura: dayData?.dip_GG_Timbratura || [],
          dip_GG_Giustificativi: dayData?.dip_GG_Giustificativi || [],
          dip_GG_Result: dayData?.dip_GG_Result,
          dip_GG_Causali: dayData?.dip_GG_Causali || [],
        });
      }
    } else {
      // Stesso mese: aggiorna i dati in-place senza toccare i riferimenti dell'array
      for (let i = 0; i < daysInMonth; i++) {
        const dayData = this.currentMonth.days[i + 1];
        this.currentDays[i].dip_GG_Timbratura = dayData?.dip_GG_Timbratura || [];
        this.currentDays[i].dip_GG_Giustificativi = dayData?.dip_GG_Giustificativi || [];
        this.currentDays[i].dip_GG_Result = dayData?.dip_GG_Result;
        this.currentDays[i].dip_GG_Causali = dayData?.dip_GG_Causali || [];
      }
    }
  }

  /** fine settimana o festivita' del calendario aziendale (es. 8 dicembre): stesso colore nel calendario */
  isWeekend(date: Date): boolean {
    const day = date.getDay();
    return day === 0 || day === 6 || this.festivitaCalendario.IsFestivo(date); // 0 = domenica, 6 = sabato
  }

  


 
  onPeriodChange(period: { year: number, month: number } | undefined): void {
    if (period) {

      if (this.currYear != period.year)
        this.loadCounter = true;

      this.currYear = period.year;
      this.currMonth = period.month - 1;
      this.loadMonth();
    }
  }

  onCurrentUserChanged(userId: string[] | undefined): void {
    if (userId == undefined)
      return;

    if (this.currUserId != userId[0])
      this.loadCounter = true;

    this.currUserId = userId[0];
    this.loadMonth();
  }

  // Metodi per gestire altri eventi dall'app-sedi-reparto-user-navigation
  onSedeChanged(sediId: number | undefined): void { }
  onRepartiChanged(repartoIds: number[] | undefined): void {
    this.repartoIds = repartoIds;
  }
  onAllUsersInSelectionChanged(userIds: string[] | undefined): void {
    this.allUsersId = userIds ?? [];
  }
  //////


//   enum Color {
//  Red = "RED",
//  Green = "GREEN",
//  Blue = "BLUE"
//}

  

  isActionSheetOpen = false;

  public actionSheetButtons = [{
          text: '',
          role: '',
          data: {
            action: '',
          },
        }
    ];

  public actionSheetButtonsRequest = [
    {
      text: this.transloco.translate('attendance.pages.timeSheetPowerAdmin.approveRequest'),
      role: actionSheet_Action.richieste_PREFIX + "_" + actionSheet_Action.approva,
      data: {
        action: actionSheet_Action.richieste_PREFIX + "_" + actionSheet_Action.approva,
      },
    },
    {
      text: this.transloco.translate('attendance.pages.timeSheetPowerAdmin.rejectRequest'),
      role: actionSheet_Action.richieste_PREFIX + "_" + actionSheet_Action.rifiuta,
      data: {
        action: actionSheet_Action.richieste_PREFIX + "_" + actionSheet_Action.rifiuta,
      },
    },

  ];
  
  // richiesta gia' approvata: l'HR la puo' annullare (revoca auto-approvata con nota e notifica al dipendente)
  public actionSheetButtonsRequestApprovata = [
    {
      text: this.transloco.translate('attendance.pages.timeSheetPowerAdmin.cancelApprovedRequest'),
      role: actionSheet_Action.richieste_PREFIX + "_" + actionSheet_Action.annullarichiesta,
      data: {
        action: actionSheet_Action.richieste_PREFIX + "_" + actionSheet_Action.annullarichiesta,
      },
    },
  ];

  public actionSheetButtonsCausali = [
    {
      text: this.transloco.translate('attendance.pages.timeSheetPowerAdmin.editReasonCode'),
      role: actionSheet_Action.Causali_PREFIX + "_" + actionSheet_Action.modificacausale,
      data: {
        action: actionSheet_Action.Causali_PREFIX + "_" + actionSheet_Action.modificacausale,
      },
    },
    {
      text: this.transloco.translate('attendance.pages.timeSheetPowerAdmin.deleteReasonCode'),
      role: actionSheet_Action.Causali_PREFIX + "_" + actionSheet_Action.cancellacausale,
      data: {
        action: actionSheet_Action.Causali_PREFIX + "_" + actionSheet_Action.cancellacausale,
      },
    },
    {
      text: this.transloco.translate('attendance.pages.timeSheetPowerAdmin.addReasonCode'),
      role: actionSheet_Action.Causali_PREFIX + "_" + actionSheet_Action.aggiungicausale,
      data: {
        action: actionSheet_Action.Causali_PREFIX + "_" + actionSheet_Action.aggiungicausale,
      },
    },

  ];

  public actionSheetButtonsTimbrature = [
    {
      text: this.transloco.translate('attendance.pages.timeSheetPowerAdmin.editClocking'),
      role: actionSheet_Action.Timbrature_PREFIX + "_" + actionSheet_Action.modificatimbratura,
      data: {
        action: actionSheet_Action.Timbrature_PREFIX + "_" + actionSheet_Action.modificatimbratura,
      },
    },
    {
      text: this.transloco.translate('attendance.pages.timeSheetPowerAdmin.deleteClocking'),
      role: actionSheet_Action.Timbrature_PREFIX + "_" + actionSheet_Action.cancellatimbratura,
      data: {
        action: actionSheet_Action.Timbrature_PREFIX + "_" + actionSheet_Action.cancellatimbratura,
      },
    },
    {
      text: this.transloco.translate('attendance.pages.timeSheetPowerAdmin.addClocking'),
      role: actionSheet_Action.Timbrature_PREFIX + "_" + actionSheet_Action.aggiungitimbratura,
      data: {
        action: actionSheet_Action.Timbrature_PREFIX + "_" + actionSheet_Action.aggiungitimbratura,
      },
    },

  ];


  public actionSheetButtonsGiustificativi = [
    {
      text: this.transloco.translate('attendance.pages.timeSheetPowerAdmin.editJustification'),
      role: actionSheet_Action.Giustificativi_PREFIX + "_" + actionSheet_Action.modificagiustificativi,
      data: {
        action: actionSheet_Action.Giustificativi_PREFIX + "_" + actionSheet_Action.modificagiustificativi,
      },
    },
    {
      text: this.transloco.translate('attendance.pages.timeSheetPowerAdmin.deleteJustification'),
      role: actionSheet_Action.Giustificativi_PREFIX + "_" + actionSheet_Action.cancellagiustificativi,
      data: {
        action: actionSheet_Action.Giustificativi_PREFIX + "_" + actionSheet_Action.cancellagiustificativi,
      },
    },
    {
      text: this.transloco.translate('attendance.pages.timeSheetPowerAdmin.addJustification'),
      role: actionSheet_Action.Giustificativi_PREFIX + "_" + actionSheet_Action.aggiungigiustificativi,
      data: {
        action: actionSheet_Action.Giustificativi_PREFIX + "_" + actionSheet_Action.aggiungigiustificativi,
      },
    },

  ];



  public actionSheetButtonsDay = [


    {
      text: 'Aggiungi giustificativo al giono ###',
      role: actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Day_Add_Giustificativo,
      data: {
        action: actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Day_Add_Giustificativo,
      },
    },

    {
      text: 'Aggiungi timbratura al giono ###',
      role: actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Day_Add_Timbratura,
      data: {
        action: actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Day_Add_Timbratura,
      },
    },

    {
      text: 'Aggiungi causale al giono ###',
      role: actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Day_Add_Causale,
      data: {
        action: actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Day_Add_Causale,
      },
    },

    {
      text: 'Calcola ###',
      role: actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_X,
      data: {
        action: actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_X,
      },
    },
    {
      text: 'Calcola ###',
      role: actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_To,
      data: {
        action: actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_To,
      },
    },
    {
      text: 'Calcola ###',
      role: actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_From,
      data: {
        action: actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_From,
      },
    },
    {
      text: this.transloco.translate('attendance.pages.timeSheetPowerAdmin.calcWholeMonth'),
      role: actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_All,
      data: {
        action: actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_All,
      },
    },
    

  ];


  private actionSheetOpenSelectObj: Dip_GG_GiustificativiModel | Dip_GG_TimbraturaModel | DayData | Dip_GG_CausaliModel;
  public actionSheetHeader = '';
  public actionSheetSubHeader = '';

  /*
   Cartellino chiuso (mese approvato): i giorni hanno lo stato Locked e il server rifiuta ogni modifica.
   Invece dei comandi si mostra subito l'avviso; resta libero solo "Riapri" del cartellino di quadratura
   (e il PDF, che non modifica nulla).
  */
  private giornoDi(obj: any): DayData | undefined {
    return this.currentDays.find(d => d === obj || d.dip_GG_Timbratura?.includes(obj) ||
                                      d.dip_GG_Giustificativi?.includes(obj) || d.dip_GG_Causali?.includes(obj));
  }

  private static giornoBloccato(day: DayData | undefined): boolean {
    return !!day?.dip_GG_Result && (day.dip_GG_Result.stato & GG_ResultStato.Locked) !== 0;
  }

  public get meseBloccato(): boolean {
    return this.currentDays.some(d => TimeSheetPowerAdminPageComponent.giornoBloccato(d));
  }

  private avvisoBloccato() {
    this.collectionDialogService.ConfirmCancelDialog(this.transloco.translate('attendance.pages.timeSheetPowerAdmin.lockedTimesheet'));
  }

  actionSheetOpen(obj: any) {
    if (TimeSheetPowerAdminPageComponent.giornoBloccato(this.giornoDi(obj))) {
      this.avvisoBloccato();
      return;
    }
    if ('idPar_Giustificativi' in obj) { //JUST

      const giustificativo = obj as Dip_GG_GiustificativiModel;

      if (giustificativo.idDip_GG_Richiesta == null) 
      {
        //just
        this.actionSheetButtons = this.actionSheetButtonsGiustificativi;
      }
      else
      {
        // approvazione richieste (o annullamento se gia' approvata)
        this.actionSheetButtons = this.buttonsRichiesta(this.get_Dip_GG_Richiesta(giustificativo.idDip_GG_Richiesta));
      }
      

      const parGiustificativiToLongTextPipe = new ParGiustificativiToLongTextPipe(this.sharedParameterGestionePresenzeService);

      
      this.actionSheetOpenSelectObj = giustificativo;
      this.actionSheetHeader = this.transloco.translate('attendance.pages.timeSheetPowerAdmin.justificationHeader', { name: parGiustificativiToLongTextPipe.transform(giustificativo.idPar_Giustificativi), date: this.dateTimeUtilService.DateTo_ggmmyyyy(giustificativo.data) });
      this.actionSheetSubHeader = null;

    }
    else if ('timbraturaTipo' in obj) { //TIMBRATURA


      const timbratura = obj as Dip_GG_TimbraturaModel;

      if (timbratura.idDip_GG_Richiesta == null) {
        // timbrature
        this.actionSheetButtons = this.actionSheetButtonsTimbrature;
      }
      else {
        // approvazione richieste (o annullamento se gia' approvata)
        this.actionSheetButtons = this.buttonsRichiesta(this.get_Dip_GG_Richiesta(timbratura.idDip_GG_Richiesta));
      }

      

      const tipoTimbraturaToLongTextPipe = new TipoTimbraturaToLongTextPipe();
      
      this.actionSheetOpenSelectObj = timbratura;
      this.actionSheetHeader = this.transloco.translate('attendance.pages.timeSheetPowerAdmin.clockingHeader', { type: tipoTimbraturaToLongTextPipe.transform(timbratura.timbraturaTipo), date: this.dateTimeUtilService.DateTo_ggmmyyyy_hhmm(timbratura.timbratura) });
      this.actionSheetSubHeader = null;


    }
    else if ('idPar_Causali' in obj) {  //CAUSALI

      this.actionSheetButtons = this.actionSheetButtonsCausali;

      const parCausaliToShortTextPipe = new ParCausaliToShortTextPipe(this.sharedParameterGestionePresenzeService);

      const causale = obj as Dip_GG_CausaliModel;
      // causale a importo: l'importo al posto delle ore
      const valoreCausale = causale.importo != null ? new ImportoEuroPipe(this.languageService).transform(causale.importo) : (causale.valore ?? '').slice(0, 5);
      this.actionSheetOpenSelectObj = causale;
      this.actionSheetHeader = this.transloco.translate('attendance.pages.timeSheetPowerAdmin.reasonCodeHeader', { date: this.dateTimeUtilService.DateTo_ggmmyyyy(new Date(causale.data)) });
      this.actionSheetSubHeader = null;

      const dynamicButtons = JSON.parse(JSON.stringify(this.actionSheetButtonsCausali));
      dynamicButtons.find((b: any) => b.role === actionSheet_Action.Causali_PREFIX + "_" + actionSheet_Action.cancellacausale).text = this.transloco.translate('attendance.pages.timeSheetPowerAdmin.deleteReasonCodeDetail', { code: parCausaliToShortTextPipe.transform(causale.idPar_Causali), date: this.dateTimeUtilService.DateTo_ggmmyyyy(new Date(causale.data)), value: valoreCausale });
      dynamicButtons.find((b: any) => b.role === actionSheet_Action.Causali_PREFIX + "_" + actionSheet_Action.modificacausale).text = this.transloco.translate('attendance.pages.timeSheetPowerAdmin.editReasonCodeDetail', { code: parCausaliToShortTextPipe.transform(causale.idPar_Causali), date: this.dateTimeUtilService.DateTo_ggmmyyyy(new Date(causale.data)), value: valoreCausale });

      

      this.actionSheetButtons = dynamicButtons;
    }
    else if ('dayOfMonth' in obj) {
      //menu giorno
      
      const currDay = obj as DayData;
      this.actionSheetOpenSelectObj = currDay;
      this.actionSheetHeader = this.transloco.translate('attendance.pages.timeSheetPowerAdmin.dayHeader', { day: this.datePipe.transform(currDay.date, 'dd EEE') });

      //this.actionSheetButtons = this.actionSheetButtonsDay;

      // Clona l'array per evitare di modificare l'originale
      const dynamicButtons = JSON.parse(JSON.stringify(this.actionSheetButtonsDay));

      // Formatta il giorno per il testo del pulsante
      const dayText = this.datePipe.transform(currDay.date, 'dd');
      const dayTextExt = this.datePipe.transform(currDay.date, 'dd EEE');

      // Aggiorna dinamicamente il testo dei pulsanti
      dynamicButtons.find((b: any) => b.role === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_X).text = this.transloco.translate('attendance.pages.timeSheetPowerAdmin.calcDay', { day: dayTextExt });
      dynamicButtons.find((b: any) => b.role === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_To).text = this.transloco.translate('attendance.pages.timeSheetPowerAdmin.calcToDay', { day: dayText });
      const lastDayText = this.datePipe.transform(new Date(this.currYear, this.currMonth + 1, 0), 'dd');
      dynamicButtons.find((b: any) => b.role === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_From).text = this.transloco.translate('attendance.pages.timeSheetPowerAdmin.calcFromDay', { day: dayText, lastDay: lastDayText });
      dynamicButtons.find((b: any) => b.role === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Day_Add_Causale).text = this.transloco.translate('attendance.pages.timeSheetPowerAdmin.addReasonCodeToDay', { day: dayTextExt });
      dynamicButtons.find((b: any) => b.role === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Day_Add_Timbratura).text = this.transloco.translate('attendance.pages.timeSheetPowerAdmin.addClockingToDay', { day: dayTextExt });
      dynamicButtons.find((b: any) => b.role === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Day_Add_Giustificativo).text = this.transloco.translate('attendance.pages.timeSheetPowerAdmin.addJustificationToDay', { day: dayTextExt });
     
      


      this.actionSheetButtons = dynamicButtons;
      

      this.actionSheetSubHeader = null;

    }

    // giorno fuori dal rapporto di lavoro: nessun nuovo movimento, si possono solo togliere quelli presenti
    const giorno = 'dayOfMonth' in obj ? obj.date : ('timbraturaTipo' in obj ? obj.giornoCompetenza : obj.data);
    const fuori = this.timeSheetService.fuoriRapporto(this.currentMonth, giorno);
    if (fuori) {
      const ammessi = (this.actionSheetButtons ?? []).filter((b: any) =>
        b.role === 'cancel' || b.role?.includes('cancella') || b.role?.includes(actionSheet_Action.rifiuta) || b.role?.includes(actionSheet_Action.annullarichiesta));
      if (!ammessi.some((b: any) => b.role !== 'cancel')) {
        this.collectionDialogService.ConfirmCancelDialog(
          this.transloco.translate('attendance.pages.timeSheetPowerAdmin.outOfEmploymentNoMovements', { date: this.datePipe.transform(giorno, 'dd-MM-yyyy'), status: this.timeSheetService.fuoriRapportoTesto(fuori).toLowerCase() }));
        return;
      }
      this.actionSheetButtons = ammessi;
      this.actionSheetSubHeader = this.transloco.translate('attendance.pages.timeSheetPowerAdmin.outOfEmploymentDeleteOnly');
    }

    this.isActionSheetOpen = true;
  }

  actionSheetExecute(event: any) {
    this.isActionSheetOpen = false;

    /*RICHIESTE*/
    if (event?.detail?.data?.action?.startsWith(actionSheet_Action.richieste_PREFIX))
    {
      // annullamento HR di una richiesta approvata: dialog con la nota, poi la revoca auto-approvata sul server
      if (event.detail.data.action === actionSheet_Action.richieste_PREFIX + "_" + actionSheet_Action.annullarichiesta) {
        this.annullaRichiestaApprovata();
        return;
      }

      let IdDip_GG_Richiesta: number[] = [];
      if ('idPar_Giustificativi' in this.actionSheetOpenSelectObj)
      {
        const giustificativo = this.actionSheetOpenSelectObj as Dip_GG_GiustificativiModel;
        IdDip_GG_Richiesta.push(giustificativo.idDip_GG_Richiesta);

      } else if ('timbraturaTipo' in this.actionSheetOpenSelectObj) {
        const timbratura = this.actionSheetOpenSelectObj as Dip_GG_TimbraturaModel;
        IdDip_GG_Richiesta.push(timbratura.idDip_GG_Richiesta);
      }

      
 


      if (IdDip_GG_Richiesta.length > 0)
      {
        let request: GenericRequest<Dip_GG_Richiesta_SetState_InModel> = new GenericRequest<Dip_GG_Richiesta_SetState_InModel>(Dip_GG_Richiesta_SetState_InModel);

        request.data.fromHR = true;


        if (event?.detail?.data?.action.includes(actionSheet_Action.approva)) {
          request.data.richiestaStato = StatoRichiesta.Approvata;
        } else if (event?.detail?.data?.action.includes(actionSheet_Action.rifiuta)) {
          request.data.richiestaStato = StatoRichiesta.Rifiutata;
        }

        request.data.idDip_GG_Richiesta = IdDip_GG_Richiesta;
        this.dipGGRichiestaService.SetState(request).subscribe(res => {
          this.loadMonth();
        });
      }

    }
    /*MENU DAY*/
    else if (event?.detail?.data?.action?.startsWith(actionSheet_Action.Calcola_Day_PREFIX))
    {

      const selectedDay = this.actionSheetOpenSelectObj as DayData;

      /* CALCOLI*  */
      if (event?.detail?.data?.action === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_All ||
          event?.detail?.data?.action === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_X ||
          event?.detail?.data?.action === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_From ||
          event?.detail?.data?.action === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_To)
      {
        let dal = "";
        let al = "";

        if (event?.detail?.data?.action === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_All)
        {
          dal = this.datePipe.transform(new Date(this.currYear, this.currMonth, 1), 'yyyy-MM-dd');
          al = this.datePipe.transform(new Date(this.currYear, this.currMonth + 1, 0), 'yyyy-MM-dd');
        } else if (event?.detail?.data?.action === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_X) {
          dal = this.datePipe.transform(selectedDay.date, 'yyyy-MM-dd');
          al = this.datePipe.transform(selectedDay.date, 'yyyy-MM-dd');
        } else if (event?.detail?.data?.action === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_From) {
          dal = this.datePipe.transform(selectedDay.date, 'yyyy-MM-dd');
          al = this.datePipe.transform(new Date(this.currYear, this.currMonth + 1, 0), 'yyyy-MM-dd');
        } else if (event?.detail?.data?.action === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Calcola_Day_To) {
          dal = this.datePipe.transform(new Date(this.currYear, this.currMonth, 1), 'yyyy-MM-dd');
          al = this.datePipe.transform(selectedDay.date, 'yyyy-MM-dd');
        }

        this.TimeSheetEngineCallerDialog_Open(dal, al);
      }


      var idDip_RapportoLavoro = this.timeSheetService.get_IdDip_RapportoLavoro(this.currentMonth, this.currUserId, selectedDay.date);
      if (idDip_RapportoLavoro == 0) {
        this.collectionDialogService.ConfirmCancelDialog(this.transloco.translate('attendance.pages.timeSheetPowerAdmin.noActiveEmployment', { date: this.datePipe.transform(selectedDay.date, "dd-MM-yyyy") }));
      }
      else {

        /*AGGIUNGI CAUSALI*/
        if (event?.detail?.data?.action === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Day_Add_Causale) {
          const request: GenericRequest<Dip_GG_CausaliGetInModel> = new GenericRequest<Dip_GG_CausaliGetInModel>(Dip_GG_CausaliGetInModel);
          request.data.id = 0;

          request.data.data = this.datePipe.transform(selectedDay.date, "yyyy-MM-dd'T'HH:mm:ss");
          request.data.idDip_RapportoLavoro = idDip_RapportoLavoro;

          this.dipGGCausaliService.Dip_GG_Causali_Get(request).subscribe(res => {
            this.handleButtonModificaCausaleClick(res.data.dip_GG_Causali);
          });


        }

        /*AGGIUNGI TIMBRATURE*/
        if (event?.detail?.data?.action === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Day_Add_Timbratura) {
          const request: GenericRequest<Dip_GG_TimbraturaGetInModel> = new GenericRequest<Dip_GG_TimbraturaGetInModel>(Dip_GG_TimbraturaGetInModel);
          request.data.id = 0;

          request.data.data = this.datePipe.transform(selectedDay.date, "yyyy-MM-dd'T'HH:mm:ss");
          request.data.idDip_RapportoLavoro = idDip_RapportoLavoro;
          
          this.dipGGTimbraturaService.Dip_GG_Timbratura_Get(request).subscribe(res => {
            this.handleButtonModificaTimbraturaClick(res.data.dip_GG_Timbratura);
          });

        }

        /*AGGIUNGI GIUSTIFICATIVO*/
        if (event?.detail?.data?.action === actionSheet_Action.Calcola_Day_PREFIX + "_" + actionSheet_Action.Day_Add_Giustificativo) {
          const request: GenericRequest<Dip_GG_GiustificativiGetInModel> = new GenericRequest<Dip_GG_GiustificativiGetInModel>(Dip_GG_GiustificativiGetInModel);
          request.data.id = 0;

          request.data.data = this.datePipe.transform(selectedDay.date, "yyyy-MM-dd'T'HH:mm:ss");
          request.data.idDip_RapportoLavoro = idDip_RapportoLavoro;
          
          this.dipGGGiustificativiService.Dip_GG_Giustificativi_Get(request).subscribe(res => {
            this.handleButtonModificaGiustificativoClick(res.data.dip_GG_Giustificativi);
          });

        }


      }



      

      

      
    }
    /*MENU CAUSALI*/
    else if (event?.detail?.data?.action?.startsWith(actionSheet_Action.Causali_PREFIX))
    {

      if (event?.detail?.data?.action === actionSheet_Action.Causali_PREFIX + "_" + actionSheet_Action.cancellacausale)
        this.handleButtonCancellaCausaleClick(this.actionSheetOpenSelectObj);
      if (event?.detail?.data?.action === actionSheet_Action.Causali_PREFIX + "_" + actionSheet_Action.modificacausale)
        this.handleButtonModificaCausaleClick(this.actionSheetOpenSelectObj);
      if (event?.detail?.data?.action === actionSheet_Action.Causali_PREFIX + "_" + actionSheet_Action.aggiungicausale) {

        const causale = this.actionSheetOpenSelectObj as Dip_GG_CausaliModel;

        const request: GenericRequest<Dip_GG_CausaliGetInModel> = new GenericRequest<Dip_GG_CausaliGetInModel>(Dip_GG_CausaliGetInModel);
        request.data.id = 0;
        
        request.data.data = this.datePipe.transform(causale.data,"yyyy-MM-dd'T'HH:mm:ss");
        request.data.idDip_RapportoLavoro = this.timeSheetService.get_IdDip_RapportoLavoro(this.currentMonth,this.currUserId, new Date(request.data.data));

        if (request.data.idDip_RapportoLavoro == 0) {
          this.collectionDialogService.ConfirmCancelDialog(this.transloco.translate('attendance.pages.timeSheetPowerAdmin.noActiveEmployment', { date: request.data.data }));
        }
        else {
          this.dipGGCausaliService.Dip_GG_Causali_Get(request).subscribe(res => {
            this.handleButtonModificaCausaleClick(res.data.dip_GG_Causali);
          });
        }
        

        
      }
        

    }
    /*MENU TIMBRATURA*/
    else if (event?.detail?.data?.action?.startsWith(actionSheet_Action.Timbrature_PREFIX)) {

      if (event?.detail?.data?.action === actionSheet_Action.Timbrature_PREFIX + "_" + actionSheet_Action.cancellatimbratura)
        this.handleButtonCancellaTimbraturaClick(this.actionSheetOpenSelectObj);
      if (event?.detail?.data?.action === actionSheet_Action.Timbrature_PREFIX + "_" + actionSheet_Action.modificatimbratura)
        this.handleButtonModificaTimbraturaClick(this.actionSheetOpenSelectObj);
      if (event?.detail?.data?.action === actionSheet_Action.Timbrature_PREFIX + "_" + actionSheet_Action.aggiungitimbratura) {

        const timbratura = this.actionSheetOpenSelectObj as Dip_GG_TimbraturaModel;
        

        const request: GenericRequest<Dip_GG_CausaliGetInModel> = new GenericRequest<Dip_GG_CausaliGetInModel>(Dip_GG_CausaliGetInModel);
        request.data.id = 0;
        
        request.data.data = this.datePipe.transform( timbratura.giornoCompetenza,"yyyy-MM-dd'T'HH:mm:ss");
        request.data.idDip_RapportoLavoro = this.timeSheetService.get_IdDip_RapportoLavoro(this.currentMonth,this.currUserId, new Date(request.data.data));

        this.dipGGTimbraturaService.Dip_GG_Timbratura_Get(request).subscribe(res => {
          this.handleButtonModificaTimbraturaClick(res.data.dip_GG_Timbratura);
        });

      }
      

    }
    /*MENU GIUSTIFICATIVO*/
    else if (event?.detail?.data?.action?.startsWith(actionSheet_Action.Giustificativi_PREFIX)) {

      if (event?.detail?.data?.action === actionSheet_Action.Giustificativi_PREFIX + "_" + actionSheet_Action.cancellagiustificativi)
        this.handleButtonCancellaGiustificativoClick(this.actionSheetOpenSelectObj);
      if (event?.detail?.data?.action === actionSheet_Action.Giustificativi_PREFIX + "_" + actionSheet_Action.modificagiustificativi)
        this.handleButtonModificaGiustificativoClick(this.actionSheetOpenSelectObj);
      if (event?.detail?.data?.action === actionSheet_Action.Giustificativi_PREFIX + "_" + actionSheet_Action.aggiungigiustificativi) {

        const timbratura = this.actionSheetOpenSelectObj as Dip_GG_GiustificativiModel;

        const request: GenericRequest<Dip_GG_GiustificativiGetInModel> = new GenericRequest<Dip_GG_GiustificativiGetInModel>(Dip_GG_GiustificativiGetInModel);
        request.data.id = 0;

        request.data.data = this.datePipe.transform(timbratura.data, "yyyy-MM-dd'T'HH:mm:ss");
        request.data.idDip_RapportoLavoro = this.timeSheetService.get_IdDip_RapportoLavoro(this.currentMonth, this.currUserId, new Date(request.data.data));

        this.dipGGGiustificativiService.Dip_GG_Giustificativi_Get(request).subscribe(res => {
          this.handleButtonModificaGiustificativoClick(res.data.dip_GG_Giustificativi);
        });

      }


    }



  }


  get_Dip_GG_Richiesta(idDip_GG_Richiesta?: number): Dip_GG_RichiestaModel | null {

    const req = this.currentMonth.dip_GG_Richiesta.find(x => x.id === idDip_GG_Richiesta);
    return req;

  }

  /** scheda mobile: niente ore teoriche e nessuna voce (riposi, festivi non lavorati) o giorno fuori dal rapporto senza voci */
  giornoVuoto(day: DayData): boolean {
    const voci = (day.dip_GG_Timbratura?.length ?? 0) + (day.dip_GG_Giustificativi?.length ?? 0) + (day.dip_GG_Causali?.length ?? 0);
    if (voci > 0)
      return false;
    const teoriche = (day.dip_GG_Result?.hH_Teo ?? '').toString().slice(0, 5);
    return teoriche === '' || teoriche === '00:00' || !!this.timeSheetService.fuoriRapporto(this.currentMonth, day.date);
  }

  get_label_day_color(day: any): string | null {

    if (this.isWeekend(day))
      return "var(--ion-color-primary)";
    else
      return "var(--ion-color-medium)";

  }



  async TimeSheetEngineCallerDialog_Open(dal: string, al: string) {

    // calcolo gia' lanciato e non ancora finito: niente secondo calcolo (doppio tocco)
    if (this.calcoloInCorso)
      return;


    
    let timeSheetEngineCallerData: TimeSheetEngineCallerData = new TimeSheetEngineCallerData();

    timeSheetEngineCallerData.initialSelectedUserId = this.currUserId;
    timeSheetEngineCallerData.dal = dal;
    timeSheetEngineCallerData.al = al;
    timeSheetEngineCallerData.approva_Richieste_Timbrature = true;
    timeSheetEngineCallerData.approva_Richieste_Giustificativo = true;
    timeSheetEngineCallerData.genera_Timbrature_Mancanti = true;
    timeSheetEngineCallerData.genera_Giustificativo_Assenza = true;


    const modal = await this.modalCtrl.create({
      component: TimeSheetEngineCallerComponent,
      componentProps: {
        timeSheetEngineCallerData: timeSheetEngineCallerData
      },
    });

    await modal.present();

    const { data, role } = await modal.onWillDismiss<TimeSheetEngineCallerData | null>();

    if (role === 'confirm' && data) {
      

      let request: GenericRequest<TimeSheet_CalculateInModel> = new GenericRequest<TimeSheet_CalculateInModel>(TimeSheet_CalculateInModel);
      request.data = new TimeSheet_CalculateInModel();

      request.data.timeSheet_Calculate.year = this.currYear;
      request.data.timeSheet_Calculate.month = this.currMonth + 1;
      request.data.timeSheet_Calculate.dal = data.dal;
      request.data.timeSheet_Calculate.al = data.al;

      request.data.timeSheet_Calculate.approva_Richieste_Giustificativo = data.approva_Richieste_Giustificativo;
      request.data.timeSheet_Calculate.approva_Richieste_Timbrature = data.approva_Richieste_Timbrature;
      request.data.timeSheet_Calculate.genera_Timbrature_Mancanti = data.genera_Timbrature_Mancanti;
      request.data.timeSheet_Calculate.genera_Giustificativo_Assenza = data.genera_Giustificativo_Assenza;

      request.data.timeSheet_Calculate.selectedUserId = Array.isArray(data.currSelectedUserId)
        ? data.currSelectedUserId
        : data.currSelectedUserId !== null
          ? [data.currSelectedUserId]
          : null;


      if (this.calcoloInCorso)
        return;
      this.calcoloInCorso = true;
      this.timeSheetEngineService.Calculate(request).subscribe({
        next: res => {
          if (!res?.success) {
            this.calcoloInCorso = false;
            return;
          }
          // la fine del job arriva con SignalR; se non arriva (connessione caduta) si ricarica comunque
          clearTimeout(this.attesaFineCalcolo);
          this.attesaFineCalcolo = setTimeout(() => {
            this.attesaFineCalcolo = null;
            this.calcoloInCorso = false;
            this.loadMonth();
          }, TimeSheetPowerAdminPageComponent.AttesaFineCalcoloMs);
        },
        error: () => { this.calcoloInCorso = false; }
      });
      

    }
  }


  handleButtonModificaCausaleClick = async (item: any) => {

    const modal = await this.modalCtrl.create({
      component: EditDipGGCausaliDialogComponent,
      componentProps: {
        dip_GG_Causali: item
      },
    });

    await modal.present();

    const { data, role } = await modal.onWillDismiss<Dip_GG_CausaliModel | null>();

    if (role === 'confirm' && data) {

      const request: GenericRequest<Dip_GG_CausaliPutInModel> = new GenericRequest<Dip_GG_CausaliPutInModel>(Dip_GG_CausaliPutInModel);
      request.data.dip_GG_Causali = data;
      this.dipGGCausaliService.Dip_GG_Causali_Put(request).subscribe(res => {
        this.loadMonth();
      });

    }

  }

  handleButtonCancellaCausaleClick = async (item: any) => {

    const result = await this.collectionDialogService.ConfirmCancelDialog(this.transloco.translate('attendance.pages.timeSheetPowerAdmin.confirmDeleteReasonCode'));
    if (result) {

      const request: GenericRequest<Dip_GG_Causali_DeleteInModel> = new GenericRequest<Dip_GG_Causali_DeleteInModel>(Dip_GG_Causali_DeleteInModel);
      request.data.id = item.id;
      this.dipGGCausaliService.Dip_GG_Causali_Delete(request).subscribe(res => {
        this.loadMonth();
      });

    }

  }



  handleButtonModificaTimbraturaClick = async (item: any) => {

    const modal = await this.modalCtrl.create({
      component: EditDipGGTimbraturaDialogComponent,
      componentProps: {
        dip_GG_Timbratura: item,
        idAspNetUsers: this.currUserId
      },
    });

    await modal.present();

    const { data, role } = await modal.onWillDismiss<Dip_GG_TimbraturaModel | null>();

    if (role === 'confirm' && data) {

      const request: GenericRequest<Dip_GG_TimbraturaPutInModel> = new GenericRequest<Dip_GG_TimbraturaPutInModel>(Dip_GG_TimbraturaPutInModel);
      request.data.dip_GG_Timbratura = data;
      this.dipGGTimbraturaService.Dip_GG_Timbratura_Put(request).subscribe(res => {
        this.loadMonth();
      });

    }

  }

  handleButtonCancellaTimbraturaClick = async (item: any) => {

    const result = await this.collectionDialogService.ConfirmCancelDialog(this.transloco.translate('attendance.pages.timeSheetPowerAdmin.confirmDeleteClocking'));
    if (result) {

      const request: GenericRequest<Dip_GG_Timbratura_DeleteInModel> = new GenericRequest<Dip_GG_Timbratura_DeleteInModel>(Dip_GG_Timbratura_DeleteInModel);
      request.data.id = item.id;
      this.dipGGTimbraturaService.Dip_GG_Timbratura_Delete(request).subscribe(res => {
        this.loadMonth();
      });

    }

  }



  handleButtonModificaGiustificativoClick = async (item: any) => {

    const modal = await this.modalCtrl.create({
      component: EditDipGGGiustificativiDialogComponent,
      componentProps: {
        dip_GG_Giustificativi: item,
        idAspNetUsers: this.currUserId ?? null
      },
    });

    await modal.present();

    const { data, role } = await modal.onWillDismiss<Dip_GG_GiustificativiModel | null>();

    if (role === 'confirm' && data) {

      const request: GenericRequest<Dip_GG_GiustificativiPutInModel> = new GenericRequest<Dip_GG_GiustificativiPutInModel>(Dip_GG_GiustificativiPutInModel);
      request.data.dip_GG_Giustificativi = data;
      this.dipGGGiustificativiService.Dip_GG_Giustificativi_Put(request).subscribe(res => {
        this.loadMonth();
      });

    }

  }

  handleButtonCancellaGiustificativoClick = async (item: any) => {

    const result = await this.collectionDialogService.ConfirmCancelDialog(this.transloco.translate('attendance.pages.timeSheetPowerAdmin.confirmDeleteJustification'));
    if (result) {

      const request: GenericRequest<Dip_GG_Giustificativi_DeleteInModel> = new GenericRequest<Dip_GG_Giustificativi_DeleteInModel>(Dip_GG_Giustificativi_DeleteInModel);
      request.data.id = item.id;
      this.dipGGGiustificativiService.Dip_GG_Giustificativi_Delete(request).subscribe(res => {
        this.loadMonth();
      });

    }

  }



  /*
   Richiesta approvata (o diretta), di timbratura o giustificativo e senza annullamento gia' chiesto: l'HR la puo' annullare.
   Il cartellino chiuso e' gia' escluso da actionSheetOpen; il server ricontrolla tutto (permessi, giorni, stato).
  */
  puoAnnullareApprovata(richiesta: Dip_GG_RichiestaModel | null | undefined): boolean {
    return !!richiesta
      && (richiesta.richiestaTipo === TipoRichiesta.Timbratura || richiesta.richiestaTipo === TipoRichiesta.Giustificativo)
      && (richiesta.richiestaStato === StatoRichiesta.Approvata || richiesta.richiestaStato === StatoRichiesta.Diretta)
      && richiesta.revocaStato == null;
  }

  private buttonsRichiesta(richiesta: Dip_GG_RichiestaModel | null | undefined) {
    return this.puoAnnullareApprovata(richiesta) ? this.actionSheetButtonsRequestApprovata : this.actionSheetButtonsRequest;
  }

  private async annullaRichiestaApprovata(): Promise<void> {
    const obj = this.actionSheetOpenSelectObj as Dip_GG_GiustificativiModel | Dip_GG_TimbraturaModel;
    const idRichiesta = (obj as any)?.idDip_GG_Richiesta as number | null | undefined;
    if (idRichiesta == null)
      return;

    const modal = await this.modalCtrl.create({
      component: AnnullaRichiestaDialogComponent,
      componentProps: {
        descrizione: this.actionSheetHeader
      },
    });
    await modal.present();

    const { data, role } = await modal.onWillDismiss<AnnullaRichiestaDialogModel | null>();
    if (role !== 'confirm' || !data)
      return;

    const request: GenericRequest<Dip_GG_Richiesta_AnnullaApprovata_InModel> = new GenericRequest<Dip_GG_Richiesta_AnnullaApprovata_InModel>(Dip_GG_Richiesta_AnnullaApprovata_InModel);
    request.data.idDip_GG_Richiesta = idRichiesta;
    request.data.nota = data.nota?.trim() ? data.nota.trim() : null;
    // a esito ottenuto (anche con errore) si rilegge il mese: il server e' la fonte dello stato
    this.dipGGRichiestaService.AnnullaApprovata(request).subscribe({
      next: () => this.loadMonth(),
      error: () => this.loadMonth()
    });
  }

  CanOpenMenuActionTimbratura(record: Dip_GG_TimbraturaModel): boolean {

    let retval = this.timeSheetService.Dip_GG_Richiesta_Admin_Can_Approve(this.get_Dip_GG_Richiesta(record.idDip_GG_Richiesta)) ||
                 this.timeSheetService.Dip_GG_Richiesta_Admin_Can_Reject(this.get_Dip_GG_Richiesta(record.idDip_GG_Richiesta)) ||
                 this.puoAnnullareApprovata(this.get_Dip_GG_Richiesta(record.idDip_GG_Richiesta)) ||
                 record.idDip_GG_Richiesta == null;

    return retval;
    

  }

  CanOpenMenuActionGiustificativi(just: Dip_GG_GiustificativiModel): boolean {

    let retval = this.timeSheetService.Dip_GG_Richiesta_Admin_Can_Approve(this.get_Dip_GG_Richiesta(just.idDip_GG_Richiesta)) ||
                 this.timeSheetService.Dip_GG_Richiesta_Admin_Can_Reject(this.get_Dip_GG_Richiesta(just.idDip_GG_Richiesta)) ||
                 this.puoAnnullareApprovata(this.get_Dip_GG_Richiesta(just.idDip_GG_Richiesta)) ||
                 just.idDip_GG_Richiesta == null;;

    return retval;


  }

  

}

enum actionSheet_Action {

  richieste_PREFIX = "richieste",
  approva = "approva",
  rifiuta = "rifiuta",
  annullarichiesta = "annullarichiesta",


  Causali_PREFIX = "causali",
  modificacausale = "modificacausale",
  cancellacausale = "cancellacausale",
  aggiungicausale = "aggiungicausale",


  Timbrature_PREFIX = "timbrature",
  modificatimbratura = "modificatimbratura",
  cancellatimbratura = "cancellatimbratura",
  aggiungitimbratura = "aggiungitimbratura",

  Giustificativi_PREFIX = "giustificativi",
  modificagiustificativi = "modificagiustificativi",
  cancellagiustificativi = "cancellagiustificativi",
  aggiungigiustificativi = "aggiungigiustificativi",

  Calcola_Day_PREFIX = "Calcola_Day",  // definisce il gruppo
  Calcola_Day_X = "Calcola_Day_X",
  Calcola_Day_From = "Calcola_Day_From",
  Calcola_Day_To = "Calcola_Day_To",
  Calcola_Day_All = "Calcola_Day_All",
  Day_Add_Causale = "Day_Add_Causale",
  Day_Add_Timbratura = "Day_Add_Timbratura",
  Day_Add_Giustificativo = "Day_Add_Giustificativo",

}
