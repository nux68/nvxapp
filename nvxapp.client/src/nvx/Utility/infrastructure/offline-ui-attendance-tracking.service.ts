import { Injectable } from '@angular/core';
import { OfflineQueueSender, OfflineUiAction, iOfflineUiProvider } from './offline-ui.model';

/*
 Lavoro senza rete di Gestione Presenze nel registro comune (ANALISI_INFRASTRUCTURE_OFFLINE.md, sezione 5).
 In Infrastructure e' vuoto: lo valorizza il ramo AttendanceTracking (timbrature e note spese senza rete).
*/
@Injectable({
  providedIn: 'root'
})
export class OfflineUiAttendanceTrackingService implements iOfflineUiProvider {
  public get Actions(): OfflineUiAction[] { return []; }
  public get Senders(): OfflineQueueSender[] { return []; }
}
