using nvxapp.server.service.Helpers;
using nvxapp.server.data.Entities.Tenant.GestionePresenze;
using nvxapp.server.service.ClientServer_Service.ModelsBase;

namespace nvxapp.server.service.ClientServer_Service.GestionePresenze.TimbraturaEvolutaService.Models
{
    // Timbratura evoluta (AT-TIMB, ANALISI_ATTENDANCETRACKING_TIMBRATURA.md)

    public class Az_SediTimbraturaModel
    {
        public int IdAz_Sedi { get; set; }
        public string? Sede { get; set; }
        public double? Latitudine { get; set; }
        public double? Longitudine { get; set; }
        public int RaggioMetri { get; set; } = 200;
        public RegolaGeofence RegolaGeofence { get; set; }
        public bool QrAttivo { get; set; }
        public bool QrObbligatorio { get; set; }
        public int QrDurataSecondi { get; set; } = 30;
        public bool KioskAttivo { get; set; }
        public int DifferitaMaxOre { get; set; } = 24;

        // solo lettura: c'e' un dispositivo kiosk registrato
        public bool KioskRegistrato { get; set; }
        // solo scrittura: genera un nuovo segreto del QR (i codici esposti smettono di valere)
        public bool RigeneraSegretoQr { get; set; }
    }

    public class TimbraturaEvoluta_SediInModel { }
    public class TimbraturaEvoluta_SediOutModel : ModelResult
    {
        public List<Az_SediTimbraturaModel> Sedi { get; set; } = new();
        // sede proposta all'utente (primo reparto in cui lavora)
        public int? IdAz_Sedi_Proposta { get; set; }
    }

    public class TimbraturaEvoluta_ConfigGetInModel { public int IdAz_Sedi { get; set; } }
    public class TimbraturaEvoluta_ConfigGetOutModel : ModelResult
    {
        public Az_SediTimbraturaModel Config { get; set; } = new();
    }

    public class TimbraturaEvoluta_ConfigPutInModel { public Az_SediTimbraturaModel Config { get; set; } = new(); }
    public class TimbraturaEvoluta_ConfigPutOutModel : ModelResult
    {
        public Az_SediTimbraturaModel Config { get; set; } = new();
    }

    public class TimbraturaEvoluta_QrCodeInModel
    {
        public int IdAz_Sedi { get; set; }
        // indirizzo del client (es. https://app.example.com): il QR apre <Origine>/timbraturaqr?c=<codice>
        public string? Origine { get; set; }
    }
    public class TimbraturaEvoluta_QrCodeOutModel : ModelResult
    {
        [LogSensitive] // codice o autorizzazione di timbratura: mai nel log
        public string Codice { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        // immagine PNG del QR in base64
        public string ImmaginePng { get; set; } = string.Empty;
        public int ScadeTraSecondi { get; set; }
        public int DurataSecondi { get; set; }
    }

    public class TimbraturaEvoluta_StampInModel
    {
        // reparto-attivita' scelti tra le opzioni della sede (0 = l'opzione di default)
        public int IdAz_SubCommessaAttivita { get; set; }
        public int? IdAz_SediReparto { get; set; }
        // codice del QR letto (facoltativo)
        [LogSensitive] // codice o autorizzazione di timbratura: mai nel log
        public string? Codice { get; set; }
        // ticket restituito da Opzioni dopo la verifica del codice: sostituisce il codice (la scelta non fa scadere il QR)
        [LogSensitive] // codice o autorizzazione di timbratura: mai nel log
        public string? Ticket { get; set; }
        public int? IdAz_Sedi { get; set; }
        public double? Latitudine { get; set; }
        public double? Longitudine { get; set; }
        public double? PrecisioneMetri { get; set; }
        // timbratura fatta offline: vale l'ora del dispositivo (ISO locale, es. 2026-11-12T08:01:00)
        public bool Offline { get; set; }
        public string? DataDispositivo { get; set; }
        // lavoro senza rete: id univoco generato dal dispositivo (anti-doppione: un secondo invio dello stesso id non crea un'altra timbratura)
        public string? IdDispositivo { get; set; }
        // timbratura normale (pagina Timbratura): senza sede, attivita' tra quelle consentite
        public bool Normale { get; set; }
        // dati di supporto del dispositivo scaduti o mancanti: l'attivita' non e' stata scelta (salvata con quella di default + anomalia)
        public bool AttivitaDaCompletare { get; set; }
    }

    public class Dip_GG_TimbraturaInfoModel
    {
        public int IdDip_GG_Timbratura { get; set; }
        public DateTime Timbratura { get; set; }
        public int? IdAz_Sedi { get; set; }
        public string? Sede { get; set; }
        public int? IdAz_SediReparto { get; set; }
        public string? Reparto { get; set; }
        public OrigineTimbratura Origine { get; set; }
        public bool Differita { get; set; }
        public DateTime? DataDispositivo { get; set; }
        public DateTime DataRicezione { get; set; }
        public double? DistanzaMetri { get; set; }
        public EsitoGeofence EsitoGeofence { get; set; }
        public string? Operatore { get; set; }
    }

    public class TimbraturaEvoluta_StampOutModel : ModelResult
    {
        public Dip_GG_TimbraturaInfoModel? Info { get; set; }
        // true = l'id del dispositivo era gia' stato ricevuto: la timbratura esiste gia', non ne e' stata creata un'altra
        public bool Duplicato { get; set; }
        // lavoro senza rete: rifiuto definitivo del server (errore di regola, con il motivo nei messaggi); ogni altro errore e' temporaneo e la coda riprova
        public bool Scartata { get; set; }
    }

    // dati per timbrare senza rete (ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md §3.4): solo dell'utente collegato, senza coordinate delle sedi
    public class TimbraturaOfflineSedeModel
    {
        public Az_SediTimbraturaModel Sede { get; set; } = new();
        public List<TimbraturaOpzioneModel> Opzioni { get; set; } = new();
        public int IndiceDefault { get; set; }
    }

    // attivita' della timbratura normale
    public class TimbraturaOfflineAttivitaModel
    {
        public int IdAz_SubCommessaAttivita { get; set; }
        public string Descrizione { get; set; } = string.Empty;
    }

    public class TimbraturaEvoluta_OfflineDatiInModel { }
    public class TimbraturaEvoluta_OfflineDatiOutModel : ModelResult
    {
        public DateTime GeneratoIl { get; set; }
        // giorni in cui la copia sul dispositivo e' ancora valida (poi si timbra senza attivita': "da completare")
        public int ValiditaGiorni { get; set; } = 7;
        public string IdAspNetUsers { get; set; } = string.Empty;
        public int? IdAz_Sedi_Proposta { get; set; }
        public List<TimbraturaOfflineSedeModel> Sedi { get; set; } = new();
        public List<TimbraturaOfflineAttivitaModel> AttivitaNormali { get; set; } = new();
        public int IdAttivitaProposta { get; set; }
        // ultima timbratura nota dell'utente (per proporre entrata o uscita)
        public DateTime? UltimaTimbratura { get; set; }
    }

    // reparto - attivita' proposti al dipendente che timbra in una sede (AT-TIMB.7)
    public class TimbraturaOpzioneModel
    {
        public int? IdAz_SediReparto { get; set; }
        public string? Reparto { get; set; }
        public int IdAz_SubCommessaAttivita { get; set; }
        public string Attivita { get; set; } = string.Empty;
        // cliente (se non quello di default) · commessa · sub commessa
        public string? Commessa { get; set; }
    }

    // opzioni per la timbratura dell'utente collegato: dal codice del QR (verificato: torna il ticket) o dalla sede scelta
    public class TimbraturaEvoluta_OpzioniInModel
    {
        [LogSensitive] // codice o autorizzazione di timbratura: mai nel log
        public string? Codice { get; set; }
        public int? IdAz_Sedi { get; set; }
    }
    public class TimbraturaEvoluta_OpzioniOutModel : ModelResult
    {
        public int? IdAz_Sedi { get; set; }
        [LogSensitive] // codice o autorizzazione di timbratura: mai nel log
        public string? Ticket { get; set; }
        public List<TimbraturaOpzioneModel> Opzioni { get; set; } = new();
        public int IndiceDefault { get; set; }
    }

    public class TimbraturaEvoluta_KioskRegistraInModel { public int IdAz_Sedi { get; set; } }
    public class TimbraturaEvoluta_KioskRegistraOutModel : ModelResult
    {
        public string KioskToken { get; set; } = string.Empty;
    }

    // annullamento della registrazione del kiosk della sede (pagina Timbratura della sede): il dispositivo torna a "Registra"
    public class TimbraturaEvoluta_KioskAnnullaInModel { public int IdAz_Sedi { get; set; } }
    public class TimbraturaEvoluta_KioskAnnullaOutModel : ModelResult
    {
        public bool KioskRegistrato { get; set; }
    }

    // uscita dalla modalita' terminale con la password di un CompanyPowerAdmin dell'azienda
    public class TimbraturaEvoluta_TerminaleSbloccaInModel { public string? Password { get; set; } }
    public class TimbraturaEvoluta_TerminaleSbloccaOutModel : ModelResult
    {
        public bool Sbloccato { get; set; }
    }

    // kiosk: PIN o badge -> dipendente e opzioni reparto-attivita' della sede del kiosk
    public class TimbraturaEvoluta_KioskIdentificaInModel
    {
        public int IdAz_Sedi { get; set; }
        [LogSensitive] // credenziali del kiosk e del dipendente: mai nel log
        public string? KioskToken { get; set; }
        [LogSensitive]
        public string? Pin { get; set; }
        [LogSensitive]
        public string? Badge { get; set; }
    }
    public class TimbraturaEvoluta_KioskIdentificaOutModel : ModelResult
    {
        public string? Nominativo { get; set; }
        public List<TimbraturaOpzioneModel> Opzioni { get; set; } = new();
        public int IndiceDefault { get; set; }
    }

    public class TimbraturaEvoluta_KioskStampInModel : TimbraturaEvoluta_KioskIdentificaInModel
    {
        // reparto-attivita' scelti (0 = l'opzione di default)
        public int IdAz_SubCommessaAttivita { get; set; }
        public int? IdAz_SediReparto { get; set; }
        /// <summary>facoltativo (lavoro senza rete): id univoco del dispositivo, lo stesso della copia in coda (KioskOfflineStamp lo riconosce prima del PIN)</summary>
        public string? IdDispositivo { get; set; }
    }
    public class TimbraturaEvoluta_KioskStampOutModel : ModelResult
    {
        public string? Nominativo { get; set; }
        public DateTime Ora { get; set; }
        public Dip_GG_TimbraturaInfoModel? Info { get; set; }
    }

    /*
     Kiosk senza rete, variante B "fiducia differita" (ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md §3.7): il kiosk accetta PIN o badge senza
     verificarli e li mette in coda sul dispositivo; all'invio il server li verifica. Sul dispositivo non ci sono dati dei dipendenti.
    */
    public class TimbraturaEvoluta_KioskOfflineStampInModel : TimbraturaEvoluta_KioskIdentificaInModel
    {
        // reparto-attivita' scelti dall'elenco della sede salvato sul kiosk (0 = quella di default del dipendente)
        public int IdAz_SubCommessaAttivita { get; set; }
        public int? IdAz_SediReparto { get; set; }
        // ora del dispositivo (ISO locale) e id univoco della timbratura (anti-doppione)
        public string? DataDispositivo { get; set; }
        public string? IdDispositivo { get; set; }
    }

    public enum KioskOfflineEsito
    {
        /// <summary>timbratura registrata (anche con attivita' di ripiego e avviso)</summary>
        Registrata = 0,
        /// <summary>id gia' ricevuto: la timbratura esiste, non ne e' stata creata un'altra</summary>
        Duplicato = 1,
        /// <summary>PIN o badge non riconosciuto: scartata, l'HR e' avvisato</summary>
        NonRiconosciuto = 2,
        /// <summary>troppi non riconosciuti da questo kiosk: la timbratura resta in coda e si riprova piu' tardi</summary>
        Riprova = 3,
        /// <summary>scarto definitivo (limite delle differite, mese chiuso, kiosk annullato...): motivo nei messaggi, non si riprova</summary>
        Scartata = 4
    }
    public class TimbraturaEvoluta_KioskOfflineStampOutModel : ModelResult
    {
        public KioskOfflineEsito Esito { get; set; }
        public Dip_GG_TimbraturaInfoModel? Info { get; set; }
    }

    // elenco reparto - attivita' della sede per il kiosk senza rete (salvato sul kiosk con la rete): nessun dato dei dipendenti
    public class TimbraturaEvoluta_KioskOpzioniSedeInModel
    {
        public int IdAz_Sedi { get; set; }
        [LogSensitive]
        public string? KioskToken { get; set; }
    }
    public class TimbraturaEvoluta_KioskOpzioniSedeOutModel : ModelResult
    {
        public List<TimbraturaOpzioneModel> Opzioni { get; set; } = new();
        // giorni di validita' della copia sul kiosk
        public int ValiditaGiorni { get; set; }
    }

    public class Dip_TimbraturaPinModel
    {
        public string IdAspNetUsers { get; set; } = string.Empty;
        public string? Nominativo { get; set; }
        public bool PinImpostato { get; set; }
        public string? Badge { get; set; }
    }

    public class TimbraturaEvoluta_PinGetAllInModel { }
    public class TimbraturaEvoluta_PinGetAllOutModel : ModelResult
    {
        public List<Dip_TimbraturaPinModel> Dipendenti { get; set; } = new();
    }

    public class TimbraturaEvoluta_PinPutInModel
    {
        // dipendente a cui l HR assegna PIN e badge (vuoto = l utente corrente)
        public string? IdAspNetUsers { get; set; }
        // null = non cambia, "" = toglie
        public string? Pin { get; set; }
        public string? Badge { get; set; }
    }
    public class TimbraturaEvoluta_PinPutOutModel : ModelResult { }

    public class TimbraturaEvoluta_Info4GiornoInModel
    {
        public int IdDip_RapportoLavoro { get; set; }
        public DateTime Data { get; set; }
    }
    public class TimbraturaEvoluta_Info4GiornoOutModel : ModelResult
    {
        public List<Dip_GG_TimbraturaInfoModel> Info { get; set; } = new();
    }
}
