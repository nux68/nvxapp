import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../../../Utility/infrastructure/auth.service';
import { OfflineStoreService } from '../../../Utility/infrastructure/offline-store.service';

/** Pagina "Lavoro senza rete" (ANALISI_INFRASTRUCTURE_OFFLINE.md) */
export const OFFLINE_WORK_URL = '/offlinework';

/**
 Guardia delle pagine che si usano SENZA login, con l'identita' offline salvata sul dispositivo (la pagina "Lavoro senza rete"
 e le pagine offline dei moduli): da usare al posto di authenticatedGuard.
   - collegato normalmente: va bene (le pagine funzionano anche con il login)
   - non collegato ma con un'identita' offline valida: va bene
   - altrimenti: login
*/
export const offlineIdentityGuard: CanActivateFn = () => {
  if (inject(AuthService).Token != null || inject(OfflineStoreService).HasValidIdentity)
    return true;

  return inject(Router).createUrlTree(['/login']);
};

/**
 Guardia della sola pagina "Lavoro senza rete": se si e' collegati normalmente non serve, si va alla pagina iniziale;
 senza login serve un'identita' offline valida, altrimenti login.
*/
export const offlineWorkGuard: CanActivateFn = () => {
  if (inject(AuthService).Token != null)
    return inject(Router).createUrlTree(['/dashboard']);
  if (inject(OfflineStoreService).HasValidIdentity)
    return true;

  return inject(Router).createUrlTree(['/login']);
};

/** senza rete, non collegati e con un'identita' offline valida: si lavora in modalita' offline invece di aprire login e showcase */
export const staOffline = (): boolean =>
  inject(AuthService).Token == null && typeof navigator !== 'undefined' && !navigator.onLine && inject(OfflineStoreService).HasValidIdentity;
