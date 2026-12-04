import { Component, ChangeDetectionStrategy } from '@angular/core';
import { IonButton, IonIcon, ModalController } from '@ionic/angular';
import { TranslocoPipe } from '@jsverse/transloco';
import { QuickExpenseDialogComponent } from '../../quick-expense-dialog/quick-expense-dialog.component';

/*
 Widget "Spesa veloce" (Presenze, ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OCR.md §7): solo un bottone, che apre la finestra di
 acquisizione dello scontrino e di inserimento semplificato della spesa (QuickExpenseDialogComponent).
*/
@Component({
  selector: 'app-quick-expense-widget',
  templateUrl: './quick-expense-widget.component.html',
  styleUrls: ['./quick-expense-widget.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  imports: [IonButton, IonIcon, TranslocoPipe]
})
export class QuickExpenseWidgetComponent {

  constructor(private modalCtrl: ModalController) { }

  public async apri(): Promise<void> {
    const modal = await this.modalCtrl.create({ component: QuickExpenseDialogComponent });
    await modal.present();
  }
}
