import { Component, ChangeDetectionStrategy, ChangeDetectorRef, DoCheck } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { IonButton, IonContent, IonHeader, IonIcon, IonInput, IonSelect, IonSelectOption, IonSpinner, IonTitle, IonToolbar, ModalController, NavController, ToastController } from '@ionic/angular';
import { ButtonItem, UserInterfaceService } from '../../../../Utility/infrastructure/user-interface.service';
import { SharedComponentInfrastructureModule } from '../../../shared-component-infrastructure.module';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { GenericRequest } from '../../../../ClientServer-Service/ModelsBase/generic-request';
import { ParTipoSpesaService } from '../../../../ClientServer-Service/GestionePresenze/Par_TipoSpesa/par-tipo-spesa.service';
import { Par_TipoSpesaInModel, Par_TipoSpesaModel, TipoSpesaTipo } from '../../../../ClientServer-Service/GestionePresenze/Par_TipoSpesa/Models/par-tipo-spesa-model';
import { DipGGNotaSpesaService } from '../../../../ClientServer-Service/GestionePresenze/Dip_GG_NotaSpesa/dip-gg-nota-spesa.service';
import {
  Dip_GG_NotaSpesa_LeggiDocumento_InModel, NOTA_SPESA_ALLEGATO_MAX_BYTE, NOTA_SPESA_ALLEGATO_TIPI, NOTA_SPESA_LETTURA_TIPI
} from '../../../../ClientServer-Service/GestionePresenze/Dip_GG_NotaSpesa/Models/dip-gg-nota-spesa-model';
import { DipGGRichiestaService } from '../../../../ClientServer-Service/GestionePresenze/Dip_GG_Richiesta/dip-gg-richiesta.service';
import {
  Dip_GG_Richiesta_Body_NotaSpesa, Dip_GG_Richiesta_Body_NotaSpesa_Spesa, Dip_GG_Richiesta_Send_InModel, StatoRichiesta, TipoRichiesta
} from '../../../../ClientServer-Service/GestionePresenze/Dip_GG_Richiesta/Models/dip-gg-richiesta-model';
import { RefresherService } from '../../../../Utility/GestionePresenze/refresher.service';

/*
 Finestra "Spesa veloce" (Presenze, ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OCR.md §7): una nota spese con una sola spesa.
 La apre il widget "Spesa veloce" della dashboard (che mostra solo il bottone).
   1. foto (o file) dello scontrino o della fattura: la lettura automatica riempie data, tipo, importo e descrizione;
   2. l'utente controlla e corregge;
   3. "Invia": parte una richiesta di rimborso come dalla pagina, con il documento allegato; la finestra si chiude.
 Piu' spese, rimborsi km o lavoro senza rete: la pagina "Richiesta rimborso" (link in fondo).
*/
@Component({
  selector: 'app-quick-expense-dialog',
  templateUrl: './quick-expense-dialog.component.html',
  styleUrls: ['./quick-expense-dialog.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  imports: [FormsModule, IonButton, IonContent, IonHeader, IonIcon, IonInput, IonSelect, IonSelectOption, IonSpinner, IonTitle, IonToolbar, TranslocoPipe, SharedComponentInfrastructureModule]
})
export class QuickExpenseDialogComponent implements DoCheck {

  // barra in basso (formato standard dei dialog): Invia (conferma) e Annulla
  public buttonbar: ButtonItem[];
  private btnInvia: ButtonItem;

  public readonly accept = [...NOTA_SPESA_ALLEGATO_TIPI, '.xml'].join(',');

  public tipiSpesa: Par_TipoSpesaModel[] = [];
  public data = QuickExpenseDialogComponent.oggi();
  public idPar_TipoSpesa: number | null = null;
  public importo: number | null = null;
  public descrizione = '';
  public allegato: { nomeFile: string, contentType: string, contenuto: string } | null = null;

  public lettura = false;
  public invio = false;

  constructor(private parTipoSpesaService: ParTipoSpesaService,
              private dipGGNotaSpesaService: DipGGNotaSpesaService,
              private dipGGRichiestaService: DipGGRichiestaService,
              private refresherService: RefresherService,
              private navCtrl: NavController,
              private toastCtrl: ToastController,
              private modalCtrl: ModalController,
              private transloco: TranslocoService,
              private cdr: ChangeDetectorRef,
              userInterfaceService: UserInterfaceService) {
    this.btnInvia = userInterfaceService.Btn_Conferma;
    this.btnInvia.text = this.transloco.translate('attendance.widgets.quickExpense.send');
    this.btnInvia.image = 'send-outline';
    this.btnInvia.disabled = true;
    this.btnInvia.event = () => this.invia();
    const btnAnnulla = userInterfaceService.Btn_Annulla;
    btnAnnulla.event = () => this.chiudi();
    this.buttonbar = [this.btnInvia, btnAnnulla];

    // tipi di spesa dell'azienda (il rimborso km ha i suoi campi: solo dalla pagina)
    this.parTipoSpesaService.GetAll(new GenericRequest<Par_TipoSpesaInModel>(Par_TipoSpesaInModel)).subscribe(res => {
      this.tipiSpesa = res.success && res.data ? res.data.par_TipoSpesa.filter(t => t.tipo !== TipoSpesaTipo.RimborsoKm) : [];
    });
  }

  ngDoCheck(): void {
    // Invia abilitato solo con i campi obbligatori e senza letture o invii in corso
    this.btnInvia.disabled = !this.valida;
  }

  public get valida(): boolean {
    return !!this.data && !!this.idPar_TipoSpesa && Number(this.importo) > 0 && !this.lettura && !this.invio;
  }

  /** documento scelto (o scattato): si allega e si legge */
  public async scegli(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file)
      return;
    const tipo = ((file.type || '') || (/\.xml$/i.test(file.name) ? 'application/xml' : '')).toLowerCase();
    if (!NOTA_SPESA_ALLEGATO_TIPI.includes(tipo)) {
      this.messaggio(this.transloco.translate('attendance.pages.notaSpesaRequestUser.erroreTipoFile', { nome: file.name }), 'warning');
      return;
    }
    if (file.size > NOTA_SPESA_ALLEGATO_MAX_BYTE) {
      this.messaggio(this.transloco.translate('attendance.pages.notaSpesaRequestUser.erroreDimensioneFile', { nome: file.name, mb: NOTA_SPESA_ALLEGATO_MAX_BYTE / (1024 * 1024) }), 'warning');
      return;
    }
    this.allegato = { nomeFile: file.name, contentType: tipo, contenuto: await QuickExpenseDialogComponent.base64(file) };
    if (NOTA_SPESA_LETTURA_TIPI.includes(tipo) && navigator.onLine !== false)
      this.leggi();
  }

  public togliAllegato(): void {
    this.allegato = null;
  }

  /** lettura automatica del documento: riempie (sovrascrive) i campi letti */
  public leggi(): void {
    if (!this.allegato || this.lettura)
      return;
    const request = new GenericRequest<Dip_GG_NotaSpesa_LeggiDocumento_InModel>(Dip_GG_NotaSpesa_LeggiDocumento_InModel);
    request.data.nomeFile = this.allegato.nomeFile;
    request.data.contentType = this.allegato.contentType;
    request.data.contenuto = this.allegato.contenuto;
    this.lettura = true;
    this.dipGGNotaSpesaService.LeggiDocumento(request).subscribe({
      next: res => {
        this.lettura = false;
        if (!res.success || !res.data) {
          this.messaggio(res.messages?.map(m => m.text).filter(t => !!t).join(' ') || this.transloco.translate('attendance.pages.notaSpesaRequestUser.letturaErrore'), 'warning');
          return;
        }
        const d = res.data;
        if (d.data) this.data = d.data.substring(0, 10);
        if (d.idPar_TipoSpesa && this.tipiSpesa.some(t => t.id === d.idPar_TipoSpesa)) this.idPar_TipoSpesa = d.idPar_TipoSpesa;
        if (d.importo) this.importo = d.importo;
        if (d.descrizione) this.descrizione = d.descrizione.substring(0, 200);
        this.messaggio(this.transloco.translate('attendance.pages.notaSpesaRequestUser.letturaFatta'), 'success');
        this.cdr.markForCheck();
      },
      error: () => {
        this.lettura = false;
        this.messaggio(this.transloco.translate('attendance.pages.notaSpesaRequestUser.letturaErrore'), 'warning');
      }
    });
  }

  /** invio della nota spese con questa sola spesa (ciclo standard delle richieste) */
  public invia(): void {
    if (!this.valida)
      return;
    if (navigator.onLine === false) {
      this.messaggio(this.transloco.translate('attendance.widgets.quickExpense.offline'), 'warning');
      return;
    }
    const spesa = new Dip_GG_Richiesta_Body_NotaSpesa_Spesa();
    spesa.data = this.data;
    spesa.idPar_TipoSpesa = this.idPar_TipoSpesa!;
    spesa.importo = Math.round(Number(this.importo) * 100) / 100;
    spesa.descrizione = (this.descrizione ?? '').trim();
    spesa.allegati = this.allegato ? [{ ...this.allegato }] : [];

    const body = new Dip_GG_Richiesta_Body_NotaSpesa();
    body.descrizione = spesa.descrizione;
    body.spese = [spesa];

    const [aaaa, mm, gg] = this.data.split('-');
    const request = new GenericRequest<Dip_GG_Richiesta_Send_InModel>(Dip_GG_Richiesta_Send_InModel);
    request.data.dip_GG_Richiesta.id = 0;
    request.data.dip_GG_Richiesta.idDip_RapportoLavoro = 0;
    request.data.dip_GG_Richiesta.richiestaStato = StatoRichiesta.Immessa;
    request.data.dip_GG_Richiesta.richiestaTipo = TipoRichiesta.NotaSpesa;
    request.data.dip_GG_Richiesta.data = `${gg}/${mm}/${aaaa}`;
    request.data.dip_GG_Richiesta.dataA = `${gg}/${mm}/${aaaa}`;
    request.data.dip_GG_Richiesta.dati = JSON.stringify(body);

    this.invio = true;
    this.dipGGRichiestaService.Send(request).subscribe({
      next: res => {
        this.invio = false;
        if (!res.success)
          return; // l'errore lo mostra il dialog standard
        this.refresherService.Dip_GG_Richiesta_triggerRefresh();
        this.messaggio(this.transloco.translate('attendance.widgets.quickExpense.sent'), 'success');
        this.modalCtrl.dismiss(true);
      },
      error: () => this.invio = false
    });
  }

  public apriPagina(): void {
    this.modalCtrl.dismiss(false);
    this.navCtrl.navigateForward('/notaspesarequestuser');
  }

  public chiudi(): void {
    this.modalCtrl.dismiss(false);
  }

  private async messaggio(testo: string, colore: string): Promise<void> {
    const toast = await this.toastCtrl.create({ message: testo, duration: 4000, color: colore, position: 'bottom' });
    await toast.present();
  }

  private static oggi(): string {
    const d = new Date();
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
  }

  private static base64(file: File): Promise<string> {
    return new Promise((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => resolve(String(reader.result).split(',')[1] ?? '');
      reader.onerror = () => reject(reader.error);
      reader.readAsDataURL(file);
    });
  }
}
