import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../../../Utility/infrastructure/auth.service';
import { ApplicationType } from '../../../ClientServer-Service/Infrastructure/Account/Models/user-load-model';
import { consentiOffline } from './offline-guard';


// Consente l'accesso alle pagine di un applicativo solo se e' attivo per l'azienda
// dell'utente (AuthService.ActiveApplications, da UserLoad); altrimenti rimanda alla home.
// Applicata automaticamente da RouteService a tutte le rotte del modulo dell'applicativo.
// Rotte offline (lavoro senza rete, ANALISI_INFRASTRUCTURE_OFFLINE.md): una rotta del modulo marcata  data: { offline: true }
// senza login passa se sul dispositivo c'e' un'identita' offline valida (e il PIN, se attivo): consentiOffline. Con il login
// vale come tutte le altre (applicativo attivo per l'azienda).
// NB: e' solo un aiuto all'interfaccia: il blocco vero e' sul server.
export const applicationGuard = (application: ApplicationType): CanActivateFn => (route) => {
  const authService = inject(AuthService);
  if (authService.hasApplication(application))
    return true;

  if (authService.Token == null && route?.data?.['offline'] === true)
    return consentiOffline();

  return inject(Router).createUrlTree(['/home']);
};
