import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { ModalController, NavController } from '@ionic/angular';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { Observable } from 'rxjs/internal/Observable';
import { map, catchError, of } from 'rxjs';
import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { StringHelperService } from '../../../Utility/infrastructure/string-helper.service';
import { ParameterService } from '../../../ClientServer-Service/Infrastructure/Parameter/parameter.service';
import { Par_GiustificativiGetInModel, Par_GiustificativiInModel, Par_GiustificativiModel, Par_GiustificativiPutInModel, SignWithNeutral, TipoContatore } from '../../../ClientServer-Service/GestionePresenze/Par_Giustificativi/Models/par-giustificativi-model';
import { ParGiustificativiService } from '../../../ClientServer-Service/GestionePresenze/Par_Giustificativi/par-giustificativi.service';
import { SharedParameterGestionePresenzeService, ParTable } from '../../../shared/shared-parameter-gestione-presenze.service';
import { RefresherService } from '../../../Utility/GestionePresenze/refresher.service';
import { Title } from '@angular/platform-browser';
import { Par_CausaliModel, TipoValore } from '../../../ClientServer-Service/GestionePresenze/Par_Causali/Models/par-causali-model';
import { TranslocoService } from '@jsverse/transloco';
import { ParametroNavigazione, perDescrizione } from '../../../Utility/GestionePresenze/parametro-navigazione';

@Component({
  selector: 'app-justification-edit-page',
  templateUrl: './justification-edit-page.component.html',
  styleUrls: ['./justification-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
}) 
export class JustificationEditPageComponent extends BasePageConfirmCancelComponent<Par_GiustificativiModel> {

  public signWithNeutral = SignWithNeutral;
  public tipoContatore   = TipoContatore;
  public par_CausaliModelList: Par_CausaliModel[] = [];
  public readonly TipoValore = TipoValore;
  /** navigazione tra i giustificativi (stesso ordine della lista: per descrizione) */
  public readonly nav: ParametroNavigazione;

  constructor(protected override navCtrl: NavController,
    protected override userInterfaceService: UserInterfaceService,
    protected override fb: FormBuilder,
    private parameterService: ParameterService,
    private sharedParameterGestionePresenzeService: SharedParameterGestionePresenzeService,
    private stringHelperService: StringHelperService,
    private parGiustificativiService: ParGiustificativiService,
    private refresherService: RefresherService,
    private transloco: TranslocoService,
    private modalCtrl: ModalController)
  {
    super(navCtrl, userInterfaceService, fb);
    this.nav = new ParametroNavigazione({
      modalCtrl, transloco,
      titolo: 'attendance.components.parametroSelectorModal.titoli.giustificativo',
      loadItems: () => of([...(this.sharedParameterGestionePresenzeService.Par_Giustificativi ?? [])].sort(perDescrizione)
        .map(g => ({ id: g.id, descrizione: g.descrizione, dettaglio: g.codice }))),
      form: () => this._editForm, model: () => this._editModel,
      save: () => this.ButtonConfirmClickEv({}),
      reload: () => this.ionViewWillEnter()
    });
  }

  override ionViewWillEnter() {
    this.nav.enter();
    super.ionViewWillEnter();
  }

  override AfterSave(saved: boolean): void {
    if (!this.nav.handleAfterSave(saved))
      super.AfterSave(saved);
  }


  get Title(): string { return this.transloco.translate('attendance.pages.justificationEdit.title'); }
  get EditForm(): FormGroup {
    return this.fb.group({

      descrizione: [null, [Validators.required, Validators.maxLength(50)]],
      codice: [null, [Validators.required, Validators.maxLength(5)]],
      // ore oppure importo: il server non lo lascia cambiare se il giustificativo e' gia' usato
      tipo: [TipoValore.Orario, [Validators.required]],
      backgroundColor: [null, []],
      textColor: [null, []],
      segno: [null, [Validators.required]],
      idCausale: [null, []],
      visualizzaInPianoFerie: [false, []],
      tipoContatore: [TipoContatore.NoContatore, [Validators.required]],
      bancaOre: [false],
      autorizzaStraordinario: [false],
      annullaPausa: [false],
      lavoroAgile: [false],


      //roleId: [null, [Validators.required]],

    });
  }

  /** giustificativo a importo: niente effetti sulle ore (segno, contatore, banca ore, autorizzazione, piano ferie) */
  public get aImporto(): boolean {
    return this._editForm?.get('tipo')?.value === TipoValore.Importo;
  }

  /** causali dello stesso tipo del giustificativo (le ore vanno su causali a ore, gli importi su causali a importo) */
  public get causaliDelTipo(): Par_CausaliModel[] {
    const tipo = this._editForm?.get('tipo')?.value ?? TipoValore.Orario;
    return (this.par_CausaliModelList ?? []).filter(c => (c.tipo ?? TipoValore.Orario) === tipo);
  }

  /** cambio di tipo: valori fissi per gli importi (come sul server) e causale tolta se di un altro tipo */
  public onTipoChange(): void {
    if (this.aImporto) {
      this._editForm.patchValue({
        segno: SignWithNeutral.Neutral,
        tipoContatore: TipoContatore.NoContatore,
        bancaOre: false,
        autorizzaStraordinario: false,
        annullaPausa: false,
        lavoroAgile: false,
        visualizzaInPianoFerie: false
      });
    }
    const idCausale = this._editForm.get('idCausale')?.value;
    if (idCausale && !this.causaliDelTipo.some(c => c.id === idCausale))
      this._editForm.patchValue({ idCausale: null });
  }

  LoadData = (): Observable<Par_GiustificativiModel | null> => {
    const state = history.state;
    this.par_CausaliModelList = this.sharedParameterGestionePresenzeService.Par_Causali;

    if (state && state.id) {
      let request: GenericRequest<Par_GiustificativiGetInModel> = new GenericRequest<Par_GiustificativiGetInModel>(Par_GiustificativiGetInModel);
      request.data.id = state.id;

      return this.parGiustificativiService.Par_GiustificativiGet(request).pipe(
        map((res) => res.data.par_Giustificativi), // Estrae il dato richiesto
        catchError((error) => {
          console.error('Errore durante la chiamata API:', error);
          return of(null); // Restituisce null in caso di errore
        }),
        this.nav.afterLoad()
      );
    }
    else {
      return new Observable<Par_GiustificativiModel | null>((subscriber) => {
        //aggiunge campi solo per le new
        //this._editForm.addControl('mail', this.fb.control(null, [Validators.required, Validators.email]));
        //this._editForm.addControl('pw', this.fb.control(null, [Validators.required]));
        //this._editForm.addControl('confirmPassword', this.fb.control(null, [Validators.required]));
        this._editForm.setValidators(matchData);
        this._editForm.updateValueAndValidity();

        subscriber.next(new Par_GiustificativiModel());
        subscriber.complete();
      });
    }
  };

  SaveData = (editModel: Par_GiustificativiModel): Observable<boolean> => {
    let request: GenericRequest<Par_GiustificativiPutInModel> =
      new GenericRequest<Par_GiustificativiPutInModel>(Par_GiustificativiPutInModel);
    request.data.par_Giustificativi = editModel;

    return this.parGiustificativiService.Par_GiustificativiPut(request).pipe(
      map(() => {

        this.refresherService.SharedParameterGestionePresenze_triggerRefresh(ParTable.Par_Giustificativi); 

        //TODO DISAB SHARED DATA
        // Aggiorno il dato condiviso
        //let request: GenericRequest<Par_GiustificativiInModel> = new GenericRequest<Par_GiustificativiInModel>(Par_GiustificativiInModel);
        //this.parGiustificativiService.GetAll(request).subscribe(res => {
        //  this.sharedParameterGestionePresenzeService.Par_Giustificativi =  res.data.par_Giustificativi;
        //});

        return true;
      }), // Restituisce true in caso di successo
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return [false]; // Restituisce false in caso di errore
      })
    );
  };






}


const matchData: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  //const password = control.get('pw')?.value;
  //const confirmPassword = control.get('confirmPassword')?.value;

  //return password === confirmPassword ? null : { notMatching: true };

  return null;
};


