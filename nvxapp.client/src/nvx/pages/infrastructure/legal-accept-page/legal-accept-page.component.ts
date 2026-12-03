import { Component, ChangeDetectionStrategy } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { NavController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { Observable, catchError, map, of } from 'rxjs';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { AuthService } from '../../../Utility/infrastructure/auth.service';
import { LegalService } from '../../../Utility/infrastructure/legal.service';
import { legalUrl } from '../../../Utility/infrastructure/legal-documents';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { LegalAcceptanceService } from '../../../ClientServer-Service/Infrastructure/Legal/legal-acceptance.service';
import {
  LegalAcceptPutInModel, LegalDocumentVersionModel, LegalPendingMode, LegalPendingModel
} from '../../../ClientServer-Service/Infrastructure/Legal/Models/legal-acceptance-model';
import { SHOWCASE_AFTER_LOGIN } from '../../RoleGuard/infrastructure/showcase-guard';

/** una casella per documento (nome del controllo = id del documento) */
export class LegalAcceptModel {
  public terms: boolean = false;
  public privacy: boolean = false;
  public dpa: boolean = false;
}

/*
 Accettazione dei documenti legali al primo accesso (ANALISI_INFRASTRUCTURE_LANCIO_BETA.md, BETA64 e BETA65). Vi porta legalAcceptanceGuard
 quando UserLoad indica documenti in sospeso:
   - amministratore dell'azienda (CompanyPowerAdmin), dopo la registrazione di un'azienda creata dai menu o dopo un cambio di versione:
     accettazione di Condizioni d'uso, DPA (a nome dell'azienda) e presa visione dell'informativa;
   - ogni altro utente di un'azienda: presa visione dell'informativa privacy (non e' un consenso).
 Ogni documento ha il collegamento al testo (/legal/<id>) e la sua casella; un solo Conferma (abilitato quando tutte le caselle dei documenti
 richiesti sono spuntate) e un solo Annulla, che porta all'uscita. Il client rimanda la versione che ha mostrato: il server salva la sua e rifiuta
 se nel frattempo il documento e' cambiato.
*/
@Component({
  selector: 'app-legal-accept-page',
  templateUrl: './legal-accept-page.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class LegalAcceptPageComponent extends BasePageConfirmCancelComponent<LegalAcceptModel> {

  public pending: LegalPendingModel | null = null;
  public readonly Mode = LegalPendingMode;

  constructor(protected override navCtrl: NavController,
              protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              private authService: AuthService,
              private legalAcceptanceService: LegalAcceptanceService,
              public legalService: LegalService,
              private transloco: TranslocoService) {
    super(navCtrl, userInterfaceService, fb);
    this.btnCancel.text = this.transloco.translate('pages.legalAccept.exit');
    this.btnCancel.image = 'log-out-outline';
  }

  get Title(): string { return this.transloco.translate('pages.legalAccept.title'); }

  get EditForm(): FormGroup {
    return this.fb.group({
      terms: [false],
      privacy: [false],
      dpa: [false]
    });
  }

  LoadData = (): Observable<LegalAcceptModel | null> => {
    this.pending = this.authService.LegalPending;
    if (this.pending == null) {
      // niente da accettare (pagina aperta a mano): alla pagina iniziale
      this.navCtrl.navigateRoot(SHOWCASE_AFTER_LOGIN);
      return of(new LegalAcceptModel());
    }
    // le caselle dei documenti richiesti vanno spuntate; le altre non contano
    const richiesti = this.pending.documents.map(d => d.id);
    for (const nome of ['terms', 'privacy', 'dpa']) {
      const control = this._editForm.controls[nome];
      if (richiesti.includes(nome)) {
        control.enable({ emitEvent: false });
        control.setValidators(Validators.requiredTrue);
      } else {
        control.clearValidators();
        control.disable({ emitEvent: false });
      }
      control.updateValueAndValidity({ emitEvent: false });
    }
    return of(new LegalAcceptModel());
  };

  SaveData = (editModel: LegalAcceptModel): Observable<boolean> => {
    if (this.pending == null)
      return of(false);
    const request = new GenericRequest<LegalAcceptPutInModel>(LegalAcceptPutInModel);
    request.data.documents = this.pending.documents.map(d => Object.assign(new LegalDocumentVersionModel(), d));
    return this.legalAcceptanceService.LegalAcceptPut(request).pipe(
      map(res => {
        if (!res.success || !res.data)
          return false;
        this.authService.setLegalPending(res.data.pending);
        return true;
      }),
      catchError(error => {
        console.error('Errore durante la chiamata API:', error);
        return of(false);
      })
    );
  };

  // salvato: se non resta niente da accettare si entra nell'app, altrimenti si resta sulla pagina con quello che manca
  override AfterSave(saved: boolean): void {
    if (!saved)
      return;
    if (this.authService.LegalPending == null)
      this.navCtrl.navigateRoot(SHOWCASE_AFTER_LOGIN);
    else
      this.ionViewWillEnter();
  }

  // Annulla: non si puo' usare l'app senza accettare, si esce
  override ButtonCancelClickEv = (param: object) => {
    this.navCtrl.navigateForward('/logout');
  };

  /** apre il testo del documento (si torna alla pagina con il pulsante Indietro) */
  public apri(id: string): void {
    this.navCtrl.navigateForward(legalUrl(id));
  }

  public titleOf(id: string): string { return this.transloco.translate('legal.pages.' + id); }

  public updatedOf(doc: LegalDocumentVersionModel): string { return this.legalService.formatDate(doc.updated); }

  /** testo della casella: accettazione (condizioni, DPA) oppure presa visione (informativa) */
  public checkLabel(id: string): string {
    const accettazione = this.pending?.mode === LegalPendingMode.Acceptance && id !== 'privacy';
    return this.transloco.translate((accettazione ? 'pages.legalAccept.accept.' : 'pages.legalAccept.read.') + id);
  }
}
