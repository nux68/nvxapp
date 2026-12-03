import { Component, ChangeDetectionStrategy, ChangeDetectorRef, OnDestroy, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { NavController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { Subscription } from 'rxjs';
import {
  LEGAL_DOCUMENTS, LEGAL_GROUPS, LEGAL_SHOW_REVIEW_NOTICE, LegalDocument, LegalGroup, legalUrl
} from '../../../Utility/infrastructure/legal-documents';
import { LegalPageText, LegalSegment, LegalService } from '../../../Utility/infrastructure/legal.service';
import { ShowcaseService } from '../../../Utility/infrastructure/showcase.service';

interface LimitRow { label: string; value: string }

/*
 Pagine legali e informative pubbliche (ANALISI_INFRASTRUCTURE_LANCIO_BETA.md §10-quater): una sola pagina per tutti i documenti.
 Rotta /legal/<id>: titolo, versione e data in testa, testo da assets/legal/<lingua>.json con i segnaposto riempiti dal server
 (dati del promotore, limiti del piano Free). Rotta /legal senza id: elenco di tutti i documenti.
 Pubbliche: si vedono anche dopo il login (non hanno la guardia dello showcase).
*/
@Component({
  selector: 'app-legal-page',
  templateUrl: './legal-page.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class LegalPageComponent implements OnInit, OnDestroy {

  public title = '';
  public doc: LegalDocument | null = null;
  public text: LegalPageText | null = null;
  public textMissing = false;
  public readonly groups: LegalGroup[] = LEGAL_GROUPS;

  private routeSub?: Subscription;
  private textSub?: Subscription;

  constructor(private route: ActivatedRoute,
              private navCtrl: NavController,
              private transloco: TranslocoService,
              private cdr: ChangeDetectorRef,
              public legalService: LegalService,
              public showcaseService: ShowcaseService) { }

  ngOnInit(): void {
    this.legalService.loadData();
    this.routeSub = this.route.paramMap.subscribe(params => this.apri(params.get('page')));
  }

  ngOnDestroy(): void {
    this.routeSub?.unsubscribe();
    this.textSub?.unsubscribe();
  }

  private apri(id: string | null): void {
    this.textSub?.unsubscribe();
    this.doc = LEGAL_DOCUMENTS.find(x => x.id === id) ?? null;
    this.text = null;
    this.textMissing = false;
    this.title = this.transloco.translate(this.doc ? 'legal.pages.' + this.doc.id : 'legal.index.title');
    if (this.doc) {
      const idDoc = this.doc.id;
      this.textSub = this.legalService.texts().subscribe(texts => {
        this.text = texts[idDoc] ?? null;
        this.textMissing = this.text == null;
        this.cdr.markForCheck();
      });
    }
    this.cdr.markForCheck();
  }

  public get isIndex(): boolean { return this.doc == null; }

  // versione e data: per condizioni, informativa e DPA le decide il server (BETA64), per le altre pagine legal-documents.ts
  public get version(): string { return this.doc ? this.legalService.versionOf(this.doc) : ''; }
  public get updated(): string { return this.doc ? this.legalService.formatDate(this.legalService.updatedOf(this.doc)) : ''; }
  public get showReviewNotice(): boolean { return LEGAL_SHOW_REVIEW_NOTICE && this.doc?.review === true; }

  public documentsOf(group: LegalGroup): LegalDocument[] {
    return LEGAL_DOCUMENTS.filter(x => x.group === group);
  }

  public titleOf(id: string): string { return this.transloco.translate('legal.pages.' + id); }

  public segments(text: string): LegalSegment[] { return this.legalService.segments(text); }

  public fill(text: string): string { return this.legalService.fill(text); }

  /** righe del blocco "limits": limiti del piano Free letti dal server */
  public get limitRows(): LimitRow[] {
    const v = this.legalService.values();
    const l = this.legalService.freeLimits();
    const t = (k: string) => this.transloco.translate('legal.limits.' + k);
    return [
      { label: t('users'), value: v['utenti'] },
      { label: t('customers'), value: v['clienti'] },
      { label: t('space'), value: v['spazio'] },
      { label: t('file'), value: v['file'] },
      { label: t('versions'), value: v['versioni'] },
      { label: t('aiQuestions'), value: v['domandeAI'] },
      { label: t('locations'), value: v['sedi'] },
      { label: t('departments'), value: v['reparti'] },
      { label: t('employeesNoAccess'), value: v['dipendentiSenzaAccesso'] },
      { label: t('exportDays'), value: v['giorniExport'] },
      { label: t('email'), value: l == null ? this.transloco.translate('legal.common.undefined') : t(l.emailNotifiche ? 'emailYes' : 'emailNo') }
    ];
  }

  /** con "Tutti i piani" la pagina del Free rimanda ai prezzi; con "Solo Free" nessun riferimento ad altri piani */
  public get showPlansLink(): boolean { return this.doc?.id === 'freePlan' && !this.showcaseService.FreeOnly; }

  /** applicativi inclusi nel piano Free, se la vetrina del ramo li definisce (punto di estensione: ShowcaseContenuti.freePlan) */
  public get freePlanApps() { return this.doc?.id === 'freePlan' ? this.showcaseService.Contenuti.freePlan : undefined; }

  public vaiFunzioni(ambito: number): void {
    this.navCtrl.navigateForward('/features', { queryParams: { ambito } });
  }

  public vai(url: string): void {
    this.navCtrl.navigateForward(url);
  }

  public readonly urlOf = legalUrl;
}
