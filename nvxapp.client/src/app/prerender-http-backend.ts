import { Injectable } from '@angular/core';
import { HttpBackend, HttpErrorResponse, HttpEvent, HttpRequest, HttpResponse } from '@angular/common/http';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { Observable, of, throwError } from 'rxjs';

/*
 Chiamate HTTP durante il prerender alla build (ANALISI_INFRASTRUCTURE_SEO.md, fase F3): non c'e' nessun server.
   - assets/... (traduzioni, testi delle pagine legali): letti dal disco, src/assets/...
   - tutto il resto (API): errore immediato 503, senza dialog (l'interceptor li apre solo per success=false) e senza attese.
     I dati letti dal server (listino, dati del promotore, limiti del Free) arrivano poi nel browser.
 Solo nel bundle del prerender (AppServerModule).
*/
@Injectable()
export class NvxPrerenderHttpBackend implements HttpBackend {

  private static readonly Radici = [
    join(process.cwd(), 'src'),
    join(process.cwd(), 'nvxapp.client', 'src'),
  ];

  handle(req: HttpRequest<any>): Observable<HttpEvent<any>> {
    const percorso = req.url.split(/[?#]/)[0];
    const i = percorso.indexOf('assets/');
    if (i >= 0 && !percorso.includes('..')) {
      const relativo = percorso.substring(i);
      const radice = NvxPrerenderHttpBackend.Radici.find(r => existsSync(join(r, relativo)));
      if (radice) {
        const testo = readFileSync(join(radice, relativo), 'utf8').replace(/^\uFEFF/, '');
        const body = req.responseType === 'json' || relativo.endsWith('.json') && req.responseType !== 'text' ? JSON.parse(testo) : testo;
        return of(new HttpResponse({ status: 200, url: req.url, body }));
      }
      return throwError(() => new HttpErrorResponse({ status: 404, url: req.url, statusText: 'Not Found' }));
    }
    return throwError(() => new HttpErrorResponse({ status: 503, url: req.url, statusText: 'Prerender: nessun server' }));
  }
}
