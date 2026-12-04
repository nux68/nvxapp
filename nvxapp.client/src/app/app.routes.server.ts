import { RenderMode, ServerRoute } from '@angular/ssr';

/*
 Rendering ibrido (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_SEO.md, §4.1.1, fase F3):
   - Prerender: HTML completo generato alla build (file statico servito da .NET/Caddy) per le pagine pubbliche
   - Client: tutto il resto come oggi (login, area riservata)
 Prova su /features (verifiche V1–V6) prima di estendere alle altre pagine pubbliche.
*/
export const serverRoutes: ServerRoute[] = [
  { path: 'features', renderMode: RenderMode.Prerender },
  { path: '**', renderMode: RenderMode.Client },
];
