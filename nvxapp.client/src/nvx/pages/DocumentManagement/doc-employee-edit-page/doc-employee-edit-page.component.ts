import { Component, ChangeDetectionStrategy } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { ModalController, NavController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { Observable, catchError, map, of } from 'rxjs';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { DocumentManagementService } from '../../../ClientServer-Service/DocumentManagement/document-management.service';
import { DocDipendenteModel, DocDipendentePutInModel, DocEmptyInModel } from '../../../ClientServer-Service/DocumentManagement/Models/doc-model';
import { RecordNavigazione } from '../../../Utility/infrastructure/record-navigazione';

@Component({
  selector: 'app-doc-employee-edit-page',
  templateUrl: './doc-employee-edit-page.component.html',
  styleUrls: ['./doc-employee-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class DocEmployeeEditPageComponent extends BasePageConfirmCancelComponent<DocDipendenteModel> {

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
      titolo: 'documents.pages.employeeEdit.navTitle',
      loadItems: () => this.service.SetupGet(new GenericRequest<DocEmptyInModel>(DocEmptyInModel)).pipe(
        map(res => res.success && res.data
          ? res.data.dipendenti
              .filter(x => x.attivo || history.state?.showDisabled || String(x.id) === String(history.state?.id))
              .map(x => ({ id: x.id, descrizione: x.nominativo, dettaglio: x.codiceFiscale ?? undefined }))
          : [])),
      form: () => this._editForm, model: () => this._editModel,
      save: () => this.ButtonConfirmClickEv({}),
      reload: () => this.ionViewWillEnter()
    });
  }

  override ionViewWillEnter() {
    this.nav.enter();
    super.ionViewWillEnter();
  }

  get Title(): string { return this.transloco.translate('documents.pages.employeeEdit.title'); }

  get EditForm(): FormGroup {
    return this.fb.group({
      cognome: [null, [Validators.maxLength(100)]],
      nome: [null, [Validators.maxLength(100)]],
      codiceFiscale: [null, [Validators.maxLength(16)]],
      matricola: [null, [Validators.maxLength(20)]],
      email: [null, [Validators.email, Validators.maxLength(100)]],
      dataCessazione: [null],
      attivo: [true],
    });
  }

  // data di cessazione nel formato del campo date (yyyy-MM-dd)
  private static senzaOra(x: DocDipendenteModel): DocDipendenteModel {
    return x.dataCessazione ? { ...x, dataCessazione: String(x.dataCessazione).substring(0, 10) } : x;
  }

  LoadData = (): Observable<DocDipendenteModel | null> => {
    const id = history.state?.id;
    if (!id) {
      const item = history.state?.item;
      return of(item ? DocEmployeeEditPageComponent.senzaOra({ ...item }) : new DocDipendenteModel());
    }
    // record esistente: riletto dal server (anche dopo un cambio di record con il navigatore)
    return this.service.SetupGet(new GenericRequest<DocEmptyInModel>(DocEmptyInModel)).pipe(
      map(res => {
        this.setup = res.data ?? this.setup;
        const x = res.data?.dipendenti.find(d => d.id === id) ?? history.state?.item;
        return x ? DocEmployeeEditPageComponent.senzaOra({ ...x }) : null;
      }),
      catchError(() => of(history.state?.item ?? null)),
      this.nav.afterLoad()
    );
  };

  SaveData = (editModel: DocDipendenteModel): Observable<boolean> => {
    const request = new GenericRequest<DocDipendentePutInModel>(DocDipendentePutInModel);
    request.data.dipendente = { ...editModel, dataCessazione: editModel.dataCessazione || null };
    return this.service.DipendentePut(request).pipe(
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
