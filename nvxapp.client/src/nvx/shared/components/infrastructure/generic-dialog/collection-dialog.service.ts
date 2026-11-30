import { Injectable, TemplateRef } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import { GenericDialogService } from './generic-dialog.service';
import { ButtonItem, UserInterfaceService } from '../../../../Utility/infrastructure/user-interface.service';

@Injectable({
  providedIn: 'root'
})
export class CollectionDialogService {

  constructor(private genericDialogService: GenericDialogService,
              private userInterfaceService: UserInterfaceService,
              private transloco: TranslocoService)
  {
  }

  public async ConfirmCancelDialog(message: string| TemplateRef<any> = this.transloco.translate('common.dialog.confirmMessage')):Promise<any> {

    let TMP_buttonbar: ButtonItem[] = [];

    let btn_conferma = this.userInterfaceService.Btn_Conferma;
    btn_conferma.event = () => { return true; }
    let btn_annulla = this.userInterfaceService.Btn_Annulla;
    btn_annulla.event = () => { return false; }

    TMP_buttonbar.push(btn_conferma);
    TMP_buttonbar.push(btn_annulla);

    const result = await this.genericDialogService.show({
      title: this.transloco.translate('common.dialog.confirmTitle'),
      message: message,
      buttons: TMP_buttonbar
    });

    return result;

  }

  /**
   * Modifiche non salvate (dialog standard della solution, GenericDialogComponent): Salva / Non salvare / Annulla.
   * canSave = false: niente "Salva" (chi chiama non sa salvare). Restituisce la scelta; chiusura senza scelta = 'cancel'.
   */
  public async UnsavedChangesDialog(canSave: boolean = true,
                                    message: string | TemplateRef<any> = this.transloco.translate('common.dialog.unsavedMessage')): Promise<UnsavedChangesChoice> {

    const buttons: ButtonItem[] = [];

    if (canSave) {
      const btn_salva = new ButtonItem(this.transloco.translate('common.buttons.save'), 'save-outline', 'primary', false, () => 'save');
      btn_salva.main = true;
      buttons.push(btn_salva);
    }

    const btn_nonSalvare = new ButtonItem(this.transloco.translate('common.buttons.discard'), 'trash-outline', 'warning', false, () => 'discard');
    buttons.push(btn_nonSalvare);

    const btn_annulla = this.userInterfaceService.Btn_Annulla;
    btn_annulla.event = () => 'cancel';
    buttons.push(btn_annulla);

    const result = await this.genericDialogService.show({
      title: this.transloco.translate('common.dialog.unsavedTitle'),
      message: message,
      buttons: buttons
    });

    return result === 'save' || result === 'discard' ? result : 'cancel';
  }

}

/** scelta del dialog delle modifiche non salvate */
export type UnsavedChangesChoice = 'save' | 'discard' | 'cancel';
