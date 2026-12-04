/*
 Pagine legali e informative pubbliche (ANALISI_INFRASTRUCTURE_LANCIO_BETA.md §10-quater): ELENCO, VERSIONE e DATA in un unico punto.

 Come si aggiorna una pagina:
  1. si modifica il testo in src/assets/legal/it.json e en.json (chiave = id del documento qui sotto);
  2. si alza la versione e si cambia la data in LEGAL_DOCUMENTS (solo per quel documento) oppure, per cambiare tutti insieme,
     LEGAL_VERSION / LEGAL_UPDATED qui sotto. Versione e data compaiono in testa alla pagina (BETA40).
 ECCEZIONE: la versione e la data di condizioni d'uso (terms), informativa privacy (privacy) e DPA (dpa), che si accettano o di cui si prende
 visione (BETA64, BETA65), le decide il SERVER (LegalDocumentCatalog.cs): qui non si cambiano. LegalService le legge da LegalAcceptance/LegalVersionsGet
 e le mostra in testa alla pagina; i valori di questo file valgono solo come ripiego finche' non arrivano. Per aggiornare uno di questi tre documenti:
 testo in assets/legal/*.json e versione/data nel catalogo del server (al primo accesso gli amministratori delle aziende e gli utenti devono confermare).
 I titoli delle pagine (footer, menu, elenco) sono in transloco: chiavi legal.pages.<id>.
 I dati del promotore e i limiti del piano Free non si scrivono nei testi: sono segnaposto che il client riempie leggendoli
 dal server (LegalService), quindi non vanno mai fuori allineamento.
*/

/** versione predefinita dei documenti (cambia quando cambia il contenuto in modo sostanziale) */
export const LEGAL_VERSION = '1.0';
/** data di ultimo aggiornamento predefinita dei documenti (aaaa-mm-gg) */
export const LEGAL_UPDATED = '2026-12-03';

/**
 * Finche' i testi non sono stati verificati da un consulente legale/privacy (BETA3) ogni pagina mostra un avviso
 * "testo in revisione". Metterlo a false quando la verifica e' stata fatta.
 */
export const LEGAL_SHOW_REVIEW_NOTICE = true;

/** gruppo del documento nell'elenco delle informative */
export type LegalGroup = 'service' | 'privacy' | 'company';

export interface LegalDocument {
  /** id: parte finale dell'url (/legal/<id>), chiave del testo in assets/legal/<lingua>.json e di legal.pages.<id> */
  id: string;
  group: LegalGroup;
  /** versione del documento (se manca vale LEGAL_VERSION) */
  version?: string;
  /** data di ultimo aggiornamento aaaa-mm-gg (se manca vale LEGAL_UPDATED) */
  updated?: string;
  /** testo ancora da far verificare a un consulente (punti con ⚖️ della checklist): mostra l'avviso di revisione */
  review?: boolean;
}

export const LEGAL_DOCUMENTS: LegalDocument[] = [
  { id: 'about',          group: 'service' },
  { id: 'contact',        group: 'service' },
  { id: 'freePlan',       group: 'service' },
  { id: 'faq',            group: 'service' },
  { id: 'accessibility',  group: 'service', review: true },
  { id: 'privacy',        group: 'privacy', review: true },
  { id: 'cookies',        group: 'privacy' },
  { id: 'rights',         group: 'privacy' },
  { id: 'retention',      group: 'privacy' },
  { id: 'security',       group: 'privacy' },
  // 1.1 (04/12/2026): lettura dei documenti delle note spese (ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OCR.md)
  { id: 'ai',             group: 'privacy', review: true, version: '1.1', updated: '2026-12-04' },
  { id: 'subprocessors',  group: 'privacy', version: '1.1', updated: '2026-12-04' },
  { id: 'terms',          group: 'company', review: true },
  { id: 'dpa',            group: 'company', review: true },
  { id: 'employeeNotice', group: 'company', review: true, version: '1.1', updated: '2026-12-04' },
];

export const LEGAL_GROUPS: LegalGroup[] = ['service', 'privacy', 'company'];

/** url di un documento ('' = elenco di tutti i documenti) */
export function legalUrl(id: string = ''): string {
  return id ? `/legal/${id}` : '/legal';
}

export function legalVersion(doc: LegalDocument): string {
  return doc.version ?? LEGAL_VERSION;
}

export function legalUpdated(doc: LegalDocument): string {
  return doc.updated ?? LEGAL_UPDATED;
}
