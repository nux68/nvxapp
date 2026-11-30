import { ModelResult } from "../../../ModelsBase/model-result";

// Timbratura evoluta (AT-TIMB, ANALISI_ATTENDANCETRACKING_TIMBRATURA.md)

export enum RegolaGeofence { Nessuna = 0, Segnala = 1, Blocca = 2 }
export enum OrigineTimbratura { App = 0, Qr = 1, Kiosk = 2 }
export enum EsitoGeofence { NonRichiesto = 0, Dentro = 1, Fuori = 2, PosizioneMancante = 3, LavoroAgile = 4 }

export class Az_SediTimbraturaModel {
  public idAz_Sedi: number = 0;
  public sede: string | null = null;
  public latitudine: number | null = null;
  public longitudine: number | null = null;
  public raggioMetri: number = 200;
  public regolaGeofence: RegolaGeofence = RegolaGeofence.Nessuna;
  public qrAttivo: boolean = false;
  public qrObbligatorio: boolean = false;
  public qrDurataSecondi: number = 30;
  public kioskAttivo: boolean = false;
  public differitaMaxOre: number = 24;
  public kioskRegistrato: boolean = false;
  public rigeneraSegretoQr: boolean = false;
}

export class TimbraturaEvoluta_SediInModel { }
export class TimbraturaEvoluta_SediOutModel extends ModelResult {
  public sedi: Az_SediTimbraturaModel[] = [];
  public idAz_Sedi_Proposta: number | null = null;
}
export class TimbraturaEvoluta_ConfigGetInModel { public idAz_Sedi: number = 0; }
export class TimbraturaEvoluta_ConfigGetOutModel extends ModelResult { public config: Az_SediTimbraturaModel; }
export class TimbraturaEvoluta_ConfigPutInModel { public config: Az_SediTimbraturaModel; }
export class TimbraturaEvoluta_ConfigPutOutModel extends ModelResult { public config: Az_SediTimbraturaModel; }

export class TimbraturaEvoluta_QrCodeInModel { public idAz_Sedi: number = 0; public origine: string | null = null; }
export class TimbraturaEvoluta_QrCodeOutModel extends ModelResult {
  public codice: string = '';
  public url: string = '';
  public immaginePng: string = '';
  public scadeTraSecondi: number = 0;
  public durataSecondi: number = 0;
}

export class TimbraturaEvoluta_StampInModel {
  // reparto-attivita' scelti tra le opzioni della sede (0 = l'opzione di default)
  public idAz_SubCommessaAttivita: number = 0;
  public idAz_SediReparto: number | null = null;
  public codice: string | null = null;
  // ticket di Opzioni (codice del QR gia' verificato): sostituisce il codice, la scelta non fa scadere il QR
  public ticket: string | null = null;
  public idAz_Sedi: number | null = null;
  public latitudine: number | null = null;
  public longitudine: number | null = null;
  public precisioneMetri: number | null = null;
  public offline: boolean = false;
  public dataDispositivo: string | null = null;
  // lavoro senza rete: id univoco generato dal dispositivo (anti-doppione sul server)
  public idDispositivo: string | null = null;
  // timbratura normale (pagina Timbratura): senza sede, attivita' tra quelle consentite
  public normale: boolean = false;
  // dati di supporto del dispositivo scaduti o mancanti: attivita' non scelta (il server usa quella di default e segnala l'anomalia)
  public attivitaDaCompletare: boolean = false;
}

export class Dip_GG_TimbraturaInfoModel {
  public idDip_GG_Timbratura: number = 0;
  public timbratura: string = '';
  public idAz_Sedi: number | null = null;
  public sede: string | null = null;
  public idAz_SediReparto: number | null = null;
  public reparto: string | null = null;
  public origine: OrigineTimbratura = OrigineTimbratura.App;
  public differita: boolean = false;
  public dataDispositivo: string | null = null;
  public dataRicezione: string = '';
  public distanzaMetri: number | null = null;
  public esitoGeofence: EsitoGeofence = EsitoGeofence.NonRichiesto;
  public operatore: string | null = null;
}
export class TimbraturaEvoluta_StampOutModel extends ModelResult {
  public info: Dip_GG_TimbraturaInfoModel | null = null;
  // l'id del dispositivo era gia' stato ricevuto: la timbratura esiste gia'
  public duplicato: boolean = false;
  // lavoro senza rete: rifiuto definitivo del server (motivo nei messaggi); ogni altro errore e' temporaneo e la coda riprova
  public scartata: boolean = false;
}

// reparto - attivita' della sede compatibili con il dipendente (AT-TIMB.7)
export class TimbraturaOpzioneModel {
  public idAz_SediReparto: number | null = null;
  public reparto: string | null = null;
  public idAz_SubCommessaAttivita: number = 0;
  public attivita: string = '';
  public commessa: string | null = null;
}
export class TimbraturaEvoluta_OpzioniInModel {
  public codice: string | null = null;
  public idAz_Sedi: number | null = null;
}
export class TimbraturaEvoluta_OpzioniOutModel extends ModelResult {
  public idAz_Sedi: number | null = null;
  public ticket: string | null = null;
  public opzioni: TimbraturaOpzioneModel[] = [];
  public indiceDefault: number = 0;
}

// dati per timbrare senza rete (ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md §3.4): copia salvata sul dispositivo
export class TimbraturaOfflineSedeModel {
  public sede: Az_SediTimbraturaModel = new Az_SediTimbraturaModel();
  public opzioni: TimbraturaOpzioneModel[] = [];
  public indiceDefault: number = 0;
}
export class TimbraturaOfflineAttivitaModel {
  public idAz_SubCommessaAttivita: number = 0;
  public descrizione: string = '';
}
export class TimbraturaEvoluta_OfflineDatiInModel { }
export class TimbraturaEvoluta_OfflineDatiOutModel extends ModelResult {
  public generatoIl: string = '';
  public validitaGiorni: number = 7;
  public idAspNetUsers: string = '';
  public idAz_Sedi_Proposta: number | null = null;
  public sedi: TimbraturaOfflineSedeModel[] = [];
  public attivitaNormali: TimbraturaOfflineAttivitaModel[] = [];
  public idAttivitaProposta: number = 0;
  public ultimaTimbratura: string | null = null;
}

export class TimbraturaEvoluta_KioskRegistraInModel { public idAz_Sedi: number = 0; }
export class TimbraturaEvoluta_KioskRegistraOutModel extends ModelResult { public kioskToken: string = ''; }
export class TimbraturaEvoluta_KioskAnnullaInModel { public idAz_Sedi: number = 0; }
export class TimbraturaEvoluta_KioskAnnullaOutModel extends ModelResult { public kioskRegistrato: boolean = false; }
// uscita dalla modalita' terminale con la password di un CompanyPowerAdmin dell'azienda
export class TimbraturaEvoluta_TerminaleSbloccaInModel { public password: string | null = null; }
export class TimbraturaEvoluta_TerminaleSbloccaOutModel extends ModelResult { public sbloccato: boolean = false; }
// kiosk: PIN o badge -> dipendente e opzioni reparto-attivita' della sede del kiosk
export class TimbraturaEvoluta_KioskIdentificaInModel {
  public idAz_Sedi: number = 0;
  public kioskToken: string | null = null;
  public pin: string | null = null;
  public badge: string | null = null;
}
export class TimbraturaEvoluta_KioskIdentificaOutModel extends ModelResult {
  public nominativo: string | null = null;
  public opzioni: TimbraturaOpzioneModel[] = [];
  public indiceDefault: number = 0;
}
export class TimbraturaEvoluta_KioskStampInModel extends TimbraturaEvoluta_KioskIdentificaInModel {
  // reparto-attivita' scelti (0 = l'opzione di default)
  public idAz_SubCommessaAttivita: number = 0;
  public idAz_SediReparto: number | null = null;
  // lavoro senza rete: id univoco del dispositivo, lo stesso della copia in coda (anti-doppione sul server)
  public idDispositivo: string | null = null;
}
export class TimbraturaEvoluta_KioskStampOutModel extends ModelResult {
  public nominativo: string | null = null;
  public ora: string = '';
  public info: Dip_GG_TimbraturaInfoModel | null = null;
}

// kiosk senza rete, variante B (ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md §3.7): la coda del kiosk si invia con PIN o badge da verificare
export class TimbraturaEvoluta_KioskOfflineStampInModel extends TimbraturaEvoluta_KioskIdentificaInModel {
  // reparto-attivita' scelti dall'elenco della sede salvato sul kiosk (0 = quella di default del dipendente)
  public idAz_SubCommessaAttivita: number = 0;
  public idAz_SediReparto: number | null = null;
  // ora del dispositivo (ISO locale) e id univoco della timbratura (anti-doppione)
  public dataDispositivo: string | null = null;
  public idDispositivo: string | null = null;
}
// Scartata = scarto definitivo del server (limite delle differite, mese chiuso, kiosk annullato...); ogni altro errore e' temporaneo e la coda riprova
export enum KioskOfflineEsito { Registrata = 0, Duplicato = 1, NonRiconosciuto = 2, Riprova = 3, Scartata = 4 }
export class TimbraturaEvoluta_KioskOfflineStampOutModel extends ModelResult {
  public esito: KioskOfflineEsito = KioskOfflineEsito.Registrata;
  public info: Dip_GG_TimbraturaInfoModel | null = null;
}
// elenco reparto - attivita' della sede da salvare sul kiosk (nessun dato dei dipendenti)
export class TimbraturaEvoluta_KioskOpzioniSedeInModel {
  public idAz_Sedi: number = 0;
  public kioskToken: string | null = null;
}
export class TimbraturaEvoluta_KioskOpzioniSedeOutModel extends ModelResult {
  public opzioni: TimbraturaOpzioneModel[] = [];
  public validitaGiorni: number = 7;
}

export class Dip_TimbraturaPinModel {
  public idAspNetUsers: string = '';
  public nominativo: string | null = null;
  public pinImpostato: boolean = false;
  public badge: string | null = null;
}
export class TimbraturaEvoluta_PinGetAllInModel { }
export class TimbraturaEvoluta_PinGetAllOutModel extends ModelResult { public dipendenti: Dip_TimbraturaPinModel[] = []; }
export class TimbraturaEvoluta_PinPutInModel {
  public idAspNetUsers: string | null = null;
  public pin: string | null = null;     // null = non cambia, '' = toglie
  public badge: string | null = null;
}
export class TimbraturaEvoluta_PinPutOutModel extends ModelResult { }
