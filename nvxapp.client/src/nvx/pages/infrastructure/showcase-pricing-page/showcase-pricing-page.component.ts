import { Component, ChangeDetectionStrategy, OnInit } from '@angular/core';
import { IS_BROWSER } from '../../../Utility/infrastructure/platform';
import { TranslocoService } from '@jsverse/transloco';
import { NavController } from '@ionic/angular';
import { ShowcaseService } from '../../../Utility/infrastructure/showcase.service';
import { ASSISTENTI_AI, ShowcaseContenuti } from '../../../Utility/infrastructure/showcase.model';
import { LicenseService } from '../../../ClientServer-Service/Infrastructure/License/license.service';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import {
  AmbitoLicenza, LicensePlanModel, LicensePublicCatalogModel, LicensePublicPriceListInModel, TipoSoggettoLicenza
} from '../../../ClientServer-Service/Infrastructure/License/Models/license-model';
import { LivelloLicenza } from '../../../ClientServer-Service/Infrastructure/Account/Models/user-load-model';

/*
 Showcase: piani e prezzi con le domande frequenti.
 Piani, prezzi e limiti vengono dai listini globali del SuperUser (License/LicensePublicPriceList, senza login):
 cambiando i listini cambia la pagina. I testi (titolo, compreso in tutti i piani, nota, domande) e le funzioni
 di cui mostrare il listino sono in ShowcaseService.Contenuti.pricing, ridefinibili dai rami.
  - Aziende / Studi: listini per tipo di soggetto (il selettore compare solo se ci sono entrambi)
  - Mensile / Annuale: prezzo al mese, con l'annuale l'importo annuo diviso 12 e il risparmio
  - con piu' funzioni (es. applicativo completo) si sceglie la funzione
*/
@Component({
  selector: 'app-showcase-pricing-page',
  templateUrl: './showcase-pricing-page.component.html',
  styleUrls: ['./showcase-pricing-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class ShowcasePricingPageComponent implements OnInit {

  public readonly Tipo = TipoSoggettoLicenza;

  /** listini delle funzioni della pagina; null = in caricamento */
  public listini: LicensePublicCatalogModel[] | null = null;
  public ambito: AmbitoLicenza = AmbitoLicenza.Cumulativo;
  public tipo: TipoSoggettoLicenza = TipoSoggettoLicenza.Company;
  public annuale = false;

  constructor(public showcaseService: ShowcaseService,
              private licenseService: LicenseService,
              private navCtrl: NavController,
              private transloco: TranslocoService) {
  }

  /** titolo della pagina: "Prezzi"; con la modalita' piani "Solo Free" "Piani" (anche nel menu, vedi ShowcaseService.TitoloVoce) */
  public get title(): string {
    return this.transloco.translate(this.showcaseService.FreeOnly ? 'showcase.menu.plans' : 'showcase.menu.pricing');
  }

  public get titolo(): string {
    return this.showcaseService.FreeOnly ? this.transloco.translate('showcase.soloFree.titoloPiani') : this.c.titolo;
  }

  /** sottotitolo, nota e domande: con "Solo Free" quelli del ramo per il solo Free (se ci sono), senza riferimenti a piani superiori o a pagamento */
  public get sottotitolo(): string {
    return (this.showcaseService.FreeOnly && this.c.sottotitoloSoloFree) || this.c.sottotitolo;
  }

  public get nota(): string {
    return (this.showcaseService.FreeOnly && this.c.notaSoloFree) || this.c.nota;
  }

  public get domande(): ShowcaseContenuti['pricing']['domande'] {
    return (this.showcaseService.FreeOnly && this.c.domandeSoloFree) || this.c.domande;
  }

  /** piani da mostrare: con "Solo Free" solo il Free (Standard e Pro non si mostrano e il piano base occupa tutta la riga) */
  public get pianiVisibili(): LicensePlanModel[] {
    return (this.listino?.piano ?? []).filter(p => !this.showcaseService.FreeOnly || p.livello === LivelloLicenza.Free);
  }

  public get c(): ShowcaseContenuti['pricing'] {
    return this.showcaseService.Contenuti.pricing;
  }

  ngOnInit(): void {
    // nel prerender (fase F3 SEO) il listino non si legge: testi e domande escono nella pagina, i prezzi li carica il browser
    if (!IS_BROWSER) return;
    const request = new GenericRequest<LicensePublicPriceListInModel>(LicensePublicPriceListInModel);
    request.data.ambito = this.c.ambiti ?? [];
    this.licenseService.LicensePublicPriceList(request).subscribe({
      next: res => this.imposta(res.success ? res.data?.listino ?? [] : []),
      error: () => this.imposta([])
    });
  }

  private imposta(listini: LicensePublicCatalogModel[]): void {
    this.listini = listini;
    this.ambito = this.ambiti[0] ?? AmbitoLicenza.Cumulativo;
    this.tipo = this.tipi.includes(TipoSoggettoLicenza.Company) ? TipoSoggettoLicenza.Company : (this.tipi[0] ?? TipoSoggettoLicenza.Company);
  }

  // ---------------------------------------------------------------- selettori

  /** funzioni con un listino, nell'ordine dei contenuti della pagina */
  public get ambiti(): AmbitoLicenza[] {
    const conListino = new Set((this.listini ?? []).map(l => l.ambito));
    const ordine = this.c.ambiti?.length ? this.c.ambiti : [...conListino];
    return ordine.filter(a => conListino.has(a));
  }

  /** tipi di soggetto con un listino per la funzione scelta (prima le aziende) */
  public get tipi(): TipoSoggettoLicenza[] {
    return [TipoSoggettoLicenza.Company, TipoSoggettoLicenza.FinancialAdvisor]
      .filter(t => (this.listini ?? []).some(l => l.ambito === this.ambito && l.tipoSoggetto === t));
  }

  public scegliAmbito(ambito: AmbitoLicenza): void {
    this.ambito = ambito;
    if (!this.tipi.includes(this.tipo))
      this.tipo = this.tipi[0] ?? TipoSoggettoLicenza.Company;
  }

  public get listino(): LicensePublicCatalogModel | undefined {
    return (this.listini ?? []).find(l => l.ambito === this.ambito && l.tipoSoggetto === this.tipo);
  }

  public nomeFunzione(ambito: AmbitoLicenza): string {
    return this.transloco.translate('pages.license.function' + ambito);
  }

  // ---------------------------------------------------------------- schede

  public nome(p: LicensePlanModel): string {
    return p.descrizione || p.codice;
  }

  /** piano consigliato: Standard */
  public isConsigliato(p: LicensePlanModel): boolean {
    return p.livello === LivelloLicenza.Standard;
  }

  public prezzoPeriodo(p: LicensePlanModel): number {
    return this.annuale ? p.prezzoAnnuale : p.prezzoMensile;
  }

  /** prezzo mostrato in grande: al mese (con l'annuale, l'importo annuo diviso per 12) */
  public prezzoAlMese(p: LicensePlanModel): number {
    return this.annuale ? p.prezzoAnnuale / 12 : p.prezzoMensile;
  }

  /** risparmio dell'annuale rispetto a 12 mensilita' (percentuale intera; 0 se non c'e') */
  public risparmio(p: LicensePlanModel): number {
    if (!p.prezzoMensile)
      return 0;
    return Math.max(0, Math.round((1 - p.prezzoAnnuale / (p.prezzoMensile * 12)) * 100));
  }

  public get risparmioMassimo(): number {
    return this.showcaseService.FreeOnly ? 0 : Math.max(0, ...this.pianiVisibili.map(p => this.risparmio(p)));
  }

  public euro(valore: number): string {
    return valore.toLocaleString(this.transloco.getActiveLang(), { style: 'currency', currency: this.listino?.valuta || 'EUR', minimumFractionDigits: 2 });
  }

  /** funzioni comprese: quella del listino; con il Cumulativo le funzioni della pagina (es. applicativo completo),
   *  oppure, se la pagina non ne elenca altre, "tutte le funzioni" senza nominare applicativi assenti dal ramo */
  public get funzioniIncluse(): string {
    if (this.ambito !== AmbitoLicenza.Cumulativo)
      return this.nomeFunzione(this.ambito);
    const altre = (this.c.ambiti ?? []).filter(a => a !== AmbitoLicenza.Cumulativo);
    return altre.length
      ? altre.map(a => this.nomeFunzione(a)).join(', ')
      : this.transloco.translate('showcase.pricingPage.allFunctions');
  }

  /** applicativi di "Include: ...": ognuno porta alla sua sezione della pagina Funzionalita' (vuoto = "tutte le funzioni") */
  public get ambitiInclusi(): AmbitoLicenza[] {
    if (this.ambito !== AmbitoLicenza.Cumulativo)
      return [this.ambito];
    return (this.c.ambiti ?? []).filter(a => a !== AmbitoLicenza.Cumulativo);
  }

  public apriFunzione(ambito: AmbitoLicenza): void {
    this.navCtrl.navigateRoot('/features', { queryParams: { ambito } });
  }

  /** riga dell'assistenza nella scheda del piano: nel Free senza tempi di risposta garantiti (ANALISI_INFRASTRUCTURE_LANCIO_BETA.md §10-ter) */
  public assistenza(p: LicensePlanModel): string {
    return p.livello === LivelloLicenza.Free ? 'pages.licenseSubscribe.supportFree' : 'pages.licenseSubscribe.support';
  }

  /** limiti del piano per la funzione: Presenze utenti, CRM clienti, Documentale spazio, Cumulativo tutti */
  public limiti(p: LicensePlanModel): string[] {
    const t = (k: string, par?: Record<string, unknown>) => this.transloco.translate('pages.licenseSubscribe.' + k, par);
    const tutti = this.ambito === AmbitoLicenza.Cumulativo;
    const out: string[] = [];
    if (tutti || this.ambito === AmbitoLicenza.AttendanceTracking)
      out.push(p.maxUtenti == null ? t('unlimitedUsers') : t('users', { max: p.maxUtenti }));
    if (tutti || this.ambito === AmbitoLicenza.Crm)
      out.push(p.maxClienti == null ? t('unlimitedClients') : t('clients', { max: p.maxClienti }));
    if (tutti || this.ambito === AmbitoLicenza.DocumentManagement)
      out.push(p.maxSpazioMB == null ? t('unlimitedStorage') : t('storage', { max: this.spazio(p.maxSpazioMB) }));
    return out;
  }

  /** assistenti AI (Claude, ChatGPT, Gemini) mostrati nelle schede dei piani che li comprendono */
  public readonly assistentiAi = ASSISTENTI_AI;

  /** integrazione con gli assistenti AI: compresa solo nei piani Pro (per ora solo presentazione, nessun controllo) */
  public conAi(p: LicensePlanModel): boolean {
    return p.livello === LivelloLicenza.Pro;
  }

  private spazio(mb: number): string {
    return mb >= 1024 ? (mb / 1024).toLocaleString(this.transloco.getActiveLang(), { maximumFractionDigits: 1 }) + ' GB' : mb + ' MB';
  }

  // ---------------------------------------------------------------- pulsanti

  /** registrazione dell'azienda o dello studio del listino scelto (si parte dal Free e si sceglie il piano dopo il login) */
  public cta(p: LicensePlanModel): string {
    if (this.prezzoPeriodo(p) === 0)
      return this.transloco.translate('showcase.pricingPage.start');
    return this.transloco.translate('pages.licenseSubscribe.choose', { piano: this.nome(p) });
  }

  /** registrazione con il tipo gia' scelto: listino degli studi -> Studio, altrimenti Azienda */
  public scegli(): void {
    this.navCtrl.navigateRoot('/register', { queryParams: { tipo: this.tipo === TipoSoggettoLicenza.FinancialAdvisor ? 'studio' : 'azienda' } });
  }

  public vai(url: string): void {
    this.navCtrl.navigateRoot(url);
  }
}
