import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { ButtonItem, UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { ModalController, NavController } from '@ionic/angular';
import { AbstractControl, FormArray, FormBuilder, FormGroup, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { Observable, of } from 'rxjs';
import { map, catchError } from 'rxjs/operators';
import { Par_ProfiloOrarioModel, Par_ProfiloOrario_GetInModel, Par_ProfiloOrario_PutInModel, StraoTipoConteggio, TimeRoundInterval, TipoProfilo } from '../../../ClientServer-Service/GestionePresenze/Par_ProfiloOrario/Models/par-profilo-orario-model';
import { ParProfiloOrarioService } from '../../../ClientServer-Service/GestionePresenze/Par_ProfiloOrario/par-profilo-orario.service';
import { RefresherService } from '../../../Utility/GestionePresenze/refresher.service';
import { Par_ProfiloOrarioGG_Arrange_NumDay_InModel, Par_ProfiloOrarioGGModel } from '../../../ClientServer-Service/GestionePresenze/Par_ProfiloOrarioGG/Models/par-profilo-orario-gg-model';
import { CollectionDialogService } from '../../../shared/components/infrastructure/generic-dialog/collection-dialog.service';
import { EditParProfiloOrarioDettaglioOrarioDialogComponent } from '../../../shared/components/GestionePresenze/edit-par-profilo-orario-dettaglio-orario-dialog/edit-par-profilo-orario-dettaglio-orario-dialog.component';
import { Par_OrarioIntervalloHHModel } from '../../../ClientServer-Service/GestionePresenze/Par_OrarioIntervalloHH/Models/par-orario-intervallo-hh-model';
import { OrarioTimbratureTipo, Par_OrarioModel } from '../../../ClientServer-Service/GestionePresenze/Par_Orario/Models/par-orario-model';
import { SharedParameterGestionePresenzeService, ParTable } from '../../../shared/shared-parameter-gestione-presenze.service';
import { ParProfiloOrarioGGService } from '../../../ClientServer-Service/GestionePresenze/Par_ProfiloOrarioGG/par-profilo-orario-gg.service';
import { Par_CausaliModel, TipoValore } from '../../../ClientServer-Service/GestionePresenze/Par_Causali/Models/par-causali-model';
import { Par_GiustificativiModel } from '../../../ClientServer-Service/GestionePresenze/Par_Giustificativi/Models/par-giustificativi-model';
import { TranslocoService } from '@jsverse/transloco';
import { ParametroNavigazione, perDescrizione } from '../../../Utility/GestionePresenze/parametro-navigazione';
import { SeletionParProfiloOrarioDialogComponent, SeletionParProfiloOrarioDialogResult } from '../../../shared/components/GestionePresenze/seletion-par-profilo-orario-dialog/seletion-par-profilo-orario-dialog.component';

@Component({
  selector: 'app-profilo-orario-edit-page',
  templateUrl: './profilo-orario-edit-page.component.html',
  styleUrls: ['./profilo-orario-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class ProfiloOrarioEditPageComponent extends BasePageConfirmCancelComponent<Par_ProfiloOrarioModel> implements OnInit {

  public currSection: string = "sez1";
  public par_OrarioModelList: Par_OrarioModel[] = [];
  public par_CausaliModelList: Par_CausaliModel[] = [];
  public par_GiustificativiModelList: Par_GiustificativiModel[] = [];
  public par_ProfiloOrarioGG: Par_ProfiloOrarioGGModel[];
  public par_OrarioIntervalloHH: Par_OrarioIntervalloHHModel[];
  public btnEdit: ButtonItem;
  public btnDelete: ButtonItem;
  public btnAdd: ButtonItem;
  public TMP_counter: number = 0;
  public tipoProfiloEnum = TipoProfilo;
  public straoTipoConteggioEnum = StraoTipoConteggio;
  public timeRoundIntervalEnum = TimeRoundInterval;

  /** Causali delle ore in piu' (scheda Straordinario): quelle non obbligatorie ricadono sulla causale base. etichetta = chiave di traduzione */
  public causaliEccedenze: { campo: string, etichetta: string, obbligatoria: boolean }[] = [
    { campo: 'idCausale_Lavoro_Strao',         etichetta: 'attendance.pages.profiloOrarioEdit.causaleStrao',          obbligatoria: true },
    { campo: 'idCausale_Lavoro_StraoNott',     etichetta: 'attendance.pages.profiloOrarioEdit.causaleStraoNott',          obbligatoria: false },
    { campo: 'idCausale_Lavoro_StraoFest',     etichetta: 'attendance.pages.profiloOrarioEdit.causaleStraoFest',           obbligatoria: false },
    { campo: 'idCausale_Lavoro_StraoFestNott', etichetta: 'attendance.pages.profiloOrarioEdit.causaleStraoFestNott',  obbligatoria: false },
    { campo: 'idCausale_Lavoro_Suppl',         etichetta: 'attendance.pages.profiloOrarioEdit.causaleSuppl', obbligatoria: true },
    { campo: 'idCausale_Lavoro_SupplEcc',      etichetta: 'attendance.pages.profiloOrarioEdit.causaleSupplEcc',   obbligatoria: false },
    { campo: 'idCausale_Lavoro_EccOrd',        etichetta: 'attendance.pages.profiloOrarioEdit.causaleEccOrd', obbligatoria: false },
    { campo: 'idCausale_BancaOre',             etichetta: 'attendance.pages.profiloOrarioEdit.causaleBancaOre',             obbligatoria: false },
  ];
  public orarioTimbratureTipoEnum = OrarioTimbratureTipo;

  /** navigazione tra i profili orario (stesso ordine della lista: per descrizione) */
  public readonly nav: ParametroNavigazione;

  constructor(protected override navCtrl: NavController,
              protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              private parProfiloOrarioService: ParProfiloOrarioService,
              private parProfiloOrarioGGService: ParProfiloOrarioGGService,
              private collectionDialogService: CollectionDialogService,
              private refresherService: RefresherService,
              private modalCtrl: ModalController,
              public sharedParameterGestionePresenzeService: SharedParameterGestionePresenzeService,
              private transloco: TranslocoService
  ) {
    super(navCtrl, userInterfaceService, fb);
    this.btnEdit = this.userInterfaceService.Btn_Modifica;
    this.btnEdit.event = this.handleButtonEditClick;

    this.btnDelete = userInterfaceService.Btn_Cancella;
    this.btnDelete.event = this.handleButtonDeleteClick;

    this.btnAdd = userInterfaceService.Btn_Aggiungi;
    this.btnAdd.event = this.handleButtonAddClick;

    this.nav = new ParametroNavigazione({
      modalCtrl, transloco,
      loadItems: () => of([...(this.sharedParameterGestionePresenzeService.Par_ProfiloOrario ?? [])].sort(perDescrizione)
        .map(p => ({ id: p.id, descrizione: p.descrizione, dettaglio: p.codice }))),
      form: () => this._editForm, model: () => this._editModel,
      // i giorni del ciclo si modificano fuori dal form (dialog e aggiunta/rimozione giorni)
      extraState: () => this.par_ProfiloOrarioGG,
      save: () => this.ButtonConfirmClickEv({}),
      reload: () => this.ionViewWillEnter(),
      // dialog gia' esistente per i profili orario
      pick: async () => {
        const modal = await this.modalCtrl.create({ component: SeletionParProfiloOrarioDialogComponent });
        await modal.present();
        const { data, role } = await modal.onWillDismiss<SeletionParProfiloOrarioDialogResult>();
        return role === 'confirm' && data?.id ? data.id : null;
      }
    });
  }

  override ionViewWillEnter() {
    this.nav.enter();
    super.ionViewWillEnter();
  }

  override AfterSave(saved: boolean): void {
    if (!this.nav.handleAfterSave(saved))
      super.AfterSave(saved);
  }

  get Title(): string {     return this.transloco.translate('attendance.pages.profiloOrarioEdit.title'); }
  get EditForm(): FormGroup {
    return this.fb.group({
      codice: [null, [Validators.required, Validators.maxLength(10)]],
      descrizione: [null, [Validators.required, Validators.maxLength(50)]],
      numGiorniCiclo: [0, [Validators.required, Validators.min(1)]],
      tipoProfilo: [0, [Validators.required ]],
      idPar_Orario_Festivo: [0, [Validators.required]],

      // straordinario / lavoro supplementare
      eccedenzeAttive: [true],
      tipoConteggio: [0, [Validators.required]],
      straoSogliaHHFullTime: [null],
      sogliaSettimanaleFT: [40, [Validators.required, Validators.min(0), Validators.max(168)]],
      supplLimitePerc: [25, [Validators.required, Validators.min(0), Validators.max(100)]],
      eccArrotondamento: [TimeRoundInterval.Min15, [Validators.required]],
      eccFranchigiaMin: [0, [Validators.required, Validators.min(0)]],
      assenzeContanoSoglia: [false],
      straoSoloAutorizzato: [false],
      domenicaFestiva: [true],
      notturnoDalle: ['22:00:00', [Validators.required]],
      notturnoAlle: ['06:00:00', [Validators.required]],

      idCausale_Lavoro_Strao: [0, [Validators.required]],
      idCausale_Lavoro_StraoNott: [null],
      idCausale_Lavoro_StraoFest: [null],
      idCausale_Lavoro_StraoFestNott: [null],
      idCausale_Lavoro_Suppl: [0, [Validators.required]],
      idCausale_Lavoro_SupplEcc: [null],
      idCausale_Lavoro_EccOrd: [null],
      idCausale_BancaOre: [null],
      idGiustificativo_Assenza_Ingiust: [0, [Validators.required]],

      
      
    });
  }

  LoadData = (): Observable<Par_ProfiloOrarioModel | null> => {
    const state = history.state;

    this.par_OrarioModelList = this.sharedParameterGestionePresenzeService.Par_Orario;
    // ricevono ore: solo causali e giustificativi a ore (il server lo ricontrolla)
    this.par_CausaliModelList = (this.sharedParameterGestionePresenzeService.Par_Causali ?? []).filter(c => (c.tipo ?? TipoValore.Orario) === TipoValore.Orario);
    this.par_GiustificativiModelList = (this.sharedParameterGestionePresenzeService.Par_Giustificativi ?? []).filter(g => (g.tipo ?? TipoValore.Orario) === TipoValore.Orario);
    

    this.par_OrarioIntervalloHH = this.sharedParameterGestionePresenzeService.Par_OrarioIntervalloHH;

    if (state) {
        // duplicazione (dalla lista): si legge il profilo scelto e lo si salva come profilo nuovo
        const duplicaDa: number | undefined = state.duplicaDa;
        let request = new GenericRequest<Par_ProfiloOrario_GetInModel>(Par_ProfiloOrario_GetInModel);
        request.data.id = duplicaDa || state.id;

        return this.parProfiloOrarioService.Par_ProfiloOrarioGet(request).pipe(
          map((res) => {
            this.par_ProfiloOrarioGG = res.data.par_ProfiloOrarioGG;
            if (duplicaDa)
              return this.copiaProfilo(res.data.par_ProfiloOrario);
            return res.data.par_ProfiloOrario;
          }),
          catchError((error) => {
            console.error('Errore durante il caricamento dei dati:', error);
            return of(null);
          }),
          this.nav.afterLoad()
        );
    }
    else {
      return null;
    }


  };

  /**
   * Copia da salvare come profilo nuovo: id 0, codice da scegliere, descrizione "... (copia)".
   * I giorni hanno id negativi: il server li crea per il nuovo profilo (con l'id originale
   * aggiornerebbe quelli del profilo copiato).
   */
  private copiaProfilo(originale: Par_ProfiloOrarioModel): Par_ProfiloOrarioModel {
    const copia: Par_ProfiloOrarioModel = { ...originale, id: 0, codice: '' };
    copia.descrizione = this.transloco.translate('attendance.pages.profiloOrarioEdit.copiaDi', { descrizione: originale.descrizione ?? '' }).substring(0, 50);
    this.par_ProfiloOrarioGG = this.par_ProfiloOrarioGG.map((gg, i) => ({ ...gg, id: -(i + 1), idPar_ProfiloOrario: 0 }));
    return copia;
  }

  SaveData = (editModel: Par_ProfiloOrarioModel): Observable<boolean> => {

    let request: GenericRequest<Par_ProfiloOrario_PutInModel> =
    new GenericRequest<Par_ProfiloOrario_PutInModel>(Par_ProfiloOrario_PutInModel);
    request.data.par_ProfiloOrario = editModel;

    request.data.par_ProfiloOrarioGG = this.par_ProfiloOrarioGG;

    return this.parProfiloOrarioService.Par_ProfiloOrarioPut(request).pipe(
      map(() => {
        this.refresherService.SharedParameterGestionePresenze_triggerRefresh(ParTable.Par_ProfiloOrario); 
        return true;
      }),
      catchError((error) => {
        console.error('Errore durante il salvataggio:', error);
        return [false];
      })
    );
  };

  segmentChanged(event: any) {
    console.log('Segment cambiato:', event.detail.value);
    this.currSection = event.detail.value;
  }

  getDayMock(): any {

    let v= Array(this._editForm.get('numGiorniCiclo')?.value).fill(0);

    return v;
    

  }

  getDays(): number {

    if (this._editForm.get('tipoProfilo')?.value == 0) {
      return 7;
    }
    else {
      return 15;
    }
    

  }

  /**
   * 
   * @param newValue determina il numero di giorni del profilo
   * @param numGiorno_Incrementa , indica il numero di giorno sul quale agire, se positico aginge una riga, se negativo la cancella
   */
  public daysArrange(newValue: number, numGiorno_Incrementa: number): void {

    let request = new GenericRequest<Par_ProfiloOrarioGG_Arrange_NumDay_InModel>(Par_ProfiloOrarioGG_Arrange_NumDay_InModel);
    request.data.id = this._editModel.id;
    request.data.numGiorniCiclo = newValue;
    request.data.par_ProfiloOrarioGG = this.par_ProfiloOrarioGG;

    if (numGiorno_Incrementa != 0) {
      request.data.numGiorno_Incrementa = numGiorno_Incrementa
    }

    this.parProfiloOrarioGGService.Par_ProfiloOrarioGG_Arrange_NumDay(request).pipe(
      map((res) => {
        this.par_ProfiloOrarioGG = res.data.par_ProfiloOrarioGG;
      }),
      catchError((error) => {
        console.error('Errore durante il caricamento dei dati:', error);
        return of(null);
      })
    ).subscribe();

  }

  public onDayRangeChange(event: any): void {

    const newValue = event.detail.value;
    this.daysArrange(newValue, 0)

  }

  /**
   * Serve per fornire le righe per la descrizione degli intervalli orari dell'orario selezionato nel giorno
   * @param idPar_Orario 
   * @returns
   */
  public get_par_OrarioIntervalloHH(idPar_Orario: number): Par_OrarioIntervalloHHModel[] {

    return  this.par_OrarioIntervalloHH.filter(x => x.idPar_Orario == idPar_Orario).sort(x => x.numCoppia);

  }

  public get_par_Orario(idPar_Orario: number): Par_OrarioModel | undefined {
    return this.par_OrarioModelList.find(o => o.id === idPar_Orario);
  }

  /**
   * Ottiene le righe di par_ProfiloOrarioGG per il giorno selezionato
   * @param day
   * @returns
   */
  public get_par_ProfiloOrarioGG_4Day(day: number): Par_ProfiloOrarioGGModel[] {
    if (!this.par_ProfiloOrarioGG) {
      return [];
    }
    let retVal =  this.par_ProfiloOrarioGG.filter(g => g.numGiorno === day)
                                          .sort((a, b) => a.zOrder - b.zOrder);

    return retVal;
  }

  handleButtonEditClick = (par_ProfiloOrarioGG: Par_ProfiloOrarioGGModel) => {
    this.EdiProfiloOrarioDettDialog_Open(par_ProfiloOrarioGG);
  }

  handleButtonAddClick = (giorno: any) => {
    this.daysArrange(this._editForm.get('numGiorniCiclo')?.value, giorno)
  }
  
  handleButtonDeleteClick = async (giorno: any) => {
    const result = await this.collectionDialogService.ConfirmCancelDialog(this.transloco.translate('attendance.pages.profiloOrarioEdit.confirmDeleteOrario'));
    if (result) {
      this.daysArrange(this._editForm.get('numGiorniCiclo')?.value, (giorno * -1) )
    }
  }

  async EdiProfiloOrarioDettDialog_Open(par_ProfiloOrarioGG: Par_ProfiloOrarioGGModel) {

  
    const modal = await this.modalCtrl.create({
      component: EditParProfiloOrarioDettaglioOrarioDialogComponent,
      componentProps: {
          par_ProfiloOrarioGG: par_ProfiloOrarioGG
      },
    });

    await modal.present();

    const { data, role } = await modal.onWillDismiss<Par_ProfiloOrarioGGModel | null>();

    if (role === 'confirm' && data) {

      const index = this.par_ProfiloOrarioGG.findIndex(p => p.id === data.id);

      if (index > -1) {
        this.par_ProfiloOrarioGG[index] = data;
      } else {
        this.par_ProfiloOrarioGG.push(data);
      }

    }
  }

  public onTipoProfiloChange(event: any): void {

    if (this._editForm.get('tipoProfilo')?.value == 0) {

      this._editForm.patchValue({
        numGiorniCiclo: 7
      });

      this.daysArrange(7,0);

    }

  }
  

}


const matchData: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  //const password = control.get('pw')?.value;
  //const confirmPassword = control.get('confirmPassword')?.value;

  //return password === confirmPassword ? null : { notMatching: true };

  return null;
};


