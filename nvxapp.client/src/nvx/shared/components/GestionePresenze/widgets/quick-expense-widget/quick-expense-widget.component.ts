import { Component, ChangeDetectionStrategy } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { IonSpinner, ModalController } from '@ionic/angular';
import { TranslocoPipe } from '@jsverse/transloco';
import { GenericRequest } from '../../../../../ClientServer-Service/ModelsBase/generic-request';
import { DipGGNotaSpesaService } from '../../../../../ClientServer-Service/GestionePresenze/Dip_GG_NotaSpesa/dip-gg-nota-spesa.service';
import { Dip_GG_NotaSpesa_Mese4Widget_InModel, Dip_GG_NotaSpesa_Mese4Widget_OutModel } from '../../../../../ClientServer-Service/GestionePresenze/Dip_GG_NotaSpesa/Models/dip-gg-nota-spesa-model';
import { QuickExpenseDialogComponent } from '../../quick-expense-dialog/quick-expense-dialog.component';

/*
 Widget "Spesa veloce" (Presenze, ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OCR.md §7), nello stile del widget delle richieste:
 totale delle proprie spese del mese e quanto e' ancora in attesa di approvazione (escluse annullate e rifiutate).
 Un clic sui numeri o sul link apre la finestra di acquisizione dello scontrino e di inserimento semplificato
 (QuickExpenseDialogComponent); dopo un invio i numeri si aggiornano.
*/
@Component({
  selector: 'app-quick-expense-widget',
  templateUrl: './quick-expense-widget.component.html',
  styleUrls: ['./quick-expense-widget.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  imports: [IonSpinner, TranslocoPipe, CurrencyPipe]
})
export class QuickExpenseWidgetComponent {

  public caricamento = true;
  public dati: Dip_GG_NotaSpesa_Mese4Widget_OutModel | null = null;

  constructor(private dipGGNotaSpesaService: DipGGNotaSpesaService,
              private modalCtrl: ModalController) {
    this.carica();
  }

  private carica(): void {
    this.dipGGNotaSpesaService.Mese4Widget(new GenericRequest<Dip_GG_NotaSpesa_Mese4Widget_InModel>(Dip_GG_NotaSpesa_Mese4Widget_InModel)).subscribe({
      next: res => {
        this.dati = res.success && res.data ? res.data : null;
        this.caricamento = false;
      },
      error: () => this.caricamento = false
    });
  }

  /** stato di approvazione delle spese del mese: tutte approvate, nessuna, in parte; null senza spese */
  public get stato(): 'tutte' | 'nessuna' | 'parte' | null {
    if (!this.dati || this.dati.totale <= 0) return null;
    if (this.dati.inAttesa <= 0) return 'tutte';
    if (this.dati.approvato <= 0) return 'nessuna';
    return 'parte';
  }

  /** mese corrente come data (per il nome del mese) */
  public get meseCorrente(): Date {
    return new Date();
  }

  public async apri(): Promise<void> {
    const modal = await this.modalCtrl.create({ component: QuickExpenseDialogComponent });
    await modal.present();
    const esito = await modal.onDidDismiss();
    if (esito.data === true)
      this.carica();
  }
}
