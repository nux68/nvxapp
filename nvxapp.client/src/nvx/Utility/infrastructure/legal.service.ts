import { Injectable, computed, signal } from '@angular/core';
import { HttpBackend, HttpClient } from '@angular/common/http';
import { Observable, catchError, of, shareReplay } from 'rxjs';
import { GenericRequest } from '../../ClientServer-Service/ModelsBase/generic-request';
import { BaseConfigurationService } from '../../ClientServer-Service/Infrastructure/BaseConfiguration/base-configuration.service';
import { PublicInfoGetInModel, PublicInfoGetOutModel } from '../../ClientServer-Service/Infrastructure/BaseConfiguration/Models/base-configuration-model';
import { LicenseService } from '../../ClientServer-Service/Infrastructure/License/license.service';
import { LegalAcceptanceService } from '../../ClientServer-Service/Infrastructure/Legal/legal-acceptance.service';
import { LegalDocument, legalUpdated, legalVersion } from './legal-documents';
import { FreePlanLimitsGetInModel, FreePlanLimitsGetOutModel } from '../../ClientServer-Service/Infrastructure/License/Models/license-model';
import { TranslocoService } from '@jsverse/transloco';
import { withBuildVersion } from './build-version';
import { LanguageService } from './language.service';
import { SITE_NAME } from './site-name';

/** una sezione di una pagina legale (testi in src/assets/legal/<lingua>.json) */
export interface LegalSection {
  /** titolo della sezione (nelle FAQ: la domanda) */
  h?: string;
  /** paragrafi */
  p?: string[];
  /** elenco puntato */
  ul?: string[];
  /** tabella (es. elenco dei sub-responsabili) */
  table?: { head: string[]; rows: string[][] };
  /** blocco dinamico al posto del testo: "limits" = limiti del piano Free letti dal server */
  block?: 'limits';
}

export interface LegalPageText {
  intro?: string;
  sections: LegalSection[];
}

export type LegalTexts = Record<string, LegalPageText>;

/** pezzo di un testo: semplice oppure collegamento a un'altra pagina ([testo](/legal/privacy)) */
export interface LegalSegment {
  text: string;
  url?: string;
}

/*
 Dati e testi delle pagine legali pubbliche (ANALISI_INFRASTRUCTURE_LANCIO_BETA.md §10-quater).
 - I testi lunghi stanno in src/assets/legal/<lingua>.json, caricati solo quando si apre una pagina legale (non pesano sul caricamento
   delle traduzioni dell'app) e tenuti separati dai testi dell'interfaccia: un consulente puo' rivederli senza toccare il resto.
 - I dati del promotore (BaseConfiguration, modificabili dal SuperUser) e i limiti del piano Free (impostazioni Licenze_*_Free) si leggono
   dal server senza login; nei testi sono segnaposto {promotore}, {email}, {pec}, {indirizzo}, {dataInizio}, {servizio},
   {utenti}, {clienti}, {spazio}, {file}, {versioni}, {domandeAI}, {sedi}, {reparti}, {dipendentiSenzaAccesso}, {giorniExport}: un dato vuoto o non letto diventa "in corso di definizione",
   mai un dato inventato.
*/
@Injectable({
  providedIn: 'root'
})
export class LegalService {

  private readonly http: HttpClient;
  private readonly info = signal<PublicInfoGetOutModel | null>(null);
  private readonly limits = signal<FreePlanLimitsGetOutModel | null>(null);
  private textsRequest?: Observable<LegalTexts>;
  private dataRequested = false;

  /** limiti del piano Free letti dal server (null finche' non arrivano o se la lettura fallisce) */
  public readonly freeLimits = this.limits.asReadonly();

  /** segnaposto -> valore, per la lingua corrente */
  public readonly values = computed<Record<string, string>>(() => this.buildValues());

  constructor(httpBackend: HttpBackend,
              private baseConfigurationService: BaseConfigurationService,
              private licenseService: LicenseService,
              private legalAcceptanceService: LegalAcceptanceService,
              private transloco: TranslocoService,
              private languageService: LanguageService) {
    this.http = new HttpClient(httpBackend);
  }

  /** legge (una volta sola) i dati del promotore e i limiti del Free; un errore lascia i segnaposto neutri */
  public loadData(): void {
    if (this.dataRequested)
      return;
    this.dataRequested = true;
    // versioni di condizioni, informativa e DPA: le decide il server (BETA64)
    this.legalAcceptanceService.loadVersions();
    this.baseConfigurationService.PublicInfoGet(new GenericRequest<PublicInfoGetInModel>(PublicInfoGetInModel)).subscribe({
      next: res => { if (res.success && res.data) this.info.set(res.data); },
      error: () => { this.dataRequested = false; }
    });
    this.licenseService.FreePlanLimitsGet(new GenericRequest<FreePlanLimitsGetInModel>(FreePlanLimitsGetInModel)).subscribe({
      next: res => { if (res.success && res.data) this.limits.set(res.data); },
      error: () => { this.dataRequested = false; }
    });
  }

  /**
   * versione del documento mostrata in testa alla pagina: per condizioni d'uso, informativa e DPA (che si accettano) quella decisa dal server,
   * quando e' arrivata; per le altre pagine, e come ripiego, quella di legal-documents.ts
   */
  public versionOf(doc: LegalDocument): string {
    return this.legalAcceptanceService.versionOf(doc.id)?.version ?? legalVersion(doc);
  }

  public updatedOf(doc: LegalDocument): string {
    return this.legalAcceptanceService.versionOf(doc.id)?.updated ?? legalUpdated(doc);
  }

  /** testi di tutte le pagine nella lingua corrente (una sola richiesta, poi in memoria) */
  public texts(): Observable<LegalTexts> {
    return this.textsRequest ??= this.http.get<LegalTexts>(withBuildVersion(`assets/legal/${this.languageService.current}.json`)).pipe(
      catchError(() => {
        this.textsRequest = undefined;
        return of({} as LegalTexts);
      }),
      shareReplay(1)
    );
  }

  /** sostituisce i segnaposto {nome} con i valori; un segnaposto sconosciuto resta com'e' */
  public fill(text: string): string {
    const values = this.values();
    return text.replace(/\{(\w+)\}/g, (all, name: string) => values[name] ?? all);
  }

  /** testo con segnaposto riempiti, diviso in pezzi semplici e collegamenti [testo](/url) */
  public segments(text: string): LegalSegment[] {
    const result: LegalSegment[] = [];
    const filled = this.fill(text);
    const pattern = /\[([^\]]+)\]\((\/[^)\s]*)\)/g;
    let last = 0;
    for (let m = pattern.exec(filled); m; m = pattern.exec(filled)) {
      if (m.index > last)
        result.push({ text: filled.substring(last, m.index) });
      result.push({ text: m[1], url: m[2] });
      last = m.index + m[0].length;
    }
    if (last < filled.length)
      result.push({ text: filled.substring(last) });
    return result;
  }

  /** data aaaa-mm-gg in lettere, nella lingua corrente */
  public formatDate(iso: string | null | undefined): string {
    if (!iso)
      return '';
    const date = new Date(iso.length === 10 ? iso + 'T00:00:00' : iso);
    return isNaN(date.getTime()) ? '' : new Intl.DateTimeFormat(this.languageService.locale, { day: 'numeric', month: 'long', year: 'numeric' }).format(date);
  }

  private buildValues(): Record<string, string> {
    const t = (key: string) => this.transloco.translate('legal.common.' + key);
    const undefinedText = t('undefined');
    const info = this.info();
    const limits = this.limits();
    const text = (v: string | null | undefined) => v?.trim() ? v.trim() : undefinedText;
    // limite numerico: non letto = "in corso di definizione", vuoto = senza limite
    const limit = (loaded: boolean, v: number | null | undefined, unit: string = '') => !loaded ? undefinedText : v == null ? t('unlimited') : `${v}${unit}`;
    const has = limits != null;
    return {
      promotore: text(info?.promoterName),
      email: text(info?.contactEmail),
      pec: text(info?.pecEmail),
      indirizzo: text(info?.promoterAddress),
      dataInizio: info?.projectStartDate ? this.formatDate(info.projectStartDate) : undefinedText,
      servizio: info?.serviceName?.trim() ? info.serviceName.trim() : SITE_NAME,
      utenti: limit(has, limits?.maxUtenti),
      clienti: limit(has, limits?.maxClienti),
      spazio: limit(has, limits?.maxSpazioMB, ' MB'),
      file: limit(has, limits?.maxFileMB, ' MB'),
      versioni: limit(has, limits?.maxVersioni),
      domandeAI: limit(has, limits?.maxDomandeAIMese),
      sedi: limit(has, limits?.maxSedi),
      reparti: limit(has, limits?.maxReparti),
      dipendentiSenzaAccesso: limit(has, limits?.maxDipendentiSenzaAccesso),
      // giorni di conservazione degli export: vuoto = non si cancellano in automatico
      giorniExport: limit(has, limits?.giorniExport, ' ' + t('days'))
    };
  }

}
