import { Component, Input, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import { AbstractControl, FormBuilder, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { ModalController } from '@ionic/angular';
import { BaseDialogConfirmCancelComponent } from '../../../../pages/_BASE/base-dialog-confirm-cancel/base-dialog-confirm-cancel.component';
import { UserInterfaceService } from '../../../../Utility/infrastructure/user-interface.service';
import { SharedParameterGestionePresenzeService } from '../../../shared-parameter-gestione-presenze.service';
import { Observable, of } from 'rxjs';
import { StringHelperService } from '../../../../Utility/infrastructure/string-helper.service';
import { Dip_GG_GiustificativiModel, JustificationInputType } from '../../../../ClientServer-Service/GestionePresenze/Dip_GG_Giustificativi/Models/dip-gg-giustificativi-model';
import { Par_GiustificativiModel } from '../../../../ClientServer-Service/GestionePresenze/Par_Giustificativi/Models/par-giustificativi-model';
import { TipoValore } from '../../../../ClientServer-Service/GestionePresenze/Par_Causali/Models/par-causali-model';



import { TimeSheetService } from '../../../../Utility/GestionePresenze/time-sheet.service';
@Component({
  selector: 'app-edit-dip-gg-giustificativi-dialog',
  templateUrl: './edit-dip-gg-giustificativi-dialog.component.html',
  styleUrls: ['./edit-dip-gg-giustificativi-dialog.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
}) 
export class EditDipGGGiustificativiDialogComponent extends BaseDialogConfirmCancelComponent<Dip_GG_GiustificativiModel> {

  @Input() dip_GG_Giustificativi: Dip_GG_GiustificativiModel;
  /** dipendente del giustificativo: serve a proporre "dalle" dall'entrata prevista del giorno */
  @Input() idAspNetUsers: string | null = null;


  public _par_GiustificativiList: Par_GiustificativiModel[] = [];

  public dateTime: string;
  public formattedDate: string;
  public formattedTime: string;
  public originalId: number;

  constructor(
    protected override userInterfaceService: UserInterfaceService,
    protected override fb: FormBuilder,
    protected override modalCtrl: ModalController,
    private transloco: TranslocoService,
    private stringHelperService: StringHelperService,
    public sharedParameterGestionePresenzeService: SharedParameterGestionePresenzeService,
    private timeSheetService: TimeSheetService
  ) {
    super(userInterfaceService, fb, modalCtrl);
  }

  override ionViewWillEnter() {
    super.ionViewWillEnter();
    this.originalId = this.dip_GG_Giustificativi.id;
    this._par_GiustificativiList = this.sharedParameterGestionePresenzeService.Par_Giustificativi;

    // "dalle" proposto come nella richiesta del dipendente: entrata prevista del giorno, 09:00 se non c'e' orario
    if (this.minuti(this.dip_GG_Giustificativi?.from) == null)
      this.timeSheetService.entrataPrevista(this.idAspNetUsers, this.dip_GG_Giustificativi?.data as any).subscribe(ora => {
        if (this._editForm && this.minuti(this._editForm.get('from')?.value) == null)
          this._editForm.patchValue({ from: `${ora ?? TimeSheetService.DalleDefault}:00` });
      });
  }

  get Title(): string { return this.transloco.translate('attendance.components.editDipGgGiustificativiDialog.title'); }

  get EditForm(): FormGroup {
    // ore per i giustificativi a ore, un solo importo (euro) per quelli a importo
    return this.fb.group({
      idPar_Giustificativi: [null, [Validators.required]],
      hours: [null],
      from: [null],
      importo: [null, [Validators.min(0.01), Validators.max(99999999.99)]],
    }, { validators: (g: AbstractControl) => this.valoreValidator(g) });
  }

  /** giustificativo scelto a importo */
  public get aImporto(): boolean {
    return this.tipoDi(this._editForm?.get('idPar_Giustificativi')?.value) === TipoValore.Importo;
  }

  private tipoDi(idPar_Giustificativi: number | null): TipoValore {
    const par = (this.sharedParameterGestionePresenzeService.Par_Giustificativi ?? []).find(x => x.id === idPar_Giustificativi);
    return par?.tipo ?? TipoValore.Orario;
  }

  /**
   * Il giustificativo scelto e' a ore con un intervallo nel giorno: serve l'ora di inizio "dalle".
   * Non ce l'hanno i giustificativi a importo, le autorizzazioni alle ore in piu', la pausa non fruita e la giornata
   * intera (o l'integrazione del giorno) di un record gia' inserito.
   */
  public get richiedeDalle(): boolean {
    return this.richiedeDalleDi(this._editForm?.get('idPar_Giustificativi')?.value);
  }

  private richiedeDalleDi(idPar_Giustificativi: number | null): boolean {
    const par = (this.sharedParameterGestionePresenzeService.Par_Giustificativi ?? []).find(x => x.id === idPar_Giustificativi);
    if (!par || par.tipo === TipoValore.Importo || par.autorizzaStraordinario || par.annullaPausa)
      return false;
    const inputType = this._editModel?.inputType ?? JustificationInputType.Manual;
    return inputType === JustificationInputType.Manual;
  }

  /** intervallo risultante "HH:mm - HH:mm" (dalle, dalle + ore) */
  /** ora di fine calcolata (dalle + ore), mostrata accanto al "dalle", es. "10:00" */
  public get alle(): string {
    const dalle = this.minuti(this._editForm?.get('from')?.value);
    const ore = this.minuti(this._editForm?.get('hours')?.value);
    if (dalle == null || ore == null) return '';
    return this.hhmm(dalle + ore);
  }

  /** "HH:mm", "HH:mm:ss" o data ISO con ora -> minuti dalla mezzanotte (null se non valido) */
  private minuti(valore: string | null | undefined): number | null {
    const m = /(\d{1,2}):(\d{2})/.exec(valore ?? '');
    return m ? (+m[1]) * 60 + (+m[2]) : null;
  }

  private hhmm(minuti: number): string {
    const m = minuti % 1440;
    return `${Math.floor(m / 60).toString().padStart(2, '0')}:${(m % 60).toString().padStart(2, '0')}`;
  }

  /** l'ora scelta viaggia come TimeSpan "HH:mm:00", come le ore */
  public onFromChange(event: any) {
    const m = this.minuti(event?.detail?.value);
    if (m != null)
      this._editForm.patchValue({ from: `${this.hhmm(m)}:00` });
  }

  /** obbligatorio il valore del tipo del giustificativo: ore oppure importo; a ore anche l'ora di inizio */
  private valoreValidator(g: AbstractControl): ValidationErrors | null {
    const idPar = g.get('idPar_Giustificativi')?.value;
    if (this.tipoDi(idPar) === TipoValore.Importo)
      return g.get('importo')?.value ? null : { importoRequired: true };
    if (!g.get('hours')?.value)
      return { hoursRequired: true };
    return this.richiedeDalleDi(idPar) && this.minuti(g.get('from')?.value) == null ? { fromRequired: true } : null;
  }

  LoadData = (): Observable<Dip_GG_GiustificativiModel | null> => {

    return of(this.dip_GG_Giustificativi);
  };

  SaveData = (editModel: Dip_GG_GiustificativiModel): Observable<Dip_GG_GiustificativiModel> => {
    return of(this._editModel);
  };







}
