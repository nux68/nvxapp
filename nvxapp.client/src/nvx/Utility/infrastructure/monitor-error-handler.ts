import { ErrorHandler, Injectable, Injector } from '@angular/core';
import { MonitorTrackerService } from './monitor-tracker.service';

/*
 Errori non gestiti del browser per il monitoraggio (ANALISI_INFRASTRUCTURE_MONITORAGGIO.md, M5): li passa a
 MonitorTrackerService (raggruppati per firma) e poi si comporta come il gestore predefinito (console).
 Il servizio si legge dall'Injector solo al primo errore: evita dipendenze circolari all'avvio.
*/
@Injectable()
export class MonitorErrorHandler extends ErrorHandler {

  private tracker: MonitorTrackerService | null = null;

  constructor(private injector: Injector) {
    super();
  }

  override handleError(error: any): void {
    try {
      this.tracker ??= this.injector.get(MonitorTrackerService);
      this.tracker.Errore(error?.rejection ?? error);
    } catch {
      // il registro degli errori non deve mai generare altri errori
    }
    super.handleError(error);
  }
}
