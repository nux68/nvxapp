import { Injectable } from '@angular/core';
import { Translation, TranslocoLoader } from '@jsverse/transloco';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { Observable, of } from 'rxjs';
import { DEFAULT_LANGUAGE } from '../nvx/Utility/infrastructure/language.service';
import { I18N_FOLDERS } from '../nvx/Utility/infrastructure/i18n-folders';
import { deepMerge } from '../nvx/Utility/infrastructure/i18n.providers';

/*
 Traduzioni per il prerender alla build (ANALISI_INFRASTRUCTURE_SEO.md, fase F3): nel prerender le chiamate HTTP relative
 (assets/i18n/...) non arrivano a nessun server, quindi i file si leggono dal disco (src/assets/i18n/<cartella>/<lingua>.json).
 Stessa unione di NvxTranslocoLoader: italiano di base, poi la lingua richiesta. Solo nel bundle del prerender.
*/
@Injectable()
export class NvxServerTranslocoLoader implements TranslocoLoader {

  private static readonly Radici = [
    join(process.cwd(), 'src', 'assets', 'i18n'),
    join(process.cwd(), 'nvxapp.client', 'src', 'assets', 'i18n'),
  ];

  getTranslation(lang: string): Observable<Translation> {
    const radice = NvxServerTranslocoLoader.Radici.find(r => existsSync(r));
    if (!radice)
      throw new Error('Prerender: cartella delle traduzioni non trovata (' + NvxServerTranslocoLoader.Radici.join(', ') + ')');
    const lingue = lang === DEFAULT_LANGUAGE ? [lang] : [DEFAULT_LANGUAGE, lang];
    let tutto: Translation = {};
    for (const l of lingue)
      for (const cartella of I18N_FOLDERS) {
        const file = join(radice, cartella, `${l}.json`);
        if (existsSync(file))
          tutto = deepMerge(tutto, JSON.parse(readFileSync(file, 'utf8').replace(/^\uFEFF/, '')));
      }
    return of(tutto);
  }
}
