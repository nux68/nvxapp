import { Component, Input, ChangeDetectionStrategy } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import { ModalController } from '@ionic/angular';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Observable, of } from 'rxjs';
import { UserInterfaceService } from '../../../../Utility/infrastructure/user-interface.service';
import { BaseDialogConfirmCancelComponent } from '../../../../pages/_BASE/base-dialog-confirm-cancel/base-dialog-confirm-cancel.component';

/** dati del dialog: nota facoltativa dell'HR (motivo dell'annullamento) */
export class AnnullaRichiestaDialogModel {
  nota: string | null = null;
}

export const ANNULLA_RICHIESTA_NOTA_MAX = 500;

/*
 Annullamento da parte dell'HR di una richiesta gia' approvata (calendario HR): mostra la richiesta e chiede la nota
 facoltativa. Alla conferma restituisce (ruolo 'confirm') la nota; la pagina chiama il server, che crea la revoca
 auto-approvata e avvisa il dipendente con la nota.
*/
@Component({
  selector: 'app-annulla-richiesta-dialog',
  templateUrl: './annulla-richiesta-dialog.component.html',
  styleUrls: ['./annulla-richiesta-dialog.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class AnnullaRichiestaDialogComponent extends BaseDialogConfirmCancelComponent<AnnullaRichiestaDialogModel> {

  /** descrizione della richiesta da annullare (es. "Ferie del 12/12/2026") */
  @Input() descrizione: string = '';

  public readonly notaMax = ANNULLA_RICHIESTA_NOTA_MAX;
  private readonly model = new AnnullaRichiestaDialogModel();

  constructor(protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              protected override modalCtrl: ModalController,
              private transloco: TranslocoService) {
    super(userInterfaceService, fb, modalCtrl);
  }

  get Title(): string { return this.transloco.translate('attendance.components.annullaRichiestaDialog.title'); }

  get EditForm(): FormGroup {
    return this.fb.group({
      nota: [null, [Validators.maxLength(ANNULLA_RICHIESTA_NOTA_MAX)]],
    });
  }

  LoadData = (): Observable<AnnullaRichiestaDialogModel> => of(this.model);

  SaveData = (editModel: AnnullaRichiestaDialogModel): Observable<AnnullaRichiestaDialogModel> => of(this._editModel ?? this.model);
}
