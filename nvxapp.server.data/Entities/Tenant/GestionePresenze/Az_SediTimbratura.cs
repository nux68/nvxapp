using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace nvxapp.server.data.Entities.Tenant.GestionePresenze
{
    /*
     Timbratura evoluta (AT-TIMB, ANALISI_ATTENDANCETRACKING_TIMBRATURA.md).
       Az_SediTimbratura       configurazione della timbratura per sede (QR, geofence, kiosk, differite): tabella delle
                               Presenze collegata alla sede comune, lo schema Common non cambia
       Dip_GG_TimbraturaInfo   come e' nata una timbratura (origine, sede, posizione, esito del geofence, differita, QR):
                               tabella 1:1, cosi' le modifiche dell'HR alla timbratura non la azzerano
       Dip_TimbraturaPin       PIN e badge del dipendente per il kiosk
    */
    public class Az_SediTimbratura : BaseEntity
    {
        [Required]
        public required int IdAz_Sedi { get; set; }
        [ForeignKey("IdAz_Sedi")]
        public virtual Az_Sedi? Az_SediNavigation { get; set; }

        // geofence: centro e raggio della sede, regola per chi timbra fuori (o senza posizione)
        public double? Latitudine { get; set; }
        public double? Longitudine { get; set; }
        public int RaggioMetri { get; set; } = 200;
        public RegolaGeofence RegolaGeofence { get; set; } = RegolaGeofence.Nessuna;

        // QR rotante della postazione: firma HMAC con il segreto della sede, nuovo codice ogni QrDurataSecondi
        public bool QrAttivo { get; set; }
        public bool QrObbligatorio { get; set; }
        [MaxLength(64)]
        public string? QrSegreto { get; set; }
        public int QrDurataSecondi { get; set; } = 30;

        // kiosk: dispositivo condiviso registrato con un token (registrarne un altro invalida il precedente)
        public bool KioskAttivo { get; set; }
        [MaxLength(64)]
        public string? KioskToken { get; set; }

        // timbrature differite (offline): ore massime tra l'ora del dispositivo e la ricezione (0 = non accettate)
        public int DifferitaMaxOre { get; set; } = 24;
    }

    public class Dip_GG_TimbraturaInfo : BaseEntity
    {
        [Required]
        public required int IdDip_GG_Timbratura { get; set; }
        [ForeignKey("IdDip_GG_Timbratura")]
        public virtual Dip_GG_Timbratura? Dip_GG_TimbraturaNavigation { get; set; }

        [Required]
        public required int IdDip_RapportoLavoro { get; set; }

        public int? IdAz_Sedi { get; set; }
        [ForeignKey("IdAz_Sedi")]
        public virtual Az_Sedi? Az_SediNavigation { get; set; }

        // reparto scelto dal dipendente nel kiosk o nel QR insieme all'attivita' (AT-TIMB.7); null se non indicato
        public int? IdAz_SediReparto { get; set; }
        [ForeignKey("IdAz_SediReparto")]
        public virtual Az_SediReparto? Az_SediRepartoNavigation { get; set; }

        public OrigineTimbratura Origine { get; set; } = OrigineTimbratura.App;

        // timbratura fatta senza rete e inviata dopo: vale l'ora del dispositivo
        public bool Differita { get; set; }
        public DateTime? DataDispositivo { get; set; }
        public DateTime DataRicezione { get; set; }

        public double? Latitudine { get; set; }
        public double? Longitudine { get; set; }
        public double? PrecisioneMetri { get; set; }
        public double? DistanzaMetri { get; set; }
        public EsitoGeofence EsitoGeofence { get; set; } = EsitoGeofence.NonRichiesto;

        // slot del QR usato (anti-replay: indice univoco sede + slot + rapporto)
        public long? QrSlot { get; set; }

        // kiosk: utente del dispositivo che ha registrato la timbratura per il dipendente
        [MaxLength(450)]
        public string? IdAspNetUsers_Operatore { get; set; }

        // lavoro senza rete (ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md): id univoco generato dal dispositivo
        // (anti-doppione: lo stesso id inviato due volte crea una sola timbratura) e anomalia trovata all'invio
        [MaxLength(64)]
        public string? IdDispositivo { get; set; }
        public AnomaliaTimbraturaOffline Anomalia { get; set; } = AnomaliaTimbraturaOffline.Nessuna;
    }

    /// <summary>timbratura inviata senza rete che il server ha salvato con un'attivita' di ripiego: l'HR la vede nelle Anomalie presenze</summary>
    public enum AnomaliaTimbraturaOffline
    {
        Nessuna = 0,
        /// <summary>dati di supporto del dispositivo scaduti o mancanti: attivita' non scelta, salvata con quella di default</summary>
        DaCompletare = 1,
        /// <summary>l'attivita' scelta offline non e' piu' valida: salvata con quella di default</summary>
        AttivitaNonValida = 2
    }

    /*
     Nota spese inviata senza rete (ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OFFLINE.md): anti-doppione. La richiesta comune
     (Dip_GG_Richiesta, schema Common) non si tocca: qui si "prenota" l'id univoco del dispositivo PRIMA di creare la nota
     (indice univoco: due invii contemporanei dello stesso id non passano entrambi) e a invio riuscito si salva la richiesta creata.
    */
    public class Dip_GG_RichiestaOffline : BaseEntity
    {
        [Required]
        [MaxLength(64)]
        public required string IdDispositivo { get; set; }

        [Required]
        [MaxLength(450)]
        public required string IdAspNetUsers { get; set; }

        // richiesta creata (null finche' l'invio e' in corso)
        public int? IdDip_GG_Richiesta { get; set; }

        public DateTime DataRicezione { get; set; }
    }

    public class Dip_TimbraturaPin : BaseEntity
    {
        [Required]
        public required int IdDip_Anagrafica { get; set; }
        [ForeignKey("IdDip_Anagrafica")]
        public virtual Dip_Anagrafica? Dip_AnagraficaNavigation { get; set; }

        [Required]
        public required int IdAz_Anagrafica { get; set; }

        // HMAC-SHA256 del PIN (chiave del server + azienda): si cerca per valore, il PIN non si ricava
        [MaxLength(100)]
        public string? PinHash { get; set; }

        [MaxLength(50)]
        public string? Badge { get; set; }
    }

    public enum RegolaGeofence
    {
        Nessuna = 0,
        Segnala = 1,
        Blocca = 2
    }

    public enum OrigineTimbratura
    {
        App = 0,
        Qr = 1,
        Kiosk = 2
    }

    public enum EsitoGeofence
    {
        NonRichiesto = 0,
        Dentro = 1,
        Fuori = 2,
        PosizioneMancante = 3,
        LavoroAgile = 4
    }
}
