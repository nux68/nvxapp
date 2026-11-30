import { Component, ChangeDetectionStrategy, Input, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { IonContent, IonHeader, IonIcon, IonItem, IonLabel, IonList, IonSearchbar, IonTitle, IonToolbar, ModalController } from '@ionic/angular';
import { ButtonItem, UserInterfaceService } from '../../../../Utility/infrastructure/user-interface.service';
import { SharedComponentInfrastructureModule } from '../../../shared-component-infrastructure.module';

/*
 Dialog generico di selezione singola di un record di una tabella di parametri (giustificativi, causali, festivita',
 tipi spesa, formule, ...), nello stile di DipSelectorModalComponent. Non conosce nessuna tabella: chi lo apre passa
 l'elenco gia' pronto e gia' ordinato (items) e il record aperto (preselected), e riceve l'id scelto.
   - items      : voci { id, descrizione, dettaglio? } nell'ordine da mostrare (l'ordine NON viene cambiato);
                  "dettaglio" e' la seconda riga (es. il codice);
   - preselected: id del record aperto, evidenziato con la spunta;
   - title      : titolo del dialog (gia' tradotto).
 La ricerca testuale cerca in descrizione e dettaglio. Un tocco sceglie e chiude.
 Esito con onWillDismiss/onDidDismiss: role 'confirm' e data ParametroSelectorResult; role 'cancel' se annullato.
 Uso tipico (vedi ParametroNavigazione):
   const modal = await modalCtrl.create({ component: ParametroSelectorModalComponent, componentProps: { title, items, preselected: id } });
   await modal.present();
   const { data, role } = await modal.onWillDismiss<ParametroSelectorResult>();
*/

export type ParametroSelectorId = number | string;

/** voce dell'elenco: "dettaglio" e' la seconda riga (es. il codice) */
export interface ParametroSelectorItem {
  id: ParametroSelectorId;
  descrizione: string;
  dettaglio?: string | null;
}

export interface ParametroSelectorResult {
  id: ParametroSelectorId;
}

interface ParametroDisplayItem extends ParametroSelectorItem {
  label: string;
  initials: string;
}

@Component({
  selector: 'app-parametro-selector-modal',
  templateUrl: './parametro-selector-modal.component.html',
  styleUrls: ['./parametro-selector-modal.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
  imports: [FormsModule, IonContent, IonHeader, IonIcon, IonItem, IonLabel, IonList, IonSearchbar, IonTitle, IonToolbar, SharedComponentInfrastructureModule]
})
export class ParametroSelectorModalComponent implements OnInit {

  @Input() title: string = '';
  @Input() items: ParametroSelectorItem[] = [];
  @Input() preselected: ParametroSelectorId | null = null;

  public searchText: string = '';
  public filtered: ParametroDisplayItem[] = [];
  public buttonbar: ButtonItem[] = [];
  private all: ParametroDisplayItem[] = [];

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

  public isSelected(id: ParametroSelectorId): boolean {
    return this.preselected !== null && this.preselected === id;
  }

  public select(id: ParametroSelectorId): void {
    const result: ParametroSelectorResult = { id };
    this.modalCtrl.dismiss(result, 'confirm');
  }

  public cancel(): void {
    this.modalCtrl.dismiss(null, 'cancel');
  }
}
