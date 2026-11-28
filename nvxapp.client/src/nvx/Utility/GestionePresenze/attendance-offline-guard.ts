import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../infrastructure/auth.service';
import { KioskOfflineService } from './kiosk-offline.service';

/**
 Rotte offline di Presenze (timbratura in sede, timbratura, nota spese, kiosk): identita' offline e PIN locale li controlla il punto unico
 comune (`consentiOffline`, tramite `data: { offline: true }` + `offlineOr(...)`), con il login restano ruolo e applicativo come per le
 rotte normali. Qui resta solo cio' che e' di Presenze: senza login la pagina Kiosk si apre solo sul tablet registrato come kiosk
 (token della sede sul dispositivo). Con il login non fa nulla (valgono ruolo e applicativo).
 NB: e' un aiuto all'interfaccia; la coda la accetta solo il server (credenziale, amministratore, token del kiosk della sede).
*/
export const soloKioskRegistrato: CanActivateFn = () =>
  inject(AuthService).Token != null || !!inject(KioskOfflineService).Registrazione() || inject(Router).createUrlTree(['/offlinework']);
