import { Component, OnInit, OnDestroy, ChangeDetectionStrategy } from '@angular/core';
import { UserNavigationService } from '../../../Utility/infrastructure/user-navigation.service';
import { DipGGTimbraturaService } from '../../../ClientServer-Service/GestionePresenze/Dip_GG_Timbratura/dip-gg-timbratura.service';
import { Dip_GG_Timbratura_Stamp_InModel, Dip_GG_Timbratura_StampPrepare_InModel, Dip_GG_Timbratura_StampPrepare_OutModel } from '../../../ClientServer-Service/GestionePresenze/Dip_GG_Timbratura/Models/dip-gg-timbratura-model';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { NavController, ToastController } from '@ionic/angular';
import { TimbraturaOfflineService } from '../../../Utility/GestionePresenze/timbratura-offline.service';
import { PresenzeOfflineDatiService } from '../../../Utility/GestionePresenze/presenze-offline-dati.service';
import { AttesaOfflineService } from '../../../Utility/GestionePresenze/attesa-offline.service';
import { TimbraturaEvoluta_StampInModel } from '../../../ClientServer-Service/GestionePresenze/TimbraturaEvoluta/Models/timbratura-evoluta-model';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { catchError, map, Observable, of, forkJoin, from, firstValueFrom } from 'rxjs';
import { Par_AttivitaModel } from '../../../ClientServer-Service/GestionePresenze/Par_Attivita/Models/par-attivita-model';
import { Az_SubCommessaAttivita_4FullListModel, Az_SubCommessaAttivita_GetAll_4FullList_4User_InModel } from '../../../ClientServer-Service/GestionePresenze/Az_SubCommessaAttivita/Models/az-subcommessa-attivita-model';
import { AzSubCommessaAttivitaService } from '../../../ClientServer-Service/GestionePresenze/Az_SubCommessaAttivita/az-subcommessa-attivita.service';
import { SharedParameterGestionePresenzeService } from '../../../shared/shared-parameter-gestione-presenze.service';
import { TranslocoService } from '@jsverse/transloco';

@Component({
  selector: 'app-time-clock-user-page',
  templateUrl: './time-clock-user-page.component.html',
  styleUrls: ['./time-clock-user-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class TimeClockUserPageComponent extends BasePageConfirmCancelComponent<Dip_GG_Timbratura_StampPrepare_OutModel> {

  public currentTime: string = '';
  public formattedDate: string = '';
  public lastAction: string = '';
  public startDateBtn: string | undefined = undefined;

  private timeInterval: any;
  // true quando l'utente ha modificato manualmente il picker → il timer NON sovrascrive
  private userHasEdited: boolean = false;
  public par_AttivitaList: Par_AttivitaModel[] = []
  public az_SubCommessaAttivita_4FullList: Az_SubCommessaAttivita_4FullListModel[] = [];
  /** attivita' tra cui scegliere (dal server o, senza rete, dalla copia salvata sul dispositivo) */
  public attivitaOpzioni: { id: number, descrizione: string }[] = [];
  /** senza rete la timbratura va in coda sul dispositivo (ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md, OFF.9) */
  public senzaRete = false;
  private codaOffline = false;

  constructor(
    protected override navCtrl: NavController,
    protected override userInterfaceService: UserInterfaceService,
    protected override fb: FormBuilder,
    private sharedParameterGestionePresenzeService: SharedParameterGestionePresenzeService,
    private dipGGTimbraturaService: DipGGTimbraturaService,
    private azSubCommessaAttivitaService: AzSubCommessaAttivitaService,
    private transloco: TranslocoService,
    private timbraturaOfflineService: TimbraturaOfflineService,
    private datiOffline: PresenzeOfflineDatiService,
    private attesa: AttesaOfflineService,
    private toastCtrl: ToastController
  ) {
    super(navCtrl, userInterfaceService, fb);
  }

  get Title(): string { return this.transloco.translate('attendance.pages.timeClockUser.title'); }

  get EditForm(): FormGroup {
    return this.fb.group({
      currentDate: [null, [Validators.required]],
      idPar_Attivita: [null, [Validators.required, Validators.min(1)]],
    });
  }

  /**
   * Senza rete (o senza login, pagina /timeclockuseroffline) le attivita' vengono dalla copia salvata sul dispositivo (valida 7 giorni).
   * Senza copia valida la scelta dell'attivita' non e' obbligatoria: il server usa quella di default e segnala l'anomalia.
   */
  private caricaDaCopia = (): Observable<Dip_GG_Timbratura_StampPrepare_OutModel | null> => {
    this.senzaRete = true;
    const copia = this.datiOffline.CopiaValida();
    this.attivitaOpzioni = (copia?.timbratura.attivitaNormali ?? []).map(a => ({ id: a.idAz_SubCommessaAttivita, descrizione: a.descrizione }));
    const prepare = new Dip_GG_Timbratura_StampPrepare_OutModel();
    prepare.idPar_Attivita = this.attivitaOpzioni.find(a => a.id === copia?.timbratura.idAttivitaProposta)?.id ?? this.attivitaOpzioni[0]?.id ?? null;
    const campo = this._editForm?.get('idPar_Attivita');
    if (campo) {
      if (this.attivitaOpzioni.length === 0)
        campo.clearValidators();
      else
        campo.setValidators([Validators.required, Validators.min(1)]);
      campo.updateValueAndValidity();
    }
    return of(prepare);
  };

  LoadData = (): Observable<Dip_GG_Timbratura_StampPrepare_OutModel | null> => {

    this.senzaRete = false;
    if (this.datiOffline.UsaCopiaLocale)
      return this.caricaDaCopia();
    // con il login e la rete si aggiorna anche la copia per il lavoro senza rete (in secondo piano)
    void this.datiOffline.Aggiorna();
    this._editForm?.get('idPar_Attivita')?.setValidators([Validators.required, Validators.min(1)]);

    // solo le attività consentite al dipendente (l'utente corrente)
    const request_att = new GenericRequest<Az_SubCommessaAttivita_GetAll_4FullList_4User_InModel>(Az_SubCommessaAttivita_GetAll_4FullList_4User_InModel);
    request_att.data.idAspNetUsers = null;

    const request = new GenericRequest<Dip_GG_Timbratura_StampPrepare_InModel>(Dip_GG_Timbratura_StampPrepare_InModel);
    return forkJoin({
      prepare: this.dipGGTimbraturaService.PrepareStamp(request),
      attivita: this.azSubCommessaAttivitaService.GetAll_4FullList_4User(request_att)
    }).pipe(
      map(({ prepare, attivita }) => {

        this.par_AttivitaList = prepare.data.par_Attivita;
        this.az_SubCommessaAttivita_4FullList = attivita.data?.az_SubCommessaAttivita ?? [];
        this.attivitaOpzioni = this.az_SubCommessaAttivita_4FullList.map(a => ({
          id: a.subCommessaAttivita_Id,
          descrizione: [a.cliente_Descrizione, a.commessa_Decrizione, a.subCommessa_Decrizione, a.subCommessaAttivita_Par_Attivita_Descrizione].filter(x => !!x).join(' ')
        }));

        // preselezione: attività dell'ultima timbratura se ancora consentita, altrimenti la prima consentita
        if (attivita.data?.idAz_SubCommessaAttivita_Proposta)
          prepare.data.idPar_Attivita = attivita.data.idAz_SubCommessaAttivita_Proposta;

        return prepare.data;
      }),
      catchError(error => {
        console.error('Errore durante PrepareStamp:', error);
        // rete caduta mentre si apre la pagina: si lavora con la copia locale
        return error?.status === 0 ? this.caricaDaCopia() : of(null);
      })
    );
  };

  SaveData = (editModel: Dip_GG_Timbratura_StampPrepare_OutModel): Observable<boolean> => {
    const stampDate = this.startDateBtn ? new Date(this.startDateBtn) : new Date();

    const request = new GenericRequest<Dip_GG_Timbratura_Stamp_InModel>(Dip_GG_Timbratura_Stamp_InModel);
    request.data.dateStamp = this.toIsoLocal(stampDate);
    request.data.excludeRicalc = false;
    request.data.idAz_SubCommessaAttivita = this._editForm.get('idPar_Attivita')?.value;

    return from(this.salvaConAttesa(stampDate, request));
  };

  /**
   * Riscontro subito al tocco (indicatore con messaggio, pulsante disabilitato) e attesa del server al massimo 8 secondi:
   * senza rete subito, con il server che non risponde scaduto il tempo, la timbratura va in coda sul dispositivo.
   */
  private async salvaConAttesa(stampDate: Date, request: GenericRequest<Dip_GG_Timbratura_Stamp_InModel>): Promise<boolean> {
    const idAttivita = request.data.idAz_SubCommessaAttivita;
    // id univoco del dispositivo: lo stesso va al server nel tentativo diretto e nella coda (se il tentativo va in timeout ma il server
    // aveva gia' registrato, l'invio dalla coda e' riconosciuto come doppione)
    const idDispositivo = TimbraturaOfflineService.nuovoId();
    request.data.idDispositivo = idDispositivo;
    this.btnConfirm.disabled = true;
    this.attesa.mostra('registrazione');
    try {
      // senza rete (o senza login): in coda sul dispositivo, legata all'utente, con l'ora scelta/del dispositivo
      if (this.datiOffline.UsaCopiaLocale) {
        this.attesa.messaggio('senzaRete');
        return this.accodaTimbratura(stampDate, idAttivita);
      }
      try {
        const esito = await this.attesa.conLimite(firstValueFrom(this.dipGGTimbraturaService.Stamp(request)));
        if (esito.scaduto) {
          // il server non risponde in tempo: la timbratura non si perde. La chiamata resta viva: se il server la registra in ritardo
          // la copia in coda si toglie (e comunque, con lo stesso id, il server riconosce il doppione)
          this.attesa.messaggio('serverNonRisponde');
          return this.accodaTimbratura(stampDate, idAttivita, esito.tardiva, idDispositivo);
        }
        this.lastAction = `${this.formatTime(stampDate)} (${this.formatDate(stampDate)})`;
        return true;
      }
      catch (error: any) {
        console.error('Errore durante Stamp:', error);
        // server non raggiungibile (errore di rete, nessuna risposta): la timbratura non si perde, resta in coda
        if (error?.status === 0) {
          this.attesa.messaggio('serverNonRisponde');
          return this.accodaTimbratura(stampDate, idAttivita, undefined, idDispositivo);
        }
        return false;
      }
    }
    finally {
      this.btnConfirm.disabled = !this._editForm.valid;
      await this.attesa.nascondi();
    }
  }

  /**
   * timbratura normale in coda sul dispositivo; l'invio la manda a TimbraturaEvoluta/Stamp (o OfflineStamp) come "normale" e "offline".
   * `tardiva` = tentativo diretto ancora in corso: se il server lo registra, la copia in coda non serve piu'.
   */
  private accodaTimbratura(stampDate: Date, idAttivita: number | null, tardiva?: Promise<{ success?: boolean }>, idDispositivo?: string): boolean {
    const dati = new TimbraturaEvoluta_StampInModel();
    // lo stesso id del tentativo diretto (se c'e'): il server riconosce il doppione
    dati.idDispositivo = idDispositivo ?? null;
    dati.idAz_SubCommessaAttivita = idAttivita ?? 0;
    // senza copia valida o senza attivita' scelta il server usa quella di default e segnala l'anomalia "da completare"
    dati.attivitaDaCompletare = !idAttivita || this.datiOffline.CopiaValida() == null;
    const item = this.timbraturaOfflineService.accoda(dati, 'normale', this.userHasEdited ? stampDate : undefined);
    if (!item) {
      void this.avviso(this.transloco.translate('attendance.offline.nessunUtente'));
      return false;
    }
    this.codaOffline = true;
    this.lastAction = `${this.formatTime(stampDate)} (${this.formatDate(stampDate)})`;
    void this.avviso(this.transloco.translate('attendance.pages.timbraturaQr.queued'));
    tardiva?.then(res => {
      if (res?.success !== false) {
        this.timbraturaOfflineService.togliSeInCoda(item.id);
        void this.avviso(this.transloco.translate('attendance.pages.timbraturaQr.done'));
      }
    }).catch((): void => undefined);
    return true;
  }

  private async avviso(messaggio: string): Promise<void> {
    const toast = await this.toastCtrl.create({ message: messaggio, duration: 4000, position: 'bottom' });
    await toast.present();
  }

  // senza login non c'e' "indietro": si torna alla pagina del lavoro senza rete
  override AfterSave(saved: boolean): void {
    if (saved && this.codaOffline && this.datiOffline.UsaCopiaLocale && !this.hasSession) {
      this.codaOffline = false;
      this.navCtrl.navigateRoot('/offlinework');
      return;
    }
    this.codaOffline = false;
    super.AfterSave(saved);
  }

  private get hasSession(): boolean {
    return this.datiOffline.HaSessione;
  }

  override ionViewWillEnter() {
    this.userHasEdited = false;
    this.startClock();
    super.ionViewWillEnter();
  }

  ionViewWillLeave() {
    this.stopClock();
  }

  private startClock() {
    const tick = () => {
      const now = new Date();

      if (!this.userHasEdited) {
        this.currentTime = this.formatTime(now);
        this.formattedDate = this.formatDate(now);
        this.startDateBtn = this.toIsoLocal(now);
        this._editForm?.patchValue({ currentDate: this.startDateBtn });
      }

      const msToNextMinute = (60 - now.getSeconds()) * 1000 - now.getMilliseconds();
      this.timeInterval = setTimeout(tick, msToNextMinute);
    };

    tick();
  }

  private stopClock() {
    if (this.timeInterval) {
      clearTimeout(this.timeInterval);
    }
  }

  onStartDatetimeChange(event: any) {
    const value = event?.detail?.value;
    if (value) {
      const selected = new Date(value);
      this.startDateBtn = this.toIsoLocal(selected);
      this.currentTime = this.formatTime(selected);
      this.formattedDate = this.formatDate(selected);
      this.userHasEdited = true;
    }
  }

  private toIsoLocal(date: Date): string {
    const pad = (n: number) => n.toString().padStart(2, '0');
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}` +
           `T${pad(date.getHours())}:${pad(date.getMinutes())}:00`;
  }

  formatTime(date: Date): string {
    return `${date.getHours().toString().padStart(2, '0')}:${date.getMinutes().toString().padStart(2, '0')}`;
  }

  formatDate(date: Date): string {
    return `${date.getDate().toString().padStart(2, '0')}/${(date.getMonth() + 1).toString().padStart(2, '0')}/${date.getFullYear()}`;
  }
}
