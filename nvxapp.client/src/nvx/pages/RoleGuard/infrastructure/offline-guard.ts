import { Type, inject } from '@angular/core';
import { CanActivate, CanActivateFn, Router, UrlTree } from '@angular/router';
import { AuthService } from '../../../Utility/infrastructure/auth.service';
import { OfflinePinService } from '../../../Utility/infrastructure/offline-pin.service';
import { OfflineStoreService } from '../../../Utility/infrastructure/offline-store.service';

/** Pagina "Lavoro senza rete" (ANALISI_INFRASTRUCTURE_OFFLINE.md) */
export const OFFLINE_WORK_URL = '/offlinework';

/**
 PUNTO UNICO per entrare nelle pagine offline SENZA login (ANALISI_INFRASTRUCTURE_OFFLINE.md, sezione 3): serve un'identita'
 offline valida sul dispositivo e, se l'azienda ha attivato il PIN locale, il PIN (OfflinePinService, una sola richiesta anche
 con piu' guardie insieme). Da chiamare solo con Token == null, in un contesto di iniezione (dentro una guardia).
   - nessuna identita' valida, PIN annullato o bloccato per tentativi: login
 Lo usano offlineIdentityGuard, offlineWorkGuard, offlineOr e applicationGuard (rotte con data.offline): i moduli non
 reimplementano ne' il controllo dell'identita' ne' il PIN.
*/
export const consentiOffline = (): boolean | UrlTree | Promise<boolean | UrlTree> => {
  const router = inject(Router);
  if (!inject(OfflineStoreService).HasValidIdentity)
    return router.createUrlTree(['/login']);

  const pin = inject(OfflinePinService);
  if (!pin.NeedsUnlock)
    return true;
  return pin.EnsureUnlocked().then(esito => esito === 'ok' || router.createUrlTree(['/login']));
};

/**
 Guardia delle pagine che si usano SENZA login, con l'identita' offline salvata sul dispositivo (la pagina "Lavoro senza rete"
 e le pagine offline dei moduli): da usare al posto di authenticatedGuard.
   - collegato normalmente: va bene (le pagine funzionano anche con il login)
   - non collegato ma con un'identita' offline valida (e PIN, se attivo): va bene
   - altrimenti: login
*/
export const offlineIdentityGuard: CanActivateFn = () =>
  inject(AuthService).Token != null || consentiOffline();

/**
 Variante per le rotte offline che hanno gia' una guardia di ruolo (es. RoleGuard4User, che senza login blocca):
   canActivate: [offlineOr(RoleGuard4User)]
 Con il login vale la guardia indicata (funzione o classe); senza login vale consentiOffline (identita' offline e PIN).
*/
export const offlineOr = (guard: CanActivateFn | Type<CanActivate>): CanActivateFn => (route, state) => {
  if (inject(AuthService).Token == null)
    return consentiOffline();
  return typeof guard === 'function' && !(guard as Type<CanActivate>).prototype?.canActivate
    ? (guard as CanActivateFn)(route, state)
    : inject(guard as Type<CanActivate>).canActivate(route, state);
};

/**
 Guardia della sola pagina "Lavoro senza rete": se si e' collegati normalmente non serve, si va alla pagina iniziale;
 senza login serve un'identita' offline valida (e il PIN, se attivo), altrimenti login.
*/
export const offlineWorkGuard: CanActivateFn = () => {
  if (inject(AuthService).Token != null)
    return inject(Router).createUrlTree(['/dashboard']);
  return consentiOffline();
};

/** senza rete, non collegati e con un'identita' offline valida: si lavora in modalita' offline invece di aprire login e showcase */
export const staOffline = (): boolean =>
  inject(AuthService).Token == null && typeof navigator !== 'undefined' && !navigator.onLine && inject(OfflineStoreService).HasValidIdentity;
