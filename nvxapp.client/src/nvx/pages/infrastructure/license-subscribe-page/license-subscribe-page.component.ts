import { Component, ChangeDetectionStrategy } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { NavController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { Observable, catchError, map, of, switchMap } from 'rxjs';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { UserNavigationService } from '../../../Utility/infrastructure/user-navigation.service';
import { ProviderCheckoutService } from '../../../Utility/infrastructure/provider-checkout.service';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { LicenseService } from '../../../ClientServer-Service/Infrastructure/License/license.service';
import {
  AmbitoLicenza, LicenseOfferModel, LicensePlanModel, LicenseSubscribeInModel, LicenseSubscriptionModel, MetodoPagamento, PeriodicitaLicenza
} from '../../../ClientServer-Service/Infrastructure/License/Models/license-model';
import { LivelloLicenza } from '../../../ClientServer-Service/Infrastructure/Account/Models/user-load-model';
import { BaseConfigurationService } from '../../../ClientServer-Service/Infrastructure/BaseConfiguration/base-configuration.service';

/*
 Sottoscrizione (o cambio piano) di una licenza (ANALISI_INFRASTRUCTURE_LICENZE.md §6, §7), in forma di pagina prezzi:
    - in alto la scelta Mensile / Annuale, con il risparmio massimo dell'annuale
    - una scheda per piano (Free, Standard, Pro): prezzo al mese, importo annuale, limiti della funzione, pulsante di scelta;
      il piano consigliato (Standard) e il piano attuale sono evidenziati
    - in fondo il riepilogo della scelta, il metodo di pagamento e il rinnovo automatico
 La conferma resta nella barra dei pulsanti (BasePageConfirmCancelComponent): la scheda sceglie il piano, Conferma lo sottoscrive.
 Il prezzo lo ricalcola sempre il server dal listino. I piani gratuiti non passano dal pagamento.
 Modalita' piani "Solo Free" (configurazione di base del SuperUser): si vedono solo i piani Free, senza etichetta del risparmio e senza rinnovo automatico.
 Arriva dalla pagina Gestione licenze con l'offerta (listino risolto) nello state della navigazione.
*/
@Component({
  selector: 'app-license-subscribe-page',
  templateUrl: './license-subscribe-page.component.html',
  styleUrls: ['./license-subscribe-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class LicenseSubscribePageComponent extends BasePageConfirmCancelComponent<LicenseSubscribeInModel> {

  public offerta: LicenseOfferModel | null = null;
  public metodi: MetodoPagamento[] = [];
  public debugPagamenti = false;
  public metodiSimulati: MetodoPagamento[] = [];
  public metodiSandbox: MetodoPagamento[] = [];
  public attuale: LicenseSubscriptionModel | null = null;
  public readonly Periodicita = PeriodicitaLicenza;
  public readonly Metodo = MetodoPagamento;
  private messaggio: string | null = null;
  // pagamento avviato sulla pagina del provider: si torna alla gestione licenze ad aspettare l'esito
  private attesaPagamento: { idAbbonamento: number; redirectUrl: string } | null = null;

  constructor(protected override navCtrl: NavController,
              protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              private licenseService: LicenseService,
              private userNavigationService: UserNavigationService,
              private checkout: ProviderCheckoutService,
              private transloco: TranslocoService,
              public baseConfig: BaseConfigurationService) {
    super(navCtrl, userInterfaceService, fb);
    this.btnConfirm.text = this.transloco.translate('pages.licenseSubscribe.confirm');
  }

  get Title(): string { return this.transloco.translate('pages.licenseSubscribe.title'); }

  get EditForm(): FormGroup {
    return this.fb.group({
      livello: [null, [Validators.required]],
      periodicita: [PeriodicitaLicenza.Mensile, [Validators.required]],
      metodo: [MetodoPagamento.Nessuno],
      rinnovoAutomatico: [false],
    });
  }

  // piani da mostrare: con "Solo Free" solo quelli Free (Standard e Pro restano sul server ma non si propongono)
  get pianiVisibili(): LicensePlanModel[] {
    return (this.offerta?.piano ?? []).filter(p => !this.baseConfig.freeOnly() || p.livello === LivelloLicenza.Free);
  }

  // tutti i piani visibili sono quello attuale: non c'e' nulla da sottoscrivere
  get nessunPianoSottoscrivibile(): boolean {
    return this.pianiVisibili.every(p => this.isAttuale(p));
  }

  // la modalita' piani va nota prima di scegliere il piano proposto
  LoadData = (): Observable<LicenseSubscribeInModel | null> =>
    this.baseConfig.whenLoaded().pipe(switchMap(() => this.caricaOfferta()));

  private caricaOfferta(): Observable<LicenseSubscribeInModel | null> {
    const state = history.state ?? {};
    this.offerta = state.offerta ?? null;
    this.metodi = state.metodo ?? [];
    this.debugPagamenti = !!state.debugPagamenti;
    this.metodiSimulati = state.metodoSimulato ?? [];
    this.metodiSandbox = state.metodoSandbox ?? [];
    this.attuale = state.attuale ?? null;
    if (!this.offerta || this.pianiVisibili.length === 0)
      return of(null);

    const model = new LicenseSubscribeInModel();
    model.ambito = this.offerta.ambito;
    // piano proposto: il consigliato (Standard) se non e' quello attuale, altrimenti il primo diverso dall'attuale
    const scelti = this.pianiVisibili.filter(p => p.livello !== this.attuale?.livello);
    // nessun piano sottoscrivibile (es. "Solo Free" con il Free gia' attivo): nessun piano scelto, il form non e' valido e Conferma resta disabilitato
    model.livello = scelti.length === 0 ? null as unknown as number
      : (scelti.find(p => p.livello === LivelloLicenza.Standard) ?? scelti[0]).livello;
    model.periodicita = this.attuale?.periodicita ?? PeriodicitaLicenza.Mensile;
    model.metodo = this.metodi[0] ?? MetodoPagamento.Nessuno;
    return of(model);
  }

  // ---------------------------------------------------------------- scelta del piano

  get annuale(): boolean {
    return Number(this._editForm?.get('periodicita')?.value) === PeriodicitaLicenza.Annuale;
  }

  get livelloScelto(): number {
    return Number(this._editForm?.get('livello')?.value);
  }

  get piano(): LicensePlanModel | undefined {
    return this.pianiVisibili.find(p => p.livello === this.livelloScelto);
  }

  periodo(valore: PeriodicitaLicenza) {
    this._editForm.get('periodicita')?.setValue(valore);
  }

  scegliMetodo(valore: MetodoPagamento) {
    this._editForm.get('metodo')?.setValue(valore);
    this._editForm.markAsDirty();
  }

  seleziona(p: LicensePlanModel) {
    if (this.isAttuale(p))
      return;
    this._editForm.get('livello')?.setValue(p.livello);
    this._editForm.markAsDirty();
  }

  isAttuale(p: LicensePlanModel): boolean {
    return this.attuale?.livello === p.livello;
  }

  // piano evidenziato come consigliato: Standard, se c'e' e non e' quello attuale
  isConsigliato(p: LicensePlanModel): boolean {
    return p.livello === LivelloLicenza.Standard && !this.isAttuale(p);
  }

  nome(p: LicensePlanModel): string {
    return p.descrizione || p.codice;
  }

  // ---------------------------------------------------------------- prezzi

  // prezzo da pagare per il periodo scelto
  prezzoPeriodo(p: LicensePlanModel | undefined): number {
    if (!p)
      return 0;
    return this.annuale ? p.prezzoAnnuale : p.prezzoMensile;
  }

  // prezzo mostrato in grande: al mese (con l'annuale, l'importo annuo diviso per 12)
  prezzoAlMese(p: LicensePlanModel): number {
    return this.annuale ? p.prezzoAnnuale / 12 : p.prezzoMensile;
  }

  // risparmio dell'annuale rispetto a 12 mensilita' (percentuale intera; 0 se non c'e')
  risparmio(p: LicensePlanModel): number {
    if (!p.prezzoMensile)
      return 0;
    return Math.max(0, Math.round((1 - p.prezzoAnnuale / (p.prezzoMensile * 12)) * 100));
  }

  get risparmioMassimo(): number {
    return this.baseConfig.freeOnly() ? 0 : Math.max(0, ...this.pianiVisibili.map(p => this.risparmio(p)));
  }

  get prezzo(): number {
    return this.prezzoPeriodo(this.piano);
  }

  euro(valore: number): string {
    return valore.toLocaleString(this.transloco.getActiveLang(), { style: 'currency', currency: this.offerta?.valuta || 'EUR', minimumFractionDigits: 2 });
  }

  // metodo scelto: simulato (debug, nessun provider) o ambiente di prova del provider (sandbox)
  get metodoScelto(): MetodoPagamento {
    return Number(this._editForm?.get('metodo')?.value);
  }

  get metodoSimulato(): boolean {
    return this.metodiSimulati.includes(this.metodoScelto);
  }

  get metodoSandbox(): boolean {
    return this.metodiSandbox.includes(this.metodoScelto);
  }

  // a pagamento senza metodi disponibili non si puo' confermare
  get pagamentoNonDisponibile(): boolean {
    return this.prezzo > 0 && this.metodi.length === 0;
  }

  // ---------------------------------------------------------------- contenuto delle schede

  // funzioni incluse nel piano: la funzione del listino, oppure tutte con il Cumulativo
  get funzioniIncluse(): string {
    const ambito = this.offerta?.ambito;
    if (ambito === AmbitoLicenza.Cumulativo)
      return [AmbitoLicenza.AttendanceTracking, AmbitoLicenza.Crm, AmbitoLicenza.DocumentManagement,
        AmbitoLicenza.HumanResources, AmbitoLicenza.Compliance, AmbitoLicenza.Assets]
        .map(a => this.transloco.translate('pages.license.function' + a)).join(', ');
    return this.transloco.translate('pages.license.function' + ambito);
  }

  // limiti del piano per la funzione: Presenze utenti, CRM clienti, Documentale spazio, Cumulativo tutti (§5.1)
  /** riga dell'assistenza nella scheda del piano: nel Free senza tempi di risposta garantiti (ANALISI_INFRASTRUCTURE_LANCIO_BETA.md §10-ter) */
  assistenza(p: LicensePlanModel): string {
    return p.livello === LivelloLicenza.Free ? 'pages.licenseSubscribe.supportFree' : 'pages.licenseSubscribe.support';
  }

  limiti(p: LicensePlanModel): string[] {
    const t = (k: string, par?: any) => this.transloco.translate(k, par);
    const ambito = this.offerta?.ambito;
    const tutti = ambito === AmbitoLicenza.Cumulativo;
    const out: string[] = [];
    if (tutti || ambito === AmbitoLicenza.AttendanceTracking)
      out.push(p.maxUtenti == null ? t('pages.licenseSubscribe.unlimitedUsers') : t('pages.licenseSubscribe.users', { max: p.maxUtenti }));
    if (tutti || ambito === AmbitoLicenza.Crm)
      out.push(p.maxClienti == null ? t('pages.licenseSubscribe.unlimitedClients') : t('pages.licenseSubscribe.clients', { max: p.maxClienti }));
    if (tutti || ambito === AmbitoLicenza.DocumentManagement)
      out.push(p.maxSpazioMB == null ? t('pages.licenseSubscribe.unlimitedStorage') : t('pages.licenseSubscribe.storage', { max: this.spazio(p.maxSpazioMB) }));
    return out;
  }

  spazio(mb: number): string {
    return mb >= 1024 ? (mb / 1024).toLocaleString(this.transloco.getActiveLang(), { maximumFractionDigits: 1 }) + ' GB' : mb + ' MB';
  }

  // ---------------------------------------------------------------- salvataggio

  SaveData = (editModel: LicenseSubscribeInModel): Observable<boolean> => {
    if (this.pagamentoNonDisponibile)
      return of(false);
    // pagamento dal provider (PayPal): la finestra si apre adesso, dentro il clic (dopo la chiamata il browser la bloccherebbe)
    const esterno = this.prezzo > 0 && !this.metodoSimulato;
    if (esterno)
      this.checkout.apri();
    this.attesaPagamento = null;
    const request = new GenericRequest<LicenseSubscribeInModel>(LicenseSubscribeInModel);
    request.data = {
      ambito: this.offerta!.ambito,
      livello: Number(editModel.livello),
      periodicita: Number(editModel.periodicita),
      metodo: this.prezzo > 0 ? Number(editModel.metodo) : MetodoPagamento.Nessuno,
      rinnovoAutomatico: !this.baseConfig.freeOnly() && !!editModel.rinnovoAutomatico,
      returnUrl: window.location.origin + '/assets/pagamento-ritorno.html'
    };
    return this.licenseService.LicenseSubscribe(request).pipe(
      map(res => {
        if (res.success && res.data?.redirectUrl) {
          // pagamento ospitato dal provider: la finestra va su PayPal, l'esito lo aspetta la gestione licenze
          const aperta = this.checkout.vai(res.data.redirectUrl);
          this.attesaPagamento = { idAbbonamento: res.data.abbonamento.id, redirectUrl: res.data.redirectUrl };
          this.messaggio = this.transloco.translate(aperta ? 'pages.licenseManagement.paymentWaiting' : 'pages.licenseManagement.popupBlocked');
          return true;
        }
        if (esterno)
          this.checkout.chiudi();
        if (res.success)
          this.messaggio = res.data?.messages?.map(m => m.text).join(' ') ?? null;
        return res.success;
      }),
      catchError((error) => {
        if (esterno)
          this.checkout.chiudi();
        console.error('Errore durante la chiamata API:', error);
        return of(false);
      })
    );
  };

  // dopo la sottoscrizione si torna alla gestione licenze con l'esito; in caso di errore si resta sulla pagina
  override AfterSave(saved: boolean): void {
    if (!saved)
      return;
    this.userNavigationService.RefreshLicense();
    this.navCtrl.navigateBack('/licensemanagement', { state: { messaggio: this.messaggio, attesaPagamento: this.attesaPagamento } });
  }
}
