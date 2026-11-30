import { Component, ChangeDetectionStrategy } from '@angular/core';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { ButtonItem, UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { ModalController, NavController, ToastController } from '@ionic/angular';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { Observable } from 'rxjs/internal/Observable';
import { map, catchError, of, firstValueFrom } from 'rxjs';
import { StringHelperService } from '../../../Utility/infrastructure/string-helper.service';
import { Az_CommessaGetInModel, Az_CommessaGetOutModel, Az_CommessaPutInModel } from '../../../ClientServer-Service/GestionePresenze/Az_Commessa/Models/az-commessa-model';
import { RefresherService } from '../../../Utility/GestionePresenze/refresher.service';
import { Az_ClienteModel, clienteSelezionabile } from '../../../ClientServer-Service/Infrastructure/Az_Cliente/Models/az-cliente-model';
import { SharedParameterGestionePresenzeService, ParTable } from '../../../shared/shared-parameter-gestione-presenze.service';
import { AzCommessaService } from '../../../ClientServer-Service/GestionePresenze/Az_Commessa/az-commessa.service';
import { CheckObjOn_Id_Number, CheckObjOn_Id_Text } from '../../../ClientServer-Service/ModelsBase/check-obj';
import { Az_SediRepartoModel } from '../../../ClientServer-Service/GestionePresenze/Az_SediReparto/Models/az-sedi-reparto-model';
import { Par_AttivitaModel } from '../../../ClientServer-Service/GestionePresenze/Par_Attivita/Models/par-attivita-model';
import { FabMenuService, FabMenuItem } from '../../../Utility/infrastructure/fab-menu.service';
import { SeletionSediRepartoDialogComponent, SeletionSediRepartoDialogResult } from '../../../shared/components/GestionePresenze/seletion-sedi-reparto-dialog/seletion-sedi-reparto-dialog.component';
import { SeletionSediRepartoUserDialogComponent, SeletionSediRepartoUserDialogResult } from '../../../shared/components/GestionePresenze/seletion-sedi-reparto-user-dialog/seletion-sedi-reparto-user-dialog.component';
import { SeletionParAttivitaDialogComponent, SeletionParAttivitaDialogResult } from '../../../shared/components/GestionePresenze/seletion-par-attivita-dialog/seletion-par-attivita-dialog.component';
import { Az_SubCommessaUser4EditModel } from '../../../ClientServer-Service/GestionePresenze/Az_SubCommessaUser/Models/az-subcommessa-user-model';
import { Az_SubCommessaAttivita4EditModel } from '../../../ClientServer-Service/GestionePresenze/Az_SubCommessaAttivita/Models/az-subcommessa-attivita-model';
import { Az_SubCommessaSediRepartoModel4EditModel } from '../../../ClientServer-Service/GestionePresenze/Az_SubCommessaSediReparto/Models/az-subcommessa-sedi-reparto-model';
import { CollectionDialogService } from '../../../shared/components/infrastructure/generic-dialog/collection-dialog.service';
import { AzSubCommessaService } from '../../../ClientServer-Service/GestionePresenze/Az_SubCommessa/az-subcommessa.service';
import { Az_SubCommessa_GetCompatibili_InModel, Az_SubCommessa_GetCompatibili_OutModel } from '../../../ClientServer-Service/GestionePresenze/Az_SubCommessa/Models/az-subcommessa-model';
import { TranslocoService } from '@jsverse/transloco';
import { ParametroNavigazione, perDescrizione } from '../../../Utility/GestionePresenze/parametro-navigazione';

@Component({
  selector: 'app-commessa-edit-page',
  templateUrl: './commessa-edit-page.component.html',
  styleUrls: ['./commessa-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class CommessaEditPageComponent extends BasePageConfirmCancelComponent<Az_CommessaGetOutModel> {

  /** navigazione tra le commesse (stesso ordine della lista: per descrizione) */
  public readonly nav: ParametroNavigazione;

  public override _editForm: FormGroup;
  public _az_ClienteModelList: Az_ClienteModel[] = [];

  // clienti proponibili: attivi e non solo fornitori, piu' quello gia' assegnato alla commessa
  public get clientiSelezionabili(): Az_ClienteModel[] {
    const attuale = this._editForm?.get('az_Commessa.idAz_Cliente')?.value;
    return (this._az_ClienteModelList ?? []).filter(x => clienteSelezionabile(x) || x.id === attuale);
  }
  public _az_SediRepartoList: Az_SediRepartoModel[] = [];
  public _par_Attivita: Par_AttivitaModel[] = [];

  public searchText!: string;
  public currSection: string = "sez_1";
  public currSection_sub: string = "sez_1_sub_4";
  public idxCurrCommessa: number = -1;

  public btnDeleteReparto: ButtonItem;
  public btnDeleteUser: ButtonItem;
  public btnDeleteAttivita: ButtonItem;

  //date x il backend
  public formattedStartDate: string | null = null;
  public formattedEndDate: string | null = null;

  // --- MODIFICA: Tipizzate come string | null e inizializzate a null per evitare l'errore di parsing di ion-datetime ---
  public startDate: string | null = null;
  public endDate: string | null = null;

  constructor(protected override navCtrl: NavController,
    protected override userInterfaceService: UserInterfaceService,
    private sharedParameterGestionePresenzeService: SharedParameterGestionePresenzeService,
    protected override fb: FormBuilder,
    public fabMenuService: FabMenuService,
    private stringHelperService: StringHelperService,
    private azCommessaService: AzCommessaService,
    private refresherService: RefresherService,
    private modalCtrl: ModalController,
    private azSubCommessaService: AzSubCommessaService,
    private toastCtrl: ToastController,
    private collectionDialogService: CollectionDialogService,
    private transloco: TranslocoService) {
    super(navCtrl, userInterfaceService, fb);

    this.btnDeleteReparto = userInterfaceService.Btn_Cancella;
    this.btnDeleteReparto.event = this.Az_SediReparto_HandleButtonDelete;

    this.btnDeleteUser = userInterfaceService.Btn_Cancella;
    this.btnDeleteUser.event = this.Az_SubCommessaUser_HandleButtonDelete;

    this.btnDeleteAttivita = userInterfaceService.Btn_Cancella;
    this.btnDeleteAttivita.event = this.Az_SubCommessaAttivita_HandleButtonDelete;

    this._editForm = this.fb.group({
      tmp_az_SubCommessa: [null, []],
      //SUB FORM PER OGGETTi DI OGGETTI
      az_Commessa: this.fb.group({
        descrizione: [null, [Validators.required, Validators.maxLength(50)]],
        idAz_Cliente: [null, [Validators.required]],
      })
    });

    // sub commesse, attivita', reparti e utenti si modificano nel modello (i dialog non salvano sul server: si salva con la
    // commessa), quindi il modello nella fotografia le vede; la sub commessa selezionata (tmp_az_SubCommessa) e' solo una
    // selezione e non conta come modifica
    this.nav = new ParametroNavigazione({
      modalCtrl, transloco,
      titolo: 'attendance.components.parametroSelectorModal.titoli.commessa',
      loadItems: () => of([...(this.sharedParameterGestionePresenzeService.Az_Commessa ?? [])].sort(perDescrizione)
        .map(c => ({ id: c.id, descrizione: c.descrizione }))),
      form: () => this._editForm, model: () => this._editModel,
      formValue: () => this._editForm.get('az_Commessa')?.getRawValue(),
      save: () => this.ButtonConfirmClickEv({}),
      reload: () => this.ionViewWillEnter(),
      // la sub commessa selezionata e i compatibili appartengono alla commessa aperta; le schede restano quelle in cui si e'
      resetOnNavigate: () => { this.idxCurrCommessa = -1; this.compatibili = null; },
      onLoaded: () => this.setfabMenuService()
    });
  }

  override AfterSave(saved: boolean): void {
    if (!this.nav.handleAfterSave(saved))
      super.AfterSave(saved);
  }

  override get EditForm(): FormGroup {
    return this._editForm;
  }

  override ionViewWillEnter() {
    this.nav.enter();
    super.ionViewWillEnter();
    this._az_ClienteModelList = this.sharedParameterGestionePresenzeService.Az_Cliente;
    this._az_SediRepartoList = this.sharedParameterGestionePresenzeService.Az_SediReparto;
    this._par_Attivita = this.sharedParameterGestionePresenzeService.Par_Attivita;
    this.setfabMenuService();
  }

  ionViewWillLeave() {
    this.fabMenuService.fabMenuItem = [];
  }

  get Title(): string { return this.transloco.translate('attendance.pages.commessaEdit.title'); }

  LoadData = (): Observable<Az_CommessaGetOutModel | null> => {
    const state = history.state;
    if (state && state.id) {
      let request: GenericRequest<Az_CommessaGetInModel> = new GenericRequest<Az_CommessaGetInModel>(Az_CommessaGetInModel);
      request.data.id = state.id;
      return this.azCommessaService.Az_CommessaGet(request).pipe(
        map((res) => {
          if (res.data.az_SubCommessa.length > 0) {
            res.data.tmp_az_SubCommessa = res.data.az_SubCommessa[0].id;
            this.idxCurrCommessa = 0;

            this._editModel = res.data;

            this.setSubCommessaDates(this.idxCurrCommessa);
            this.Load_Compatibili();
          } else {
            this.idxCurrCommessa = -1;
            // --- MODIFICA: Assegna null invece di stringa vuota
            this.startDate = null;
            this.endDate = null;
            this.formattedStartDate = null;
            this.formattedEndDate = null;
          }
          return res.data;
        }),
        catchError((error) => {
          console.error('Errore durante la chiamata API:', error);
          return of(null);
        }),
        this.nav.afterLoad()
      );
    } else {
      return new Observable<Az_CommessaGetOutModel | null>((subscriber) => {
        subscriber.next(new Az_CommessaGetOutModel());
        subscriber.complete();
      });
    }
  };

  public SaveData(editModel: Az_CommessaGetOutModel): Observable<boolean> {
    let request: GenericRequest<Az_CommessaPutInModel> = new GenericRequest<Az_CommessaPutInModel>(Az_CommessaPutInModel);
    request.data.az_Commessa = editModel.az_Commessa;
    request.data.az_SubCommessa = editModel.az_SubCommessa;
    return this.azCommessaService.Az_CommessaPut(request).pipe(
      map(() => {
        this.refresherService.SharedParameterGestionePresenze_triggerRefresh(ParTable.Az_Commessa);
        return true;
      }),
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return [false];
      })
    );
  }

  updateStartDate(event: any) {
    const selectedISODate = event.detail.value;
    if (!selectedISODate) return;

    this.startDate = selectedISODate; // Mantiene il formato ISO per il controllo
    const selectedDate = new Date(selectedISODate);
    this.formattedStartDate = this.stringHelperService.Date_To_S_ddmmyyyy(selectedDate);

    if (this.idxCurrCommessa !== -1) {
      this._editModel.az_SubCommessa[this.idxCurrCommessa].data = this.formattedStartDate;
    }
    if (!this.endDate || this.compareDates(this.formattedStartDate, this.formattedEndDate) > 0) {
      this.endDate = this.startDate;
      this.formattedEndDate = this.formattedStartDate;
      if (this.idxCurrCommessa !== -1) {
        this._editModel.az_SubCommessa[this.idxCurrCommessa].dataA = this.formattedEndDate;
      }
    }
  }

  updateEndDate(event: any) {
    const selectedISODate = event.detail.value;
    if (!selectedISODate) return;

    this.endDate = selectedISODate; // Mantiene il formato ISO per il controllo
    const selectedDate = new Date(selectedISODate);
    this.formattedEndDate = this.stringHelperService.Date_To_S_ddmmyyyy(selectedDate);

    if (this.idxCurrCommessa !== -1) {
      this._editModel.az_SubCommessa[this.idxCurrCommessa].dataA = this.formattedEndDate;
    }
    if (!this.startDate || this.compareDates(this.formattedEndDate, this.formattedStartDate) < 0) {
      this.startDate = this.endDate;
      this.formattedStartDate = this.formattedEndDate;
      if (this.idxCurrCommessa !== -1) {
        this._editModel.az_SubCommessa[this.idxCurrCommessa].data = this.formattedStartDate;
      }
    }
  }

  compareDates(date1: string, date2: string): number {
    // Aggiunto un controllo per date nulle o non valide
    if (!date1 || !date2) return 0;
    const [day1, month1, year1] = date1.split('/').map(Number);
    const [day2, month2, year2] = date2.split('/').map(Number);

    const d1 = new Date(year1, month1 - 1, day1);
    const d2 = new Date(year2, month2 - 1, day2);

    return d1 < d2 ? -1 : d1 > d2 ? 1 : 0;
  }

  onSubCommessaChange(event: any) {
    const selectedId = event.detail.value;
    this.idxCurrCommessa = this._editModel.az_SubCommessa.findIndex(x => x.id === selectedId);
    this.setSubCommessaDates(this.idxCurrCommessa);
    this.Load_Compatibili();
    this.setfabMenuService();
  }

  

  updateSubCommessaDescrizione(event: any) {
    const value = (event.target as HTMLInputElement).value;
    if (this.idxCurrCommessa !== -1) {
      this._editModel.az_SubCommessa[this.idxCurrCommessa].descrizione = value;
      const ctrl = this._editForm.get('tmp_az_SubCommessa');
      if (ctrl) {
        const currentId = this._editModel.az_SubCommessa[this.idxCurrCommessa].id;
        // Forza il cambio valore per triggerare il change detection
        ctrl.setValue(null, { emitEvent: false });
        ctrl.setValue(currentId, { emitEvent: true });
      }
    }
  }

  setSubCommessaDates(idx: number) {
    if (idx === -1 || !this._editModel?.az_SubCommessa?.[idx]) {
      // --- MODIFICA: Assegna null invece di stringa vuota
      this.startDate = null;
      this.endDate = null;
      this.formattedStartDate = null;
      this.formattedEndDate = null;
      return;
    }
    const sub = this._editModel.az_SubCommessa[idx];
    // Assicurarsi che la funzione di conversione restituisca null se la data in input è nulla o vuota
    this.startDate = this.stringHelperService.DateString_ddMMyyyy_To_ISOString(sub.data);
    this.endDate = this.stringHelperService.DateString_ddMMyyyy_To_ISOString(sub.dataA);
    this.formattedStartDate = sub.data || null;
    this.formattedEndDate = sub.dataA || null;
  }

  segmentChanged(event: any) {
    this.currSection = event.detail.value;
    this.setfabMenuService();
  }

  segmentChanged_sub(event: any) {
    this.currSection_sub = event.detail.value;
    this.setfabMenuService();
  }

  setfabMenuService() {
    this.fabMenuService.fabMenuItem = [];

    switch (this.currSection) {
      

      case 'sez_1':
        break;
      case 'sez_2':
        switch (this.currSection_sub) {

          case 'sez_1_sub_4':
            this.fabMenuService.fabMenuItem = [
              new FabMenuItem('xxx', 'add-circle-outline', () => {
                this.Az_SubCommessaAdd();
              }),
            ];
            

            if (this.idxCurrCommessa !== -1) {
              if (!this._editModel.az_SubCommessa[this.idxCurrCommessa].default) {
                this.fabMenuService.fabMenuItem.push(
                  new FabMenuItem('xxx', 'remove-circle-outline', () => {
                    this.Az_SubCommessaDelete();
                  }),
                );
              }
            }


            break;


          // attività: serve una sub commessa selezionata
          case 'sez_1_sub_1':
            if (this.idxCurrCommessa !== -1) {
              this.fabMenuService.fabMenuItem = [
                new FabMenuItem('xxx', 'add-circle-outline', () => {
                  this.Az_SubCommessaAttivita_DialogOpen();
                }),
              ];
            }
            break;
          // reparti e utenti: servono attività collegate, i compatibili dipendono da quelle
          case 'sez_1_sub_2':
            if (this.idxCurrCommessa !== -1 && this.getIdPar_Attivita_Collegate().length > 0) {
              this.fabMenuService.fabMenuItem = [
                new FabMenuItem('xxx', 'add-circle-outline', () => {
                  this.Az_SediReparto_DialogOpen();
                }),
              ];
            }
            break;
          case 'sez_1_sub_3':
            if (this.idxCurrCommessa !== -1 && this.getIdPar_Attivita_Collegate().length > 0) {
              this.fabMenuService.fabMenuItem = [
                new FabMenuItem('xxx', 'add-circle-outline', () => {
                  this.Az_SubCommessaUser_DialogOpen();
                }),
              ];
            }
            break;
        }
        break;
    }
  }

  async Az_SubCommessaAdd() {

    const result = await this.collectionDialogService.ConfirmCancelDialog(this.transloco.translate('attendance.pages.commessaEdit.confirmAddSubCommessa'));

    if (result) {

      // Crea un nuovo id temporaneo negativo (per evitare collisioni con quelli del backend)
      const minId = Math.min(0, ...this._editModel.az_SubCommessa.map(x => x.id || 0));
      const newId = minId - 1;


      const now = new Date();


      // Crea la nuova subcommessa con valori di default
      const nuovaSub: any = {
        id: newId,
        descrizione: this.transloco.translate('attendance.pages.commessaEdit.nuovaSubCommessa'),
        data: this.stringHelperService.Date_To_S_ddmmyyyy(now),
        dataA: this.stringHelperService.Date_To_S_ddmmyyyy(new Date(now.getFullYear(), 11, 31)),
        default: false,
        az_SubCommessaUser: [],
        az_SubCommessaAttivita: [],
        az_SubCommessaSediReparto: []
      };

      // Aggiungi la nuova subcommessa all'array
      this._editModel.az_SubCommessa.push(nuovaSub);

      // Seleziona la nuova subcommessa
      this.idxCurrCommessa = this._editModel.az_SubCommessa.length - 1;
      this._editForm.get('tmp_az_SubCommessa')?.setValue(nuovaSub.id);

      // Aggiorna le date mostrate
      this.setSubCommessaDates(this.idxCurrCommessa);
      this.Load_Compatibili();
      this.setfabMenuService();

    }

  }

  async Az_SubCommessaDelete() {



    if (this.idxCurrCommessa !== -1) {

      const result = await this.collectionDialogService.ConfirmCancelDialog(this.transloco.translate('attendance.pages.commessaEdit.confirmDeleteSubCommessa'));
      if (result) {

        if (!this._editModel.az_SubCommessa[this.idxCurrCommessa].default) {
          // Rimuovi l'elemento dall'array
          this._editModel.az_SubCommessa.splice(this.idxCurrCommessa, 1);

          // Aggiorna l'indice corrente
          if (this._editModel.az_SubCommessa.length > 0) {
            this.idxCurrCommessa = 0;
            // Aggiorna il controllo del form con il nuovo id selezionato
            this._editForm.get('tmp_az_SubCommessa')?.setValue(this._editModel.az_SubCommessa[0].id);
            this.setSubCommessaDates(this.idxCurrCommessa);
          } else {
            this.idxCurrCommessa = -1;
            this._editForm.get('tmp_az_SubCommessa')?.setValue(null);
            this.setSubCommessaDates(-1);
          }
          this.Load_Compatibili();
          this.setfabMenuService();
        }

      }

    }


  }





  /*COMPATIBILITA' CON LE ATTIVITA'*/
  // Reparti e utenti compatibili con le attività collegate alla sub commessa corrente:
  // reparti in cui si svolge almeno una attività, utenti con almeno una competenza richiesta.
  public compatibili: Az_SubCommessa_GetCompatibili_OutModel | null = null;
  // vale solo l'ultima richiesta: una risposta arrivata in ritardo (es. di un'altra sub commessa) si scarta
  private _compatibiliRichiesta: number = 0;

  private getIdPar_Attivita_Collegate(): number[] {
    return this.Az_SubCommessaAttivita_Get().map(x => x.idPar_Attivita);
  }

  /** Compatibili con le attività indicate; senza attività nessun reparto/utente è compatibile. */
  private async GetCompatibili(idPar_Attivita: number[]): Promise<Az_SubCommessa_GetCompatibili_OutModel> {
    if (idPar_Attivita.length === 0) return new Az_SubCommessa_GetCompatibili_OutModel();

    let request: GenericRequest<Az_SubCommessa_GetCompatibili_InModel> = new GenericRequest<Az_SubCommessa_GetCompatibili_InModel>(Az_SubCommessa_GetCompatibili_InModel);
    request.data.idPar_Attivita = idPar_Attivita;
    const res = await firstValueFrom(this.azSubCommessaService.GetCompatibili(request));
    if (!res.success || !res.data) throw new Error('GetCompatibili non riuscita');
    return res.data;
  }

  /** Rilegge i compatibili della sub commessa corrente. */
  public async Load_Compatibili(): Promise<void> {
    const richiesta = ++this._compatibiliRichiesta;
    this.compatibili = null;
    if (this.idxCurrCommessa === -1) return;
    try {
      const res = await this.GetCompatibili(this.getIdPar_Attivita_Collegate());
      if (richiesta === this._compatibiliRichiesta) this.compatibili = res;
    } catch (error) {
      console.error('Errore durante la chiamata API:', error);
    }
  }

  /** true finché i compatibili non sono stati letti, per non segnalare a vuoto. */
  isRepartoCompatibile(idAz_SediReparto: number): boolean {
    return this.compatibili?.idAz_SediReparto.includes(idAz_SediReparto) ?? true;
  }

  isUserCompatibile(idAspNetUsers: string): boolean {
    return this.compatibili?.idAspNetUsers.includes(idAspNetUsers) ?? true;
  }

  private Toast(message: string) {
    this.toastCtrl.create({ message: message, duration: 4000, position: 'bottom' }).then(t => t.present());
  }

  /**
   * Tolta un'attività, scollega i reparti e gli utenti che erano compatibili prima
   * e non lo sono più con le attività rimaste.
   */
  private async ScollegaNonPiuCompatibili(idPar_Attivita_Prima: number[]): Promise<void> {
    const richiesta = ++this._compatibiliRichiesta;
    const idx = this.idxCurrCommessa;
    try {
      const [prima, dopo] = await Promise.all([
        this.GetCompatibili(idPar_Attivita_Prima),
        this.GetCompatibili(this.getIdPar_Attivita_Collegate())
      ]);
      if (richiesta !== this._compatibiliRichiesta || idx !== this.idxCurrCommessa) return;
      this.compatibili = dopo;

      const sub = this._editModel.az_SubCommessa[idx];
      const reparti = sub.az_SubCommessaSediReparto
        .filter(x => x.checked && prima.idAz_SediReparto.includes(x.idAz_SediReparto) && !dopo.idAz_SediReparto.includes(x.idAz_SediReparto));
      const utenti = sub.az_SubCommessaUser
        .filter(x => x.checked && prima.idAspNetUsers.includes(x.idAspNetUsers) && !dopo.idAspNetUsers.includes(x.idAspNetUsers));

      reparti.forEach(x => x.checked = false);
      utenti.forEach(x => x.checked = false);

      if (reparti.length > 0 || utenti.length > 0)
        this.Toast(this.transloco.translate('attendance.pages.commessaEdit.toastScollegati', { reparti: reparti.length, utenti: utenti.length }));
    } catch (error) {
      console.error('Errore durante la chiamata API:', error);
    }
  }

  /*SCHEDA USER*/
  public Az_SubCommessaUser_Get(): Az_SubCommessaUser4EditModel[] {
    if (this.idxCurrCommessa === -1 || !this._editModel.az_SubCommessa?.[this.idxCurrCommessa]) {
      return [];
    }
    return this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaUser
      .filter(item => item.checked === true);
  }

  Az_SubCommessaUser_IsSelected(idAspNetUsers: string): boolean {
    return this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaUser.find(entry => entry.idAspNetUsers === idAspNetUsers)?.checked ?? false;
  }

  Az_SubCommessaUser_Toggle(idAspNetUsers: string, event: any) {
    const existingEntry = this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaUser.find(entry => entry.idAspNetUsers === idAspNetUsers);

    if (existingEntry) {
      existingEntry.checked = event.detail.checked;
    } else {
      this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaUser.push({
        id: 0,
        idAz_SubCommessa: 0,
        idAspNetUsers: idAspNetUsers,
        checked: event.detail.checked
      });
    }
  }

  Az_SubCommessaUser_SetCheck(idAspNetUsers: string, checked: boolean) {
    if (this.idxCurrCommessa == -1) return;

    const existingEntry = this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaUser.find(entry => entry.idAspNetUsers === idAspNetUsers);

    if (existingEntry) {
      existingEntry.checked = checked;
    } else {
      this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaUser.push({
        id: 0,
        idAz_SubCommessa: 0,
        idAspNetUsers: idAspNetUsers,
        checked: checked
      });
    }
  }

  Az_SubCommessaUser_HandleButtonDelete = async  (item: any) => {
    

    const result = await this.collectionDialogService.ConfirmCancelDialog(this.transloco.translate('attendance.pages.commessaEdit.confirmUnlinkUser'));
    if (result) {
      this.Az_SubCommessaUser_SetCheck(item.idAspNetUsers, false);
    }

  }

  async Az_SubCommessaUser_DialogOpen() {
    if (this.idxCurrCommessa === -1) return;
    let compatibili: Az_SubCommessa_GetCompatibili_OutModel;
    try {
      compatibili = await this.GetCompatibili(this.getIdPar_Attivita_Collegate());
    } catch (error) {
      console.error('Errore durante la chiamata API:', error);
      return;
    }
    const modal = await this.modalCtrl.create({
      component: SeletionSediRepartoUserDialogComponent,
      componentProps: {
        nomeUtente: 'Mario Rossi',
        filterIdAspNetUsers: compatibili.idAspNetUsers
      },
    });

    await modal.present();

    const { data, role } = await modal.onWillDismiss<SeletionSediRepartoUserDialogResult | null>();

    if (role === 'confirm' && data) {
      if (data.userIds) {
        data.userIds.forEach(item => {
          this.Az_SubCommessaUser_SetCheck(item, true);
        });
      }
    }
  }

  /*SCHEDA REPARTI*/
  public Az_SediReparto_Get(): Az_SubCommessaSediRepartoModel4EditModel[] {
    if (this.idxCurrCommessa === -1 || !this._editModel.az_SubCommessa?.[this.idxCurrCommessa]) {
      return [];
    }
    return this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaSediReparto
      .filter(item => item.checked === true);
  }

  Az_SediReparto_IsSelected(idAz_SediReparto: number): boolean {
    if (this.idxCurrCommessa == -1) return false;

    return this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaSediReparto.find(entry => entry.idAz_SediReparto === idAz_SediReparto)?.checked ?? false;
  }

  Az_SediReparto_Toggle(itemId: number, event: any) {
    if (this.idxCurrCommessa == -1) return;

    const existingEntry = this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaSediReparto.find(entry => entry.idAz_SediReparto === itemId);

    if (existingEntry) {
      existingEntry.checked = event.detail.checked;
    } else {
      this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaSediReparto.push({
        id: 0,
        checked: event.detail.checked,
        idAz_SubCommessa: 0,
        idAz_SediReparto: itemId
      });
    }
  }

  Az_SediReparto_SetCheck(itemId: number, checked: boolean) {
    if (this.idxCurrCommessa == -1) return;

    const existingEntry = this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaSediReparto.find(entry => entry.idAz_SediReparto === itemId);

    if (existingEntry) {
      existingEntry.checked = checked;
    } else {
      this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaSediReparto.push({
        id: 0,
        checked: checked,
        idAz_SediReparto: itemId,
        idAz_SubCommessa: 0
      });
    }
  }

  Az_SediReparto_HandleButtonDelete = async (item: any) => {

    const result = await this.collectionDialogService.ConfirmCancelDialog(this.transloco.translate('attendance.pages.commessaEdit.confirmUnlinkReparto'));
    if (result)
    {
      this.Az_SediReparto_SetCheck(item.idAz_SediReparto, false);
    }

    
  }

  async Az_SediReparto_DialogOpen() {
    if (this.idxCurrCommessa === -1) return;
    let compatibili: Az_SubCommessa_GetCompatibili_OutModel;
    try {
      compatibili = await this.GetCompatibili(this.getIdPar_Attivita_Collegate());
    } catch (error) {
      console.error('Errore durante la chiamata API:', error);
      return;
    }
    const modal = await this.modalCtrl.create({
      component: SeletionSediRepartoDialogComponent,
      componentProps: {
        nomeUtente: 'Mario Rossi',
        filterIdAz_SediReparto: compatibili.idAz_SediReparto
      },
    });

    await modal.present();

    const { data, role } = await modal.onWillDismiss<SeletionSediRepartoDialogResult | null>();

    if (role === 'confirm' && data && data.idReparto > 0) {
      this.Az_SediReparto_SetCheck(data.idReparto, true);
    }
  }

  /*SCHEDA ATTIVITA*/
  public Az_SubCommessaAttivita_Get(): Az_SubCommessaAttivita4EditModel[] {
    if (this.idxCurrCommessa === -1 || !this._editModel.az_SubCommessa?.[this.idxCurrCommessa]) {
      return [];
    }
    return this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaAttivita
      .filter(item => item.checked === true);
  }

  Az_SubCommessaAttivita_IsSelected(idPar_Attivita: number): boolean {
    if (this.idxCurrCommessa == -1) return false;

    return this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaAttivita.find(entry => entry.idPar_Attivita === idPar_Attivita)?.checked ?? false;
  }

  Az_SubCommessaAttivita_Toggle(idPar_Attivita: number, event: any) {
    if (this.idxCurrCommessa == -1) return;

    const existingEntry = this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaAttivita.find(entry => entry.idPar_Attivita === idPar_Attivita);

    if (existingEntry) {
      existingEntry.checked = event.detail.checked;
    } else {
      this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaAttivita.push({
        id: 0,
        idAz_SubCommessa: 0,
        idPar_Attivita: idPar_Attivita,
        checked: event.detail.checked,
        default: false
      });
    }
  }

  Az_SubCommessaAttivita_SetCheck(idPar_Attivita: number, checked: boolean) {
    if (this.idxCurrCommessa == -1) return;

    const existingEntry = this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaAttivita.find(entry => entry.idPar_Attivita === idPar_Attivita);

    if (existingEntry) {
      existingEntry.checked = checked;
    } else {
      this._editModel.az_SubCommessa[this.idxCurrCommessa].az_SubCommessaAttivita.push({
        idAz_SubCommessa: 0,
        idPar_Attivita: idPar_Attivita,
        id: 0,
        checked: checked,
        default: false
      });
    }
  }

  Az_SubCommessaAttivita_HandleButtonDelete = async (item: any) => {

    const result = await this.collectionDialogService.ConfirmCancelDialog(this.transloco.translate('attendance.pages.commessaEdit.confirmUnlinkAttivita'));
    if (result) {
      const idPar_Attivita_Prima = this.getIdPar_Attivita_Collegate();
      this.Az_SubCommessaAttivita_SetCheck(item.idPar_Attivita, false);
      this.setfabMenuService();
      await this.ScollegaNonPiuCompatibili(idPar_Attivita_Prima);
    }

  }

  async Az_SubCommessaAttivita_DialogOpen() {
    if (this.idxCurrCommessa === -1) return;
    const modal = await this.modalCtrl.create({
      component: SeletionParAttivitaDialogComponent,
      componentProps: {
        nomeUtente: 'Mario Rossi',
        idPar_Attivita_Escluse: this.getIdPar_Attivita_Collegate()
      },
    });

    await modal.present();

    const { data, role } = await modal.onWillDismiss<SeletionParAttivitaDialogResult | null>();

    if (role === 'confirm' && data) {
      if (data.id) {
        data.id.forEach(item => {
          this.Az_SubCommessaAttivita_SetCheck(item, true);
        });
        this.setfabMenuService();
        this.Load_Compatibili();
      }
    }
  }




}
