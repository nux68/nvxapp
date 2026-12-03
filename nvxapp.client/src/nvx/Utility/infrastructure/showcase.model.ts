/*
 Contenuti delle pagine dello showcase (sito pubblico, prima del login).
 Le pagine sono template: mostrano questi testi. Infrastructure fornisce testi generici
 (ShowcaseInfrastructureService); ogni ramo applicativo puo' ridefinire intere sezioni
 (es. ShowcaseAttendanceTrackingService per la gestione presenze), vedi ShowcaseService.
*/

import { TranslocoService } from '@jsverse/transloco';
import { AmbitoLicenza } from '../../ClientServer-Service/Infrastructure/License/Models/license-model';

/** Approfondimento di una funzionalita': la pagina funzionalita' lo apre in un dialog cliccando la card. */
export interface ShowcaseDettaglio {
  /** una o due frasi: a cosa serve e per chi */
  intro?: string;
  /** caratteristiche concrete, una per riga */
  punti: string[];
}

/** Voce generica: icona, titolo e testo (punti di forza, passi, funzionalita', valori). */
export interface ShowcaseVoce {
  icon: string;
  title: string;
  text: string;
  /** facoltativo (pagina funzionalita'): se presente la card si apre in un dialog di dettaglio */
  dettaglio?: ShowcaseDettaglio;
}

/**
 Voce tradotta letta da <chiave>.title, <chiave>.text e, se c'e', <chiave>.dettaglio
 ({ "intro": "...", "punti": ["...", ...] }). transloco assente (servizio creato fuori dalla DI): restano le chiavi.
*/
export function voceShowcase(transloco: TranslocoService | undefined, icon: string, chiave: string): ShowcaseVoce {
  const voce: ShowcaseVoce = {
    icon,
    title: transloco?.translate(chiave + '.title') ?? chiave + '.title',
    text: transloco?.translate(chiave + '.text') ?? chiave + '.text'
  };
  const dettaglio = transloco?.translateObject<Partial<ShowcaseDettaglio>>(chiave + '.dettaglio');
  const punti = Array.isArray(dettaglio?.punti) ? dettaglio.punti.filter(p => typeof p === 'string' && p.trim() !== '') : [];
  if (punti.length) {
    voce.dettaglio = { intro: typeof dettaglio?.intro === 'string' ? dettaglio.intro : undefined, punti };
  }
  return voce;
}

/** Assistenti AI con cui l'applicativo si integra (home e pagina prezzi; loghi in assets/icon/ai). */
export interface ShowcaseAssistenteAi {
  nome: string;
  logo: string;
}

export const ASSISTENTI_AI: ShowcaseAssistenteAi[] = [
  { nome: 'Claude', logo: 'assets/icon/ai/claude.svg' },
  { nome: 'ChatGPT', logo: 'assets/icon/ai/chatgpt.svg' },
  { nome: 'Gemini', logo: 'assets/icon/ai/gemini.svg' }
];

/** Gruppo di voci con intestazione propria (pagina funzionalita'). */
export interface ShowcaseGruppo {
  titolo: string;
  /** facoltativo: applicativo del gruppo; la pagina Piani porta qui da "Include: ..." (/features?ambito=N) */
  ambito?: AmbitoLicenza;
  sottotitolo?: string;
  icon?: string;
  sezioni: ShowcaseVoce[];
}

export interface ShowcaseDomanda {
  domanda: string;
  risposta: string;
}

export interface ShowcaseContenuti {
  brand: {
    nome: string;
    icon: string;
    slogan: string;
  };
  home: {
    etichetta: string;
    titolo: string;
    sottotitolo: string;
    ctaPrimaria: string;
    ctaSecondaria: string;
    punti: ShowcaseVoce[];
    passiTitolo: string;
    passi: ShowcaseVoce[];
    chiusuraTitolo: string;
    chiusuraTesto: string;
  };
  features: {
    titolo: string;
    sottotitolo: string;
    sezioni: ShowcaseVoce[];
    /** facoltativo: funzionalita' raggruppate (es. una per applicativo nella versione completa).
     *  Se presente la pagina mostra i gruppi uno sotto l'altro al posto di sezioni. */
    gruppi?: ShowcaseGruppo[];
  };
  /** pagina prezzi: piani e prezzi vengono dai listini globali del SuperUser (License/LicensePublicPriceList) */
  pricing: {
    titolo: string;
    sottotitolo: string;
    /** funzioni di cui mostrare il listino, nell'ordine (con piu' funzioni la pagina le fa scegliere) */
    ambiti: AmbitoLicenza[];
    /** compreso in tutti i piani (sotto le schede) */
    inclusi: string[];
    nota: string;
    domande: ShowcaseDomanda[];
    /** facoltativi: testi con la modalita' piani "Solo Free" (senza riferimenti a piani superiori o a pagamento); se mancano valgono quelli sopra */
    sottotitoloSoloFree?: string;
    notaSoloFree?: string;
    domandeSoloFree?: ShowcaseDomanda[];
  };
  /** facoltativo: elenco degli applicativi inclusi nel piano Free, mostrato nella pagina /legal/freePlan (ogni voce porta a /features?ambito=N); se manca la pagina non lo mostra */
  freePlan?: {
    titolo: string;
    intro?: string;
    applicativi: { icon: string; title: string; text?: string; ambito: AmbitoLicenza }[];
  };
  about: {
    titolo: string;
    sottotitolo: string;
    paragrafi: string[];
    valori: ShowcaseVoce[];
  };
  contact: {
    titolo: string;
    sottotitolo: string;
    email: string;
    telefono: string;
    indirizzo: string;
    orari: string;
    testoModulo: string;
  };
  register: {
    titolo: string;
    sottotitolo: string;
    vantaggi: string[];
    /** facoltativo: vantaggi con la modalita' piani "Solo Free" (senza prova a tempo e senza carta di credito); se manca valgono quelli generici di showcase.soloFree.vantaggi */
    vantaggiSoloFree?: string[];
    condizioni: string;
    /** dopo la richiesta: invito ad aprire il link ricevuto per email */
    inviata: string;
    /** pagina di conferma (/confirm-email): titolo e testo con gli utenti creati */
    confermaTitolo: string;
    esito: string;
  };
  /** recupero dell'accesso con password dimenticata (/forgot-password e /reset-password)
   *  e cambio della password conoscendo quella attuale (/change-password) */
  passwordRecovery: {
    titolo: string;
    sottotitolo: string;
    inviata: string;
    resetTitolo: string;
    resetSottotitolo: string;
    resetFatto: string;
    changeTitolo: string;
    changeSottotitolo: string;
  };
}

/** Ridefinizione di un ramo applicativo: solo le sezioni da sostituire (ognuna per intero). */
export type ShowcaseContenutiRidefiniti = Partial<ShowcaseContenuti>;
