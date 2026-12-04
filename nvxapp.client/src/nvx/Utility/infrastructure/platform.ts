/*
 true nel browser, false durante il prerender alla build (ANALISI_INFRASTRUCTURE_SEO.md, fase F3, verifica V3):
 nel prerender non esistono window, document, localStorage, navigator del browser. Il codice che li usa all'avvio
 (costruttori dei servizi, AppComponent) va protetto con IS_BROWSER; nel browser tutto resta com'era.
*/
export const IS_BROWSER: boolean = typeof window !== 'undefined' && typeof document !== 'undefined';

/** window.matchMedia nel browser; nel prerender una media query che non corrisponde e non cambia mai */
export function matchMediaSafe(query: string): MediaQueryList {
  if (IS_BROWSER && typeof window.matchMedia === 'function')
    return window.matchMedia(query);
  return {
    matches: false, media: query, onchange: null,
    addEventListener: () => { }, removeEventListener: () => { }, addListener: () => { }, removeListener: () => { },
    dispatchEvent: () => false,
  } as MediaQueryList;
}
