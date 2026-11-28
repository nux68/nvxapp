import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../../../Utility/infrastructure/auth.service';
import { OFFLINE_WORK_URL, staOffline } from './offline-guard';


// Le pagine dello showcase (home pubblica, funzionalita', prezzi, ...) si vedono solo prima del login:
// dopo il login si va alla dashboard. Applicata da ShowcaseService a tutte le rotte dello showcase,
// quindi anche i rimandi a '/home' (guardie, logout scaduto, ...) portano l'utente collegato alla dashboard.
export const showcaseGuard: CanActivateFn = () => {
  if (inject(AuthService).Token == null) {
    // senza rete, con un'identita' offline salvata sul dispositivo: "Lavoro senza rete" al posto dello showcase
    return staOffline() ? inject(Router).createUrlTree([OFFLINE_WORK_URL]) : true;
  }

  return inject(Router).createUrlTree([SHOWCASE_AFTER_LOGIN]);
};

// Pagine riservate a chi ha fatto il login (es. la dashboard): senza login si torna allo showcase.
export const authenticatedGuard: CanActivateFn = () => {
  if (inject(AuthService).Token != null)
    return true;

  return inject(Router).createUrlTree(['/home']);
};

// Ingresso nel sito (url vuoto): chi ha gia' fatto almeno un login su questo browser va al login,
// gli altri alla home dello showcase (che porta alla dashboard chi e' collegato).
export const paginaIngresso = (): string => {
  // senza rete, con un'identita' offline valida: si apre "Lavoro senza rete" (ANALISI_INFRASTRUCTURE_OFFLINE.md)
  if (staOffline())
    return OFFLINE_WORK_URL;
  return inject(AuthService).IngressoAlLogin ? '/login' : '/home';
};

/** Pagina iniziale dopo il login (la home dello showcase e' riservata a chi non ha fatto il login). */
export const SHOWCASE_AFTER_LOGIN = '/dashboard';
