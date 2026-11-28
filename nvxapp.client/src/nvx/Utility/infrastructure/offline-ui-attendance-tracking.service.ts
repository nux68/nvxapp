import { Injectable } from '@angular/core';
import { AuthService } from './auth.service';
import { OfflineQueueSender, OfflineUiAction, iOfflineUiProvider } from './offline-ui.model';
import { NotaSpesaOfflineService } from '../GestionePresenze/nota-spesa-offline.service';
import { PresenzeOfflineDatiService } from '../GestionePresenze/presenze-offline-dati.service';
import { TimbraturaOfflineService } from '../GestionePresenze/timbratura-offline.service';

/*
 Lavoro senza rete di Gestione Presenze nel registro comune (ANALISI_INFRASTRUCTURE_OFFLINE.md, sezione 5; ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md
 e ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OFFLINE.md):
   - azioni: Timbratura in sede, Timbratura, Nota spese (pagine utilizzabili senza login, protette da attendanceOfflineGuard)
   - inviatori: le code delle timbrature e delle note spese, che partono con la credenziale del dispositivo al ritorno della rete
 Tiene anche aggiornata la copia locale dei dati di supporto (sedi, reparti - attivita', tipi di spesa...) quando c'e' il login e la rete:
 dopo il login e al ritorno della rete (le pagine la aggiornano anche quando si aprono).
*/
@Injectable({
  providedIn: 'root'
})
export class OfflineUiAttendanceTrackingService implements iOfflineUiProvider {

  constructor(private timbratureOffline: TimbraturaOfflineService,
              private noteSpeseOffline: NotaSpesaOfflineService,
              private datiOffline: PresenzeOfflineDatiService,
              authService: AuthService) {
    // login: dopo qualche istante (lo UserLoad deve aver finito) si scaricano i dati per il lavoro senza rete
    authService.Token$.subscribe(token => {
      if (token)
        setTimeout(() => { void this.datiOffline.Aggiorna(); }, 4000);
    });
    window.addEventListener('online', () => { void this.datiOffline.Aggiorna(); });
  }

  public get Actions(): OfflineUiAction[] {
    return [
      { key: 'at.timbraturaInSede', title: 'attendance.offline.timbraturaInSede', description: 'attendance.offline.timbraturaInSedeDesc', icon: 'qr-code-outline', url: '/timbraturaqroffline' },
      { key: 'at.timbratura', title: 'attendance.offline.timbratura', description: 'attendance.offline.timbraturaDesc', icon: 'finger-print', url: '/timeclockuseroffline' },
      { key: 'at.notaSpesa', title: 'attendance.offline.notaSpesa', description: 'attendance.offline.notaSpesaDesc', icon: 'wallet-outline', url: '/notaspesarequestoffline' },
    ];
  }

  public get Senders(): OfflineQueueSender[] {
    return [
      {
        key: 'at.timbrature',
        title: 'attendance.offline.codaTimbrature',
        pending: () => this.timbratureOffline.DaInviare,
        send: context => this.timbratureOffline.inviaConCredenziale(context),
      },
      {
        key: 'at.noteSpese',
        title: 'attendance.offline.codaNoteSpese',
        pending: () => this.noteSpeseOffline.DaInviare(),
        send: context => this.noteSpeseOffline.inviaConCredenziale(context),
      },
    ];
  }
}
