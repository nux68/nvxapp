import { Component, ChangeDetectionStrategy, OnInit } from '@angular/core';
import { IonButton, IonIcon, IonLabel, IonNote, IonSegment, IonSegmentButton, IonSpinner } from '@ionic/angular';
import { TranslocoPipe } from '@jsverse/transloco';
import { Observable, map, of } from 'rxjs';
import { ApplicationType } from '../../../../../ClientServer-Service/Infrastructure/Account/Models/user-load-model';
import { WidgetDefinition, WidgetSize } from '../../../../../Utility/infrastructure/widget.model';
import { DashboardStato, ElementoDashboard, WidgetService } from '../../../../../Utility/infrastructure/widget.service';
import { VoceNavigabile } from '../../../../../Utility/infrastructure/main-menu.service';

/*
 Configurazione della propria dashboard (ANALISI_INFRASTRUCTURE_WIDGET.md), nelle pagine dei ruoli User, CompanyAdmin e
 CompanyPowerAdmin:
   - "Nella dashboard": un solo elenco, nell'ordine, con widget e collegamenti alle voci di menu mescolati (si spostano e si
     tolgono allo stesso modo); nella dashboard ogni cambio di tipo va a capo
   - due schede con quello che si puo' aggiungere: i widget (per applicativo) e le voci di menu (per sezione del menu)
 Il salvataggio lo comanda la pagina (barra dei pulsanti) con salva(); le chiavi salvate che il ramo non conosce
 o che oggi non sono disponibili si conservano in coda.
*/
@Component({
  selector: 'app-widget-config',
  templateUrl: './widget-config.component.html',
  styleUrls: ['./widget-config.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  imports: [IonButton, IonIcon, IonLabel, IonNote, IonSegment, IonSegmentButton, IonSpinner, TranslocoPipe]
})
export class WidgetConfigComponent implements OnInit {

  public caricamento = true;
  public configurabile = false;
  /** widget e collegamenti nella dashboard, nell'ordine */
  public elementi: ElementoDashboard[] = [];
  /** gruppi dei widget non ancora scelti, per applicativo (solo i gruppi con widget) */
  public gruppi: { application: ApplicationType | null, widgets: WidgetDefinition[] }[] = [];

  /** scheda aperta: widget o voci di menu da aggiungere */
  public scheda: 'widget' | 'menu' = 'widget';
  /** voci di menu non ancora collegate, per sezione del menu */
  public menuGruppi: { section: string, voci: (VoceNavigabile & { key: string })[] }[] = [];

  /** chiavi salvate ma non disponibili ora (altro ramo, applicativo disattivato, ruolo): si conservano */
  private conservate: string[] = [];

  constructor(private widgetService: WidgetService) { }

  ngOnInit() {
    this.carica();
  }

  public carica(): void {
    this.caricamento = true;
    this.widgetService.Carica().subscribe(stato => {
      this.applica(stato);
      this.caricamento = false;
    });
  }

  private applica(stato: DashboardStato): void {
    this.configurabile = stato.configurabile;
    this.elementi = this.widgetService.Elementi(stato);
    const disponibili = new Set([...this.widgetService.Disponibili.map(w => w.key), ...this.widgetService.VociMenuDisponibili.map(v => v.key)]);
    this.conservate = stato.configurata ? stato.chiavi.filter(k => !disponibili.has(WidgetService.ChiaveBase(k))) : [];
    this.costruisciGruppi();
  }

  private costruisciGruppi(): void {
    const scelti = new Set(this.elementi.map(e => e.key));

    const gruppi: { application: ApplicationType | null, widgets: WidgetDefinition[] }[] = [];
    for (const w of this.widgetService.Disponibili.filter(x => !scelti.has(x.key))) {
      const app = w.application ?? null;
      let g = gruppi.find(x => x.application === app);
      if (!g) {
        g = { application: app, widgets: [] };
        gruppi.push(g);
      }
      g.widgets.push(w);
    }
    this.gruppi = gruppi;

    const menuGruppi: { section: string, voci: (VoceNavigabile & { key: string })[] }[] = [];
    for (const v of this.widgetService.VociMenuDisponibili.filter(x => !scelti.has(x.key))) {
      let g = menuGruppi.find(x => x.section === v.section);
      if (!g) {
        g = { section: v.section, voci: [] };
        menuGruppi.push(g);
      }
      g.voci.push(v);
    }
    this.menuGruppi = menuGruppi;
  }

  /** dimensioni che si possono scegliere per l'elemento (vuoto: niente scelta) */
  public dimensioni(e: ElementoDashboard): WidgetSize[] {
    const d = e.widget ? WidgetService.DimensioniAmmesse(e.widget) : [];
    return d.length > 1 ? d : [];
  }

  public dimensione(e: ElementoDashboard): WidgetSize | undefined {
    return WidgetService.DimensioneEffettiva(e);
  }

  public impostaDimensione(e: ElementoDashboard, d: WidgetSize): void {
    this.elementi = this.elementi.map(x => x.key === e.key ? { ...x, size: d } : x);
  }

  public rigaIntera(e: ElementoDashboard): boolean {
    return WidgetService.RigaIntera(e);
  }

  public alternaRigaIntera(e: ElementoDashboard): void {
    this.elementi = this.elementi.map(x => x.key === e.key ? { ...x, size: x.size === 'large' ? undefined : 'large' } : x);
  }

  /** chiave di traduzione del nome dell'applicativo */
  public nomeApplicativo(application: ApplicationType | null | undefined): string {
    return 'widgets.application.' + (application ?? 0);
  }

  public aggiungi(w: WidgetDefinition): void {
    this.elementi = WidgetService.InCimaPrima([...this.elementi, { key: w.key, widget: w }]);
    this.costruisciGruppi();
  }

  /** l'elemento si puo' spostare nel verso indicato (il widget "in cima" resta fermo e nessuno gli passa sopra) */
  public spostabile(indice: number, verso: -1 | 1): boolean {
    const j = indice + verso;
    return j >= 0 && j < this.elementi.length && !this.elementi[indice].widget?.inCima && !this.elementi[j].widget?.inCima;
  }

  public aggiungiMenu(v: VoceNavigabile & { key: string }): void {
    this.elementi = [...this.elementi, { key: v.key, voce: v }];
    this.costruisciGruppi();
  }

  public rimuovi(e: ElementoDashboard): void {
    this.elementi = this.elementi.filter(x => x.key !== e.key);
    this.costruisciGruppi();
  }

  public sposta(indice: number, verso: -1 | 1): void {
    const j = indice + verso;
    if (!this.spostabile(indice, verso))
      return;
    const lista = [...this.elementi];
    [lista[indice], lista[j]] = [lista[j], lista[indice]];
    this.elementi = lista;
  }

  /** i widget predefiniti al posto dei widget scelti; i collegamenti restano, in coda */
  public ripristina(): void {
    this.elementi = WidgetService.InCimaPrima([
      ...this.widgetService.Predefiniti.map(w => ({ key: w.key, widget: w } as ElementoDashboard)),
      ...this.elementi.filter(e => e.voce)
    ]);
    this.costruisciGruppi();
  }

  /** salva la configurazione; true se salvata */
  public salva(): Observable<boolean> {
    if (!this.configurabile)
      return of(false);
    return this.widgetService.Salva([...WidgetService.ChiaviDa(this.elementi), ...this.conservate]).pipe(
      map(stato => {
        if (stato)
          this.applica(stato);
        return stato != null;
      }));
  }
}
