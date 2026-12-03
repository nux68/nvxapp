import { Component, ChangeDetectionStrategy } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { NavController, ToastController } from '@ionic/angular';
import { Observable, from, map, of, switchMap } from 'rxjs';
import { TranslocoService } from '@jsverse/transloco';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { CollectionDialogService } from '../../../shared/components/infrastructure/generic-dialog/collection-dialog.service';
import { CompanyMoveService } from '../../../ClientServer-Service/Infrastructure/CompanyMove/company-move.service';
import { CompanyMoveCompanyModel, CompanyMoveDealerModel, CompanyMoveFinancialAdvisorModel, CompanyMoveTreeInModel } from '../../../ClientServer-Service/Infrastructure/CompanyMove/Models/company-move-model';
import { LicenseForcingService } from '../../../ClientServer-Service/Infrastructure/License/license-forcing.service';
import { LicenseForcingGetInModel, LicenseForcingItemModel, LicenseForcingPutInModel, LicenseForcingPutItemModel } from '../../../ClientServer-Service/Infrastructure/License/Models/license-forcing-model';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';

/** licenza in modifica: valori scelti dal SuperUser accanto a quelli salvati */
export interface LicenseForcingRow {
  item: LicenseForcingItemModel;
  forza: boolean;
  nota: string;
}

/*
 Pagina "Forzatura piano" (SuperUser, ANALISI_INFRASTRUCTURE_LICENZE.md §5.4): sceglie centro -> studio -> azienda (come "Sposta azienda";
 ci si puo' fermare allo studio per le sue licenze), mostra le licenze del soggetto e per ognuna permette di forzare il piano a Pro, con una nota.
 Le licenze dello studio che coprono l'azienda si vedono in sola lettura (la forzatura si imposta scegliendo lo studio).
 Salvataggio standard: un solo Conferma e un solo Annulla; Conferma salva in una volta tutte le licenze cambiate, dopo una conferma
 (la forzatura cambia livello e limiti di tutta l'azienda). Dopo il salvataggio si resta sulla pagina.
 Il form ha le tre scelte e il campo "modificato" (vero se c'e' almeno una licenza cambiata): senza modifiche Conferma e' disabilitato.
 Le licenze si ricaricano a ogni cambio di scelta (le modifiche non salvate si perdono).
*/
@Component({
  selector: 'app-license-forcing-page',
  templateUrl: './license-forcing-page.component.html',
  styleUrls: ['./license-forcing-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class LicenseForcingPageComponent extends BasePageConfirmCancelComponent<{ modificato: boolean }> {

  public dealers: CompanyMoveDealerModel[] = [];
  public financialAdvisors: CompanyMoveFinancialAdvisorModel[] = [];
  public companies: CompanyMoveCompanyModel[] = [];
  public caricamento = false;

  public studi: CompanyMoveFinancialAdvisorModel[] = [];
  public aziende: CompanyMoveCompanyModel[] = [];

  public soggetto = '';
  public proprie: LicenseForcingRow[] = [];
  public dalloStudio: LicenseForcingRow[] = [];
  public caricate = false;
  public readonly maxNota = 300;

  constructor(protected override navCtrl: NavController,
              protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              private toastCtrl: ToastController,
              private companyMoveService: CompanyMoveService,
              private forcingService: LicenseForcingService,
              private collectionDialogService: CollectionDialogService,
              private transloco: TranslocoService) {

    super(navCtrl, userInterfaceService, fb);
    this.btnConfirm.disabled = true;
  }

  get Title(): string { return this.transloco.translate('pages.licenseForcing.title'); }

  get EditForm(): FormGroup {
    return this.fb.group({
      idDealer: [null],
      idFinancialAdvisor: [null],
      idCompany: [null],
      modificato: [false, [Validators.requiredTrue]],
    });
  }

  LoadData = (): Observable<{ modificato: boolean }> => {
    this.caricamento = true;
    return this.companyMoveService.CompanyMoveTree(new GenericRequest<CompanyMoveTreeInModel>(CompanyMoveTreeInModel)).pipe(map(res => {
      if (res.success && res.data) {
        this.dealers = res.data.dealers;
        this.financialAdvisors = res.data.financialAdvisors;
        this.companies = res.data.companies;
      }
      this.caricamento = false;
      this.aggiornaElenchi();
      this.carica();
      return { modificato: false };
    }));
  };

  // salva le sole licenze cambiate; con un errore il messaggio del server compare da solo e le scelte restano
  SaveData = (_: { modificato: boolean }): Observable<boolean> => {
    const cambiate = this.cambiate;
    if (cambiate.length === 0)
      return of(false);

    const conferma = this.collectionDialogService.ConfirmCancelDialog(
      this.transloco.translate('pages.licenseForcing.confirmSave', { count: cambiate.length, subject: this.soggetto }));

    return from(conferma).pipe(switchMap(ok => {
      if (!ok)
        return of(false);
      const request = new GenericRequest<LicenseForcingPutInModel>(LicenseForcingPutInModel);
      request.data.licenza = cambiate.map(r => {
        const p = new LicenseForcingPutItemModel();
        p.idAbbonamento = r.item.idAbbonamento;
        p.forzaturaPro = r.forza;
        p.nota = r.forza ? (r.nota.trim() || null) : null;
        return p;
      });
      return this.forcingService.LicenseForcingPut(request).pipe(map(res => res.success));
    }));
  };

  // salvato: si resta sulla pagina, con le licenze ricaricate
  override AfterSave(saved: boolean): void {
    if (!saved)
      return;
    this.carica();
    this.toastCtrl.create({ message: this.transloco.translate('pages.licenseForcing.saved'), duration: 3000, position: 'bottom' })
      .then(t => t.present());
  }

  // ---------- scelta di centro, studio, azienda ----------

  private v(campo: string): number | null {
    return this._editForm.get(campo)?.value ?? null;
  }

  public onDealer(id: number | null): void {
    const valori: any = { idDealer: id };
    if (id != null && this.studio(this.v('idFinancialAdvisor'))?.idDealer !== id)
      valori.idFinancialAdvisor = null;
    const company = this.azienda(this.v('idCompany'));
    if (id != null && company && this.studio(company.idFinancialAdvisor)?.idDealer !== id)
      valori.idCompany = null;
    this._editForm.patchValue(valori);
    this.aggiornaElenchi();
    this.carica();
  }

  public onStudio(id: number | null): void {
    const valori: any = { idFinancialAdvisor: id };
    if (id != null) {
      valori.idDealer = this.studio(id)?.idDealer ?? this.v('idDealer');
      if (this.azienda(this.v('idCompany'))?.idFinancialAdvisor !== id)
        valori.idCompany = null;
    }
    this._editForm.patchValue(valori);
    this.aggiornaElenchi();
    this.carica();
  }

  public onAzienda(id: number | null): void {
    const valori: any = { idCompany: id };
    const company = this.azienda(id);
    if (company) {
      valori.idFinancialAdvisor = company.idFinancialAdvisor;
      valori.idDealer = this.studio(company.idFinancialAdvisor)?.idDealer ?? null;
    }
    this._editForm.patchValue(valori);
    this.aggiornaElenchi();
    this.carica();
  }

  private aggiornaElenchi(): void {
    const idDealer = this.v('idDealer');
    const idStudio = this.v('idFinancialAdvisor');
    this.studi = this.financialAdvisors.filter(f => idDealer == null || f.idDealer === idDealer);
    this.aziende = this.companies.filter(c =>
      idStudio != null ? c.idFinancialAdvisor === idStudio
        : idDealer != null ? this.studio(c.idFinancialAdvisor)?.idDealer === idDealer
          : true);
  }

  private studio(id: number | null | undefined): CompanyMoveFinancialAdvisorModel | undefined {
    return id == null ? undefined : this.financialAdvisors.find(f => f.idFinancialAdvisor === id);
  }

  private azienda(id: number | null | undefined): CompanyMoveCompanyModel | undefined {
    return id == null ? undefined : this.companies.find(c => c.idCompany === id);
  }

  // ---------- licenze ----------

  /** licenze del soggetto scelto: l'azienda se c'e', altrimenti lo studio; con nessuno dei due l'elenco e' vuoto */
  private carica(): void {
    const idCompany = this.v('idCompany');
    const idStudio = this.v('idFinancialAdvisor');
    this.proprie = [];
    this.dalloStudio = [];
    this.soggetto = '';
    this.caricate = false;
    this.aggiornaModificato();
    if (idCompany == null && idStudio == null)
      return;

    const request = new GenericRequest<LicenseForcingGetInModel>(LicenseForcingGetInModel);
    request.data.idCompany = idCompany;
    request.data.idFinancialAdvisor = idCompany == null ? idStudio : null;
    this.caricamento = true;
    this.forcingService.LicenseForcingGet(request).subscribe(res => {
      this.caricamento = false;
      // la scelta puo' essere cambiata durante la chiamata
      if (res.success && res.data && this.v('idCompany') === idCompany && (idCompany != null || this.v('idFinancialAdvisor') === idStudio)) {
        this.soggetto = res.data.soggetto;
        const righe = res.data.licenza.map(item => ({ item, forza: item.forzaturaPro, nota: item.nota ?? '' }));
        this.proprie = righe.filter(r => !r.item.delloStudio);
        this.dalloStudio = righe.filter(r => r.item.delloStudio);
        this.caricate = true;
      }
      this.aggiornaModificato();
    });
  }

  public onForza(r: LicenseForcingRow, forza: boolean): void {
    r.forza = forza;
    this.aggiornaModificato();
  }

  public onNota(r: LicenseForcingRow, nota: string | null | undefined): void {
    r.nota = nota ?? '';
    this.aggiornaModificato();
  }

  private cambiato(r: LicenseForcingRow): boolean {
    return r.item.forzabile && (r.forza !== r.item.forzaturaPro || (r.forza && r.nota.trim() !== (r.item.nota ?? '').trim()));
  }

  private get cambiate(): LicenseForcingRow[] {
    return this.proprie.filter(r => this.cambiato(r));
  }

  private aggiornaModificato(): void {
    this._editForm?.get('modificato')?.setValue(this.cambiate.length > 0);
  }

  /** la forzatura non agisce: la licenza non e' valida (scaduta oltre la grace, in attesa, sospesa) */
  public inattiva(r: LicenseForcingRow): boolean {
    return r.forza && !r.item.valida;
  }
}
