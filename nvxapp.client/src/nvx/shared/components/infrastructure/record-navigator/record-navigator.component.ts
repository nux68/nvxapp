import { Component, ChangeDetectionStrategy, computed, inject, input, output, signal } from '@angular/core';
import { AlertController, IonButton, IonIcon } from '@ionic/angular';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { ButtonItem, UserInterfaceService } from '../../../../Utility/infrastructure/user-interface.service';
import { HoverPopupDirective } from '../hover-popup/hover-popup.directive';
import { NvxActionsMenuComponent } from '../nvx-actions-menu/nvx-actions-menu.component';

/** identificativo di un record navigabile (es. idAspNetUsers di un dipendente) */
export type RecordNavigatorId = string | number;

/** azione che ha prodotto lo spostamento */
export type RecordNavigatorAction = 'previous' | 'next' | 'goto';

/** richiesta di spostamento emessa dal navigatore: chi lo usa carica il record indicato */
export interface RecordNavigatorEvent {
  action: RecordNavigatorAction;
  id: RecordNavigatorId;
  /** posizione del nuovo record nell'elenco */
  index: number;
}

/*
 Navigazione tra i record di un elenco (indietro / avanti / vai a), generica e riusabile in qualsiasi pagina di modifica.
 Non conosce ne' i dati ne' gli applicativi: riceve
   - ids      : gli id dei record nell'ordine di navigazione (lo stesso ordine dell'elenco del dialog di selezione);
   - currentId: il record aperto;
   - pick     : funzione che apre il dialog di selezione e restituisce l'id scelto (null/undefined se annullato):
                e' il dialog standard del chiamante (es. DipSelectorModalComponent per i dipendenti).
 Il componente non carica nulla: emette (navigate) e il chiamante cambia record.
 Modifiche non salvate (due modi, in alternativa):
   - isDirty + save: se isDirty() e' vero, prima di navigare si chiede Salva / Non salvare / Annulla;
     Salva chiama save() (Promise<boolean>: true = salvato) e naviga solo se riuscito;
   - beforeNavigate: hook asincrono che decide da solo (true = si puo' navigare); se presente ha la precedenza.
 Il primo record disabilita "indietro", l'ultimo "avanti".
 Posizionamento: dentro <app-page-buttonbar> (viene proiettato accanto a conferma e annulla) oppure ovunque nella pagina.
   <app-page-buttonbar [buttonbar]="buttonbar">
     <app-record-navigator [ids]="ids" [currentId]="id" [pick]="apriDialog" [isDirty]="modificato" [save]="salva"
       (navigate)="vai($event)"></app-record-navigator>
   </app-page-buttonbar>
 Desktop: tre pulsanti rotondi con la sola icona (testo nel popup al passaggio del mouse).
 Mobile: un solo pulsante a tre puntini con le tre scelte.
*/
@Component({
  selector: 'app-record-navigator',
  templateUrl: './record-navigator.component.html',
  styleUrls: ['./record-navigator.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
  imports: [IonButton, IonIcon, HoverPopupDirective, NvxActionsMenuComponent, TranslocoPipe]
})
export class RecordNavigatorComponent {

  /** id dei record nell'ordine di navigazione */
  readonly ids = input<RecordNavigatorId[]>([]);
  /** record aperto; se non e' nell'elenco indietro e avanti restano disabilitati */
  readonly currentId = input<RecordNavigatorId | null | undefined>(null);
  /** apre il dialog di selezione e restituisce l'id scelto (null/undefined = annullato) */
  readonly pick = input<(() => Promise<RecordNavigatorId | null | undefined>) | null>(null);
  /** true se ci sono modifiche non salvate (da usare con save) */
  readonly isDirty = input<(() => boolean) | null>(null);
  /** salva le modifiche; true = salvato, false = non salvato (la navigazione si ferma) */
  readonly save = input<(() => Promise<boolean>) | null>(null);
  /** alternativa a isDirty/save: decide la pagina se si puo' lasciare il record (true = si') */
  readonly beforeNavigate = input<(() => boolean | Promise<boolean>) | null>(null);
  /** disabilita tutti i comandi (es. caricamento in corso) */
  readonly disabled = input(false);

  /** il chiamante carica il record indicato */
  readonly navigate = output<RecordNavigatorEvent>();

  readonly ui = inject(UserInterfaceService);
  private readonly transloco = inject(TranslocoService);
  private readonly alertCtrl = inject(AlertController);

  private readonly busy = signal(false);

  readonly index = computed(() => {
    const cur = this.currentId();
    return cur == null ? -1 : this.ids().indexOf(cur);
  });
  readonly canPrevious = computed(() => !this.disabled() && !this.busy() && this.index() > 0);
  readonly canNext = computed(() => !this.disabled() && !this.busy() && this.index() >= 0 && this.index() < this.ids().length - 1);
  readonly canGoTo = computed(() => !this.disabled() && !this.busy() && !!this.pick() && this.ids().length > 0);

  get textPrevious(): string { return this.transloco.translate('components.recordNavigator.previous'); }
  get textNext(): string { return this.transloco.translate('components.recordNavigator.next'); }
  get textGoTo(): string { return this.transloco.translate('components.recordNavigator.goTo'); }

  /** le tre scelte nel menu a tre puntini (mobile) */
  readonly menuButtons = computed<ButtonItem[]>(() => [
    new ButtonItem(this.textPrevious, 'chevron-back-outline', 'medium', !this.canPrevious(), () => this.goPrevious()),
    new ButtonItem(this.textNext, 'chevron-forward-outline', 'medium', !this.canNext(), () => this.goNext()),
    new ButtonItem(this.textGoTo, 'people-outline', 'medium', !this.canGoTo(), () => this.goTo())
  ]);

  async goPrevious(): Promise<void> {
    if (this.canPrevious())
      await this.move('previous', this.index() - 1);
  }

  async goNext(): Promise<void> {
    if (this.canNext())
      await this.move('next', this.index() + 1);
  }

  async goTo(): Promise<void> {
    const pick = this.pick();
    if (!this.canGoTo() || !pick)
      return;
    this.busy.set(true);
    let id: RecordNavigatorId | null | undefined;
    try {
      id = await pick();
    } finally {
      this.busy.set(false);
    }
    if (id == null || id === this.currentId())
      return;
    const index = this.ids().indexOf(id);
    if (index >= 0)
      await this.move('goto', index);
  }

  private async move(action: RecordNavigatorAction, index: number): Promise<void> {
    this.busy.set(true);
    try {
      if (!(await this.canLeave()))
        return;
      this.navigate.emit({ action, id: this.ids()[index], index });
    } finally {
      this.busy.set(false);
    }
  }

  /** true se si puo' lasciare il record corrente: nessuna modifica, oppure salvate/scartate su richiesta */
  private async canLeave(): Promise<boolean> {
    const hook = this.beforeNavigate();
    if (hook)
      return await hook();
    const dirty = this.isDirty();
    if (!dirty || !dirty())
      return true;

    const scelta = await this.askUnsaved();
    if (scelta === 'discard')
      return true;
    if (scelta === 'save') {
      const save = this.save();
      return save ? await save() : false;
    }
    return false;
  }

  private async askUnsaved(): Promise<'save' | 'discard' | 'cancel'> {
    const t = (k: string) => this.transloco.translate('components.recordNavigator.unsaved.' + k);
    const buttons: { text: string, role: string }[] = [];
    if (this.save())
      buttons.push({ text: t('save'), role: 'save' });
    buttons.push({ text: t('discard'), role: 'discard' }, { text: t('cancel'), role: 'cancel' });
    const alert = await this.alertCtrl.create({ header: t('title'), message: t('message'), buttons, backdropDismiss: false });
    await alert.present();
    const { role } = await alert.onDidDismiss();
    return role === 'save' || role === 'discard' ? role : 'cancel';
  }
}
