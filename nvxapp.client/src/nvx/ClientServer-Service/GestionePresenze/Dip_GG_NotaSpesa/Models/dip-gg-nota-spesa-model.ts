import { ModelResult } from "../../../ModelsBase/model-result";
import { Dip_GG_RichiestaModel, StatoRichiesta } from "../../Dip_GG_Richiesta/Models/dip-gg-richiesta-model";


export class Dip_GG_NotaSpesaInModel {
}

export class Dip_GG_NotaSpesaOutModel extends ModelResult {
}

// spesa (dettaglio) di una nota spese, con i dati della richiesta che la contiene
export class Dip_GG_NotaSpesaModel {
  id: number = 0;
  idDip_RapportoLavoro: number = 0;
  idAspNetUsers: string = '';
  idDip_GG_Richiesta: number | null = null;
  richiestaDescrizione: string = '';
  data: string = '';
  idPar_TipoSpesa: number = 0;
  importo: number = 0;
  descrizione: string | null = null;
  // rimborso km: km percorsi e autovettura usata
  km: number | null = null;
  idDip_RapportoAutovetture: number | null = null;
  autovetturaDescrizione: string | null = null;
  autovetturaTarga: string | null = null;
  richiestaStato: StatoRichiesta = StatoRichiesta.Immessa;
  /** fase dell'annullamento della nota (ciclo unico delle richieste) */
  revocaStato: StatoRichiesta | null = null;
  allegati: Dip_GG_NotaSpesa_AllegatoModel[] = [];
}

// allegato senza contenuto (si scarica con AllegatoGet)
export class Dip_GG_NotaSpesa_AllegatoModel {
  id: number = 0;
  nomeFile: string = '';
  contentType: string = '';
  dimensione: number = 0;
}

export class Dip_GG_NotaSpesa_Get4Richiesta_InModel {
  idDip_GG_Richiesta: number = 0;
}
export class Dip_GG_NotaSpesa_Get4Richiesta_OutModel extends ModelResult {
  dip_GG_Richiesta: Dip_GG_RichiestaModel | null = null;   // stato e revoca della nota
  dip_GG_NotaSpesa: Dip_GG_NotaSpesaModel[] = [];
}

// ricerca (CompanyPowerAdmin): periodo, dipendenti, tipo di spesa, stati
export class Dip_GG_NotaSpesa_Search_InModel {
  dal: string = '';
  al: string = '';
  usersId: string[] = [];
  idPar_TipoSpesa: number | null = null;
  stati: StatoRichiesta[] | null = null;
}
export class Dip_GG_NotaSpesa_Search_OutModel extends ModelResult {
  dip_GG_NotaSpesa: Dip_GG_NotaSpesaModel[] = [];
}

export class Dip_GG_NotaSpesa_Allegato_Get_InModel {
  id: number = 0;
}
export class Dip_GG_NotaSpesa_Allegato_Get_OutModel extends ModelResult {
  nomeFile: string = '';
  contentType: string = '';
  contenuto: string = '';  // base64
}

/** km di un rimborso chilometrico: senza decimali se interi, con la virgola */
export function kmTesto(km: number | null | undefined): string {
  const v = Number(km) || 0;
  return (Number.isInteger(v) ? v.toFixed(0) : v.toFixed(2)).replace('.', ',');
}

// limiti degli allegati (uguali a quelli del server, Dip_GG_NotaSpesaService)
export const NOTA_SPESA_ALLEGATO_MAX_BYTE = 5 * 1024 * 1024;
export const NOTA_SPESA_ALLEGATI_MAX_PER_SPESA = 10;
export const NOTA_SPESA_ALLEGATI_MAX_BYTE_RICHIESTA = 15 * 1024 * 1024;
// anche gli XML delle fatture elettroniche (ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OCR.md, D13)
export const NOTA_SPESA_ALLEGATO_TIPI = ['application/pdf', 'image/jpeg', 'image/png', 'image/webp', 'image/heic', 'image/heif', 'application/xml', 'text/xml'];
/** tipi che la lettura automatica sa leggere (HEIC/HEIF no: i modelli non li accettano) */
export const NOTA_SPESA_LETTURA_TIPI = ['application/pdf', 'image/jpeg', 'image/png', 'image/webp', 'application/xml', 'text/xml'];

/** widget "Spesa veloce": spese dell'utente nel mese corrente (escluse annullate e rifiutate) */
export class Dip_GG_NotaSpesa_Mese4Widget_InModel { }
export class Dip_GG_NotaSpesa_Mese4Widget_OutModel extends ModelResult {
  public anno: number = 0;
  public mese: number = 0;
  public numero: number = 0;
  public totale: number = 0;
  public approvato: number = 0;
  public inAttesa: number = 0;
}

/** lettura automatica del documento di una spesa (ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OCR.md) */
export class Dip_GG_NotaSpesa_LeggiDocumento_InModel {
  public nomeFile: string = '';
  public contentType: string = '';
  /** contenuto del file in base64 */
  public contenuto: string = '';
}

/** campi proposti (null = non letti); fonte: "xml" (fattura elettronica) o "ai" */
export class Dip_GG_NotaSpesa_LeggiDocumento_OutModel extends ModelResult {
  public data: string | null = null;
  public importo: number | null = null;
  public valuta: string | null = null;
  public descrizione: string | null = null;
  public esercente: string | null = null;
  public partitaIva: string | null = null;
  public numeroDocumento: string | null = null;
  public idPar_TipoSpesa: number | null = null;
  public fonte: string = '';
}
