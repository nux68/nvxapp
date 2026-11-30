import { Component, ChangeDetectionStrategy } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { ModalController, NavController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { Observable, catchError, map, of } from 'rxjs';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { DocumentManagementService } from '../../../ClientServer-Service/DocumentManagement/document-management.service';
import { DocTipoModel, DocTipoPutInModel, DocEmptyInModel } from '../../../ClientServer-Service/DocumentManagement/Models/doc-model';
import { RecordNavigazione } from '../../../Utility/infrastructure/record-navigazione';

@Component({
  selector: 'app-doc-type-edit-page',
  templateUrl: './doc-type-edit-page.component.html',
  styleUrls: ['./doc-type-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class DocTypeEditPageComponent extends BasePageConfirmCancelComponent<DocTipoModel> {

  /** navigazione tra i record (stesso ordine della pagina elenco) */
  public readonly nav: RecordNavigazione;

  public setup: any = history.state?.setup ?? null;

  constructor(protected override navCtrl: NavController,
              protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              private service: DocumentManagementService,
              private modalCtrl: ModalController,
              private transloco: TranslocoService) {
    super(navCtrl, userInterfaceService, fb);
    this.nav = new RecordNavigazione({
      modalCtrl, transloco: this.transloco,
      titolo: 'documents.pages.typeEdit.navTitle',
      loadItems: () => this.service.SetupGet(new GenericRequest<DocEmptyInModel>(DocEmptyInModel)).pipe(
        map(res => res.success && res.data ? res.data.tipi.map(x => ({ id: x.id, descrizione: x.descrizione, dettaglio: x.codice })) : [])),
      form: () => this._editForm, model: () => this._editModel,
      save: () => this.ButtonConfirmClickEv({}),
      reload: () => this.ionViewWillEnter()
    });
  }

  override ionViewWillEnter() {
    this.nav.enter();
    super.ionViewWillEnter();
  }

  get Title(): string { return this.transloco.translate('documents.pages.typeEdit.title'); }

  get EditForm(): FormGroup {
    return this.fb.group({
      codice: [null, [Validators.required, Validators.maxLength(20)]],
      descrizione: [null, [Validators.required, Validators.maxLength(100)]],
      categoria: [1, [Validators.required]],
      tipoInvio: [0],
      anniConservazione: [null, [Validators.min(1)]],
      haScadenza: [false],
      presaVisioneRichiesta: [false],
      firmaRichiesta: [false],
      haCompetenza: [false],
      ordine: [0],
      active: [true],
    });
  }

  LoadData = (): Observable<DocTipoModel | null> => {
    const id = history.state?.id;
    if (!id)
      return of(history.state?.item ?? new DocTipoModel());
    // record esistente: riletto dal server (anche dopo un cambio di record con il navigatore)
    return this.service.SetupGet(new GenericRequest<DocEmptyInModel>(DocEmptyInModel)).pipe(
      map(res => {
        this.setup = res.data ?? this.setup;
        const x = res.data?.tipi.find(t => t.id === id);
        return x ? { ...x } : (history.state?.item ?? null);
      }),
      catchError(() => of(history.state?.item ?? null)),
      this.nav.afterLoad()
    );
  };

  SaveData = (editModel: DocTipoModel): Observable<boolean> => {
    const request = new GenericRequest<DocTipoPutInModel>(DocTipoPutInModel);
    request.data.tipo = { ...editModel, anniConservazione: editModel.anniConservazione ? Number(editModel.anniConservazione) : null, ordine: Number(editModel.ordine) || 0 };
    return this.service.TipoPut(request).pipe(
      map(res => res.success),
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return of(false);
      })
    );
  };

  // in caso di errore si resta sulla pagina
  override AfterSave(saved: boolean): void {
    if (this.nav.handleAfterSave(saved))
      return;
    if (saved)
      this.navCtrl.back();
  }
}
