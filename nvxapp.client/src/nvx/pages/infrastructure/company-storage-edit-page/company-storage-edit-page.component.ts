import { Component, ChangeDetectionStrategy } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { ModalController, NavController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { Observable, catchError, map, of } from 'rxjs';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { StorageService } from '../../../ClientServer-Service/Infrastructure/Storage/storage.service';
import { CompanyStorageListInModel, CompanyStorageModel, CompanyStoragePutInModel, bytesToMB } from '../../../ClientServer-Service/Infrastructure/Storage/Models/storage-model';

import { RecordNavigazione } from '../../../Utility/infrastructure/record-navigazione';

/*
 Spazio di un'azienda (SuperUser, DealerPowerAdmin del centro): soglia di avviso propria dell'azienda, facoltativa
 (vuota = predefinita). La quota non si cambia qui: e' quella della licenza Documentale (illimitata con le licenze spente,
 zero e caricamenti bloccati senza licenza).
 La pagina elenco passa l'azienda nello stato (companyStorage); per la navigazione tra le aziende (stesso ordine dell'elenco:
 per spazio usato decrescente, poi azienda) l'elenco letto dal server fa da fonte dei record.
*/
@Component({
  selector: 'app-company-storage-edit-page',
  templateUrl: './company-storage-edit-page.component.html',
  styleUrls: ['./company-storage-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class CompanyStorageEditPageComponent extends BasePageConfirmCancelComponent<CompanyStorageModel> {

  /** navigazione tra le aziende (stesso ordine della pagina elenco) */
  public readonly nav: RecordNavigazione;
  /** aziende dell'ultima lettura dell'elenco: i record navigati arrivano da qui (stesso oggetto: un salvataggio lo aggiorna) */
  private elenco: CompanyStorageModel[] = [];

  constructor(protected override navCtrl: NavController,
              protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              private storageService: StorageService,
              private modalCtrl: ModalController,
              private transloco: TranslocoService) {
    super(navCtrl, userInterfaceService, fb);
    this.nav = new RecordNavigazione({
      modalCtrl, transloco: this.transloco,
      titolo: 'components.recordSelectorModal.titoli.spazio',
      loadItems: () => this.storageService.CompanyStorageList(new GenericRequest<CompanyStorageListInModel>(CompanyStorageListInModel)).pipe(
        map(res => {
          this.elenco = res.success && res.data ? res.data.companyStorage : [];
          return [...this.elenco]
            .sort((a, b) => b.usedPercent - a.usedPercent || a.azienda.localeCompare(b.azienda))
            .map(x => ({ id: x.idCompany, descrizione: x.azienda ?? '', dettaglio: [x.studio, x.pacchetto].filter(v => !!v).join(' - ') }));
        })),
      form: () => this._editForm, model: () => this._editModel,
      save: () => this.ButtonConfirmClickEv({}),
      reload: () => this.ionViewWillEnter()
    });
  }

  override ionViewWillEnter() {
    // l'azienda arriva nello stato come oggetto: si aggiunge l'id, da cui parte la navigazione
    const aziendaIniziale: CompanyStorageModel | undefined = history.state?.companyStorage;
    if (aziendaIniziale && !history.state.id)
      history.replaceState({ ...history.state, id: aziendaIniziale.idCompany }, '');
    this.nav.enter();
    super.ionViewWillEnter();
  }

  get Title(): string { return this.transloco.translate('pages.companyStorageEdit.title'); }

  get Used(): string {
    const c = this._editModel;
    if (!c)
      return '';
    if (c.senzaLicenza)
      return this.transloco.translate('pages.companyStorageEdit.usedNoLicense', { used: bytesToMB(c.usedBytes), files: c.fileCount });
    return c.illimitato
      ? this.transloco.translate('pages.companyStorageEdit.usedUnlimited', { used: bytesToMB(c.usedBytes), files: c.fileCount })
      : this.transloco.translate('pages.companyStorageEdit.used', { used: bytesToMB(c.usedBytes), quota: c.quotaMB.toLocaleString(), percent: c.usedPercent, files: c.fileCount });
  }

  get EditForm(): FormGroup {
    return this.fb.group({
      warningPercentAzienda: [null, [Validators.min(1), Validators.max(99)]],
    });
  }

  LoadData = (): Observable<CompanyStorageModel | null> => {
    const state = history.state;
    // dopo uno spostamento l'azienda e' quella dell'elenco; all'apertura (elenco non ancora letto) quella dello stato
    const item: CompanyStorageModel | undefined = (state?.id ? this.elenco.find(c => String(c.idCompany) === String(state.id)) : undefined)
                                                  ?? state?.companyStorage;
    return of(item ?? null).pipe(this.nav.afterLoad());
  };

  SaveData = (editModel: CompanyStorageModel): Observable<boolean> => {
    const request = new GenericRequest<CompanyStoragePutInModel>(CompanyStoragePutInModel);
    request.data = {
      idCompany: editModel.idCompany,
      warningPercent: editModel.warningPercentAzienda ? Number(editModel.warningPercentAzienda) : null
    };
    return this.storageService.CompanyStoragePut(request).pipe(
      map(res => res.success),
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return of(false);
      })
    );
  };

  override AfterSave(saved: boolean): void {
    if (this.nav.handleAfterSave(saved))
      return;
    if (saved)
      this.navCtrl.back();
  }
}
