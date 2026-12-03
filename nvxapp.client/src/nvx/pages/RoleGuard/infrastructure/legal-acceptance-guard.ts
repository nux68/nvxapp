import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../../../Utility/infrastructure/auth.service';

/** pagina in cui si accettano i documenti legali (BETA64, BETA65) */
export const LEGAL_ACCEPT_URL = '/legalaccept';

// pagine raggiungibili anche con un'accettazione in sospeso: i testi dei documenti, l'accettazione stessa e l'uscita
const PAGINE_LIBERE = ['/legal', LEGAL_ACCEPT_URL, '/login', '/logout'];

const libera = (url: string): boolean => {
  const percorso = url.split('?')[0].split('#')[0].toLowerCase();
  return PAGINE_LIBERE.some(p => percorso === p || percorso.startsWith(p + '/'));
};

/*
 Chi deve ancora accettare (amministratore dell'azienda dopo un cambio di versione) o prendere visione (ogni utente di un'azienda)
 dei documenti legali non usa l'app finche' non ha confermato: ogni altra pagina porta a /legalaccept (ANALISI_INFRASTRUCTURE_LANCIO_BETA.md,
 BETA64 e BETA65). Applicata da RouteService a tutte le rotte, come menuRestrictionGuard. Con "nessun obbligo" (SuperUser, centro, studio,
 durante l'impersonificazione) non cambia niente. E' solo un aiuto all'interfaccia: i dati sono protetti dai ruoli del server.
*/
export const legalAcceptanceGuard: CanActivateFn = (route, state) => {
  const auth = inject(AuthService);
  if (auth.Token == null || auth.LegalPending == null || libera(state.url))
    return true;

  return inject(Router).createUrlTree([LEGAL_ACCEPT_URL]);
};
