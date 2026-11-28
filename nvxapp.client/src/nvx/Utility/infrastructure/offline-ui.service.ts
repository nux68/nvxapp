import { Injectable } from '@angular/core';
import { OfflineQueueSender, OfflineUiAction, iOfflineUiProvider } from './offline-ui.model';
import { OfflineUiAttendanceTrackingService } from './offline-ui-attendance-tracking.service';

/*
 Registro del lavoro senza rete (ANALISI_INFRASTRUCTURE_OFFLINE.md, sezione 5): unisce le azioni e gli inviatori dei moduli.
 E' vuoto in Infrastructure e non conosce nessun modulo. Due modi per aggiungere un modulo:

   1. come le richieste (RequestUiService): un fornitore iOfflineUiProvider del ramo, iniettato nel costruttore e aggiunto
      all'elenco `fornitori` (stesso schema di request-ui-<ramo>.service.ts);
   2. a tempo di esecuzione: OfflineUiService.Register(fornitore), per un modulo che si registra da solo all'avvio.

 Le azioni e gli inviatori con la stessa chiave si contano una volta sola (vale il primo registrato).
*/
@Injectable({
  providedIn: 'root'
})
export class OfflineUiService {

  private registrati: iOfflineUiProvider[] = [];

  constructor(private attendanceTracking: OfflineUiAttendanceTrackingService) { }

  /** fornitori dei rami (vedi punto 1 sopra): in Infrastructure sono vuoti, li valorizzano i rami */
  private get fornitori(): iOfflineUiProvider[] {
    return [
      this.attendanceTracking,
    ];
  }

  private get tutti(): iOfflineUiProvider[] {
    return [...this.fornitori, ...this.registrati];
  }

  /** registra a tempo di esecuzione le azioni e gli inviatori di un modulo (punto 2 sopra) */
  public Register(provider: iOfflineUiProvider): void {
    if (!this.registrati.includes(provider))
      this.registrati.push(provider);
  }

  /** azioni della pagina "Lavoro senza rete", nell'ordine di registrazione */
  public get Actions(): OfflineUiAction[] {
    return this.unici(this.tutti.flatMap(p => p.Actions));
  }

  /** inviatori delle code dei moduli */
  public get Senders(): OfflineQueueSender[] {
    return this.unici(this.tutti.flatMap(p => p.Senders));
  }

  private unici<T extends { key: string }>(items: T[]): T[] {
    const viste = new Set<string>();
    return items.filter(i => !viste.has(i.key) && !!viste.add(i.key));
  }
}
