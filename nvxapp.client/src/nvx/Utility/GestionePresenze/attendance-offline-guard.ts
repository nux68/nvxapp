import { inject } from '@angular/core';
import { CanActivateFn, NavigationCancel, NavigationEnd, NavigationError, Router } from '@angular/router';
import { filter, take } from 'rxjs';
import { ApplicationType } from '../../ClientServer-Service/Infrastructure/Account/Models/user-load-model';
import { AuthService } from '../infrastructure/auth.service';
import { OfflineStoreService } from '../infrastructure/offline-store.service';

/**
 Guardia delle pagine di Gestione Presenze che si usano anche SENZA login, con l'identita' offline del dispositivo (timbrature e note spese
 senza rete). Va messa PRIMA delle altre guardie della rotta: RouteService vi aggiunge applicationGuard, che senza login non vedrebbe
 l'applicativo.
   - collegato normalmente: come le rotte normali di queste pagine (ruolo User, RoleGuard4User) e applicativo Presenze attivo per l'azienda
   - non collegato ma con un'identita' offline valida: va bene; l'applicativo si segna attivo SOLO per la durata di questa navigazione
     (si ripristina a navigazione finita, annullata o fallita): non apre nessun'altra pagina, perche' la guardia e' sulle sole tre rotte *offline
     e ogni altra rotta ha le sue guardie di ruolo (senza login nessun ruolo)
   - altrimenti: login
 Il login normale sostituisce comunque l'impostazione (UserNavigationService.UserPush) e il logout la azzera (AuthService.Token = null).
 NB: e' un aiuto all'interfaccia; ogni invio lo ricontrolla il server (credenziale, ruolo, applicativo).
*/
export const attendanceOfflineGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);
  if (authService.Token != null)
    return (authService.IsUser && authService.hasApplication(ApplicationType.AttendanceTracking)) || router.createUrlTree(['/home']);

  if (inject(OfflineStoreService).HasValidIdentity) {
    authService.setActiveApplications([ApplicationType.AttendanceTracking]);
    router.events.pipe(filter(e => e instanceof NavigationEnd || e instanceof NavigationCancel || e instanceof NavigationError), take(1))
      .subscribe(() => {
        if (authService.Token == null)
          authService.setActiveApplications([]);
      });
    return true;
  }
  return router.createUrlTree(['/login']);
};
