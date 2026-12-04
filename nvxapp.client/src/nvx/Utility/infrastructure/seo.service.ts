import { Injectable, Inject } from '@angular/core';
import { IS_BROWSER } from './platform';
import { DOCUMENT } from '@angular/common';
import { Meta, Title } from '@angular/platform-browser';
import { NavigationEnd, Router } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import { filter } from 'rxjs';
import { SITE_NAME } from './site-name';
import { LanguageService } from './language.service';
import { LEGAL_DOCUMENTS } from './legal-documents';

/** pagine pubbliche da far trovare ai motori di ricerca: rotta -> chiave dei testi in seo.pages.<chiave> */
export const SEO_PAGINE_PUBBLICHE: Record<string, string> = {
  '/home': 'home',
  '/features': 'features',
  '/pricing': 'pricing',
  '/about': 'about',
  '/contact': 'contact',
  '/legal': 'legal',
};

const ID_JSON_LD = 'nvx-seo-jsonld';

/**
 * segnaposto dell'indirizzo del sito nelle pagine generate alla build (prerender, fase F3): alla build il dominio non si conosce.
 * Il server lo sostituisce, quando consegna la pagina, con App:PublicUrl (o l'indirizzo della richiesta): vedi Program.cs.
 * Deve restare uguale a SeoPrerenderOrigin in Program.cs.
 */
export const SEO_ORIGINE_PRERENDER = 'https://nvx-origine-pubblica.invalid';

/*
 Indicizzazione nei motori di ricerca (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_SEO.md, fase F1).
 A ogni cambio di pagina:
   - pagine pubbliche (SEO_PAGINE_PUBBLICHE e /legal/<id>): titolo "<pagina> | <nome del sito>", descrizione, canonical,
     Open Graph, Twitter card e JSON-LD (Organization + SoftwareApplication); robots "index, follow"
   - tutte le altre (login, area riservata, rotte sconosciute): robots "noindex, nofollow", titolo = nome del sito
 I testi sono in seo.* (i18n infrastructure); il cambio lingua ricarica la pagina, quindi basta applicarli alla navigazione.
 Avvio una volta da AppComponent.
*/
@Injectable({
  providedIn: 'root'
})
export class SeoService {

  private avviato = false;

  constructor(private router: Router,
              private title: Title,
              private meta: Meta,
              private transloco: TranslocoService,
              private languageService: LanguageService,
              @Inject(DOCUMENT) private document: Document) { }

  public Start(): void {
    if (this.avviato) return;
    this.avviato = true;

    this.router.events.pipe(filter((e): e is NavigationEnd => e instanceof NavigationEnd))
      .subscribe(e => this.applica(e.urlAfterRedirects));
  }

  /** rotta senza query e frammento; "/" vale come "/home" */
  public static Percorso(url: string): string {
    let p = (url || '/').split(/[?#]/)[0].replace(/\/+$/, '');
    if (p === '') p = '/home';
    return p;
  }

  private applica(url: string): void {
    const percorso = SeoService.Percorso(url);
    const chiave = SEO_PAGINE_PUBBLICHE[percorso];
    const legale = percorso.startsWith('/legal/') ? percorso.substring('/legal/'.length) : null;
    const docLegale = legale ? LEGAL_DOCUMENTS.find(d => d.id === legale) : undefined;

    if (!chiave && !docLegale) {
      this.title.setTitle(SITE_NAME);
      this.meta.updateTag({ name: 'robots', content: 'noindex, nofollow' });
      this.meta.removeTag("name='description'");
      this.rimuoviCanonical();
      this.rimuoviSocial();
      this.rimuoviJsonLd();
      return;
    }

    const t = (k: string) => this.transloco.translate(k, { siteName: SITE_NAME });
    const nomePagina = docLegale ? t(`legal.pages.${docLegale.id}`) : t(`seo.pages.${chiave}.title`);
    const descrizione = docLegale ? t('seo.pages.legalDoc.description') : t(`seo.pages.${chiave}.description`);
    const titolo = chiave === 'home' ? `${SITE_NAME} | ${nomePagina}` : `${nomePagina} | ${SITE_NAME}`;
    // nel prerender (fase F3) l'origine non si conosce: segnaposto, sostituito dal server con l'indirizzo pubblico
    const origine = IS_BROWSER ? (this.document.location?.origin ?? '') : SEO_ORIGINE_PRERENDER;
    const canonical = origine + percorso; // la home ha come indirizzo ufficiale /home ("/" reindirizza in base al browser)
    const immagine = origine + '/assets/icon/icon-512.png';

    this.title.setTitle(titolo);
    this.meta.updateTag({ name: 'robots', content: 'index, follow' });
    this.meta.updateTag({ name: 'description', content: descrizione });
    this.impostaCanonical(canonical);

    this.meta.updateTag({ property: 'og:type', content: 'website' });
    this.meta.updateTag({ property: 'og:site_name', content: SITE_NAME });
    this.meta.updateTag({ property: 'og:title', content: titolo });
    this.meta.updateTag({ property: 'og:description', content: descrizione });
    this.meta.updateTag({ property: 'og:url', content: canonical });
    this.meta.updateTag({ property: 'og:image', content: immagine });
    this.meta.updateTag({ property: 'og:locale', content: this.languageService.current === 'it' ? 'it_IT' : 'en_GB' });
    this.meta.updateTag({ name: 'twitter:card', content: 'summary' });
    this.meta.updateTag({ name: 'twitter:title', content: titolo });
    this.meta.updateTag({ name: 'twitter:description', content: descrizione });
    this.meta.updateTag({ name: 'twitter:image', content: immagine });

    this.impostaJsonLd([
      {
        '@context': 'https://schema.org',
        '@type': 'Organization',
        name: SITE_NAME,
        url: origine + '/',
        logo: immagine,
      },
      {
        '@context': 'https://schema.org',
        '@type': 'SoftwareApplication',
        name: SITE_NAME,
        applicationCategory: 'BusinessApplication',
        operatingSystem: 'Web, Android, iOS',
        description: t('seo.pages.home.description'),
        url: origine + '/',
        offers: { '@type': 'Offer', price: '0', priceCurrency: 'EUR' },
      },
    ]);
  }

  private impostaCanonical(href: string): void {
    let link = this.document.head.querySelector<HTMLLinkElement>("link[rel='canonical']");
    if (!link) {
      link = this.document.createElement('link');
      link.setAttribute('rel', 'canonical');
      this.document.head.appendChild(link);
    }
    link.setAttribute('href', href);
  }

  private rimuoviCanonical(): void {
    this.document.head.querySelector("link[rel='canonical']")?.remove();
  }

  private rimuoviSocial(): void {
    for (const p of ['og:type', 'og:site_name', 'og:title', 'og:description', 'og:url', 'og:image', 'og:locale'])
      this.meta.removeTag(`property='${p}'`);
    for (const n of ['twitter:card', 'twitter:title', 'twitter:description', 'twitter:image'])
      this.meta.removeTag(`name='${n}'`);
  }

  private impostaJsonLd(dati: object[]): void {
    let script = this.document.getElementById(ID_JSON_LD) as HTMLScriptElement | null;
    if (!script) {
      script = this.document.createElement('script');
      script.id = ID_JSON_LD;
      script.type = 'application/ld+json';
      this.document.head.appendChild(script);
    }
    script.textContent = JSON.stringify(dati);
  }

  private rimuoviJsonLd(): void {
    this.document.getElementById(ID_JSON_LD)?.remove();
  }
}
