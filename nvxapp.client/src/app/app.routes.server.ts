import { RenderMode, ServerRoute } from '@angular/ssr';
import { LEGAL_DOCUMENTS } from '../nvx/Utility/infrastructure/legal-documents';

/*
 Rendering ibrido (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_SEO.md, §4.1.1, fase F3):
   - Prerender: HTML completo generato alla build (file statici serviti dal server .NET) per le pagine della vetrina e i documenti legali
   - Client: tutto il resto come prima (login, registrazione, area riservata). Anche "/": il suo reindirizzamento dipende dal browser
     (login se gia' fatto, altrimenti /home), quindi la pagina ufficiale della home e' /home.
 Le rotte sono le stesse in tutti i rami (vetrina di Infrastructure); cambiano solo i contenuti, generati con quelli del ramo.
 Allineare con SEO_PAGINE_PUBBLICHE (seo.service.ts) e con la sitemap (SeoEndpoint.cs).
*/
export const serverRoutes: ServerRoute[] = [
  { path: 'home', renderMode: RenderMode.Prerender },
  { path: 'features', renderMode: RenderMode.Prerender },
  { path: 'pricing', renderMode: RenderMode.Prerender },
  { path: 'about', renderMode: RenderMode.Prerender },
  { path: 'contact', renderMode: RenderMode.Prerender },
  { path: 'legal', renderMode: RenderMode.Prerender },
  { path: 'legal/:page', renderMode: RenderMode.Prerender, getPrerenderParams: async () => LEGAL_DOCUMENTS.map(d => ({ page: d.id })) },
  { path: '**', renderMode: RenderMode.Client },
];
