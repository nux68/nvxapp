import { Component, ChangeDetectionStrategy, Input, OnInit } from '@angular/core';
import { ModalController } from '@ionic/angular';
import { ButtonItem, UserInterfaceService } from '../../../../Utility/infrastructure/user-interface.service';

/*
 Dialog generico di selezione singola di un record di un elenco, comune a tutti gli applicativi (utenti, aziende, clienti, causali,
 documenti, ...), nello stile di DipSelectorModalComponent. Non conosce nessuna tabella: chi lo apre passa
 l'elenco gia' pronto e gia' ordinato (items) e il record aperto (preselected), e riceve l'id scelto.
   - items      : voci { id, descrizione, dettaglio? } nell'ordine da mostrare (l'ordine NON viene cambiato);
                  "dettaglio" e' la seconda riga (es. il codice);
   - preselected: id del record aperto, evidenziato con la spunta;
   - title      : titolo del dialog (gia' tradotto).
 La ricerca testuale cerca in descrizione e dettaglio. Un tocco sceglie e chiude.
 Esito con onWillDismiss/onDidDismiss: role 'confirm' e data RecordSelectorResult; role 'cancel' se annullato.
 Uso tipico (vedi RecordNavigazione):
   const modal = await modalCtrl.create({ component: RecordSelectorModalComponent, componentProps: { title, items, preselected: id } });
   await modal.present();
   const { data, role } = await modal.onWillDismiss<RecordSelectorResult>();
*/

export type RecordSelectorId = number | string;

/** voce dell'elenco: "dettaglio" e' la seconda riga (es. il codice) */
export interface RecordSelectorItem {
  id: RecordSelectorId;
  descrizione: string;
  dettaglio?: string | null;
}

export interface RecordSelectorResult {
  id: RecordSelectorId;
}

interface RecordDisplayItem extends RecordSelectorItem {
  label: string;
  initials: string;
}

@Component({
  selector: 'app-record-selector-modal',
  templateUrl: './record-selector-modal.component.html',
  styleUrls: ['./record-selector-modal.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class RecordSelectorModalComponent implements OnInit {

  @Input() title: string = '';
  @Input() items: RecordSelectorItem[] = [];
  @Input() preselected: RecordSelectorId | null = null;

  public searchText: string = '';
  public filtered: RecordDisplayItem[] = [];
  public buttonbar: ButtonItem[] = [];
  private all: RecordDisplayItem[] = [];

  constructor(private modalCtrl: ModalController,
              private userInterfaceService: UserInterfaceService) {}

  ngOnInit() {
    this.all = (this.items ?? []).map(i => {
      const label = (i.descrizione ?? '').trim() || String(i.dettaglio ?? i.id);
      const parole = label.split(/\s+/).filter(p => !!p);
      return {
        ...i,
        label,
        initials: ((parole[0]?.charAt(0) ?? '') + (parole[1]?.charAt(0) ?? '')).toUpperCase() || '?'
      };
    });
    this.applyFilter();

    const btnAnnulla = this.userInterfaceService.Btn_Annulla;
    btnAnnulla.event = () => this.cancel();
    this.buttonbar = [btnAnnulla];
  }

  public onSearchChange(): void {
    this.applyFilter();
  }

  private applyFilter(): void {
    const q = this.searchText.toLowerCase().trim();
    this.filtered = q.length === 0
      ? [...this.all]
      : this.all.filter(i => i.label.toLowerCase().includes(q) || (i.dettaglio ?? '').toLowerCase().includes(q));
  }

  public isSelected(id: RecordSelectorId): boolean {
    return this.preselected !== null && this.preselected === id;
  }

  public select(id: RecordSelectorId): void {
    const result: RecordSelectorResult = { id };
    this.modalCtrl.dismiss(result, 'confirm');
  }

  public cancel(): void {
    this.modalCtrl.dismiss(null, 'cancel');
  }
}
