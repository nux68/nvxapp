import { NgModule } from '@angular/core';
import { HttpBackend } from '@angular/common/http';
import { ServerModule } from '@angular/platform-server';
import { provideServerRendering, withRoutes } from '@angular/ssr';
import { AppModule } from './app.module';
import { AppComponent } from './app.component';
import { serverRoutes } from './app.routes.server';
import { TRANSLOCO_LOADER } from '@jsverse/transloco';
import { NvxServerTranslocoLoader } from './i18n.server-loader';
import { NvxPrerenderHttpBackend } from './prerender-http-backend';

/** modulo dell'app per il prerender alla build (ANALISI_INFRASTRUCTURE_SEO.md, fase F3) */
@NgModule({
  imports: [AppModule, ServerModule],
  providers: [
    provideServerRendering(withRoutes(serverRoutes)),
    { provide: TRANSLOCO_LOADER, useClass: NvxServerTranslocoLoader }, // traduzioni lette dal disco
    { provide: HttpBackend, useClass: NvxPrerenderHttpBackend }, // assets dal disco, API in errore immediato
  ],
  bootstrap: [AppComponent],
})
export class AppServerModule { }
