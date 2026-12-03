import { Component, ChangeDetectionStrategy, OnInit, OnDestroy } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { Subscription } from 'rxjs';
import { TranslocoService } from '@jsverse/transloco';
import { NavController } from '@ionic/angular';
import { ShowcaseService } from '../../../Utility/infrastructure/showcase.service';
import { ShowcaseContenuti, ShowcaseVoce } from '../../../Utility/infrastructure/showcase.model';

// Showcase: funzionalita' del prodotto. Template: i testi sono in ShowcaseService.Contenuti.features.
// Le voci con il dettaglio si aprono in un dialog minimale (ion-modal inline, senza pulsanti conferma/annulla).
@Component({
  selector: 'app-showcase-features-page',
  templateUrl: './showcase-features-page.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class ShowcaseFeaturesPageComponent implements OnInit, OnDestroy {

  public readonly title: string;

  /** voce mostrata nel dialog di dettaglio (null = dialog chiuso) */
  public dettaglio: ShowcaseVoce | null = null;

  private routeSub?: Subscription;

  constructor(public showcaseService: ShowcaseService,
              private navCtrl: NavController,
              private transloco: TranslocoService,
              private route: ActivatedRoute) {
    this.title = this.transloco.translate('showcase.menu.features');
  }

  /** /features?ambito=N (da "Include: ..." della pagina Piani): porta al gruppo dell'applicativo, se c'e' */
  ngOnInit(): void {
    this.routeSub = this.route.queryParamMap.subscribe(q => {
      const ambito = Number(q.get('ambito'));
      if (!ambito)
        return;
      const indice = (this.c.gruppi ?? []).findIndex(g => g.ambito === ambito);
      if (indice >= 0)
        setTimeout(() => this.vaiAlGruppo(indice), 300);
    });
  }

  ngOnDestroy(): void {
    this.routeSub?.unsubscribe();
  }

  public get c(): ShowcaseContenuti['features'] {
    return this.showcaseService.Contenuti.features;
  }

  /** bottoni del riquadro finale: con la modalita' piani "Solo Free" "Prova gratis" diventa "Registrati" e "Vedi i prezzi" "Vedi i piani" */
  public get ctaPrimaria(): string {
    return this.showcaseService.FreeOnly
      ? this.transloco.translate('showcase.soloFree.registrati')
      : this.showcaseService.Contenuti.home.ctaPrimaria;
  }

  public get ctaPrezzi(): string {
    return this.transloco.translate(this.showcaseService.FreeOnly ? 'showcase.soloFree.vediPiani' : 'showcase.featuresPage.seePrices');
  }

  /** indice dei gruppi: porta al blocco del gruppo scelto */
  public vaiAlGruppo(indice: number): void {
    document.getElementById('nvx-sc-gruppo-' + indice)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  public apriDettaglio(voce: ShowcaseVoce): void {
    this.dettaglio = voce;
  }

  public chiudiDettaglio(): void {
    this.dettaglio = null;
  }

  public vai(url: string): void {
    this.navCtrl.navigateRoot(url);
  }
}
