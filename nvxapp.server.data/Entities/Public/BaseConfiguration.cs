namespace nvxapp.server.data.Entities.Public
{
    /// <summary>Come si mostrano i piani delle licenze (sito, registrazione, sottoscrizione).</summary>
    public enum PlansMode
    {
        /// <summary>Free, Standard e Pro (predefinito: nulla cambia finche' il SuperUser non sceglie)</summary>
        AllPlans = 0,
        /// <summary>solo Free: Standard e Pro non si mostrano e non si possono sottoscrivere</summary>
        FreeOnly = 1
    }

    /*
     Configurazione di base dell'installazione, decisa dal SuperUser (ANALISI_INFRASTRUCTURE_LICENZE.md, "Configurazione di base e modalita' piani").
     UNA SOLA riga (Id = 1, vincolo sulla tabella e riga creata dalla migration): ogni nuova configurazione e' una nuova colonna tipizzata,
     con un valore predefinito che lascia il comportamento com'e'. Diversa da AppSetting (chiave/valore testuale dei parametri tecnici).
        - PlansMode: modalita' piani (AllPlans / FreeOnly)
        - dati del promotore, mostrati nelle pagine legali pubbliche (ANALISI_INFRASTRUCTURE_LANCIO_BETA.md §10-quater);
          vuoti = le pagine mostrano "in corso di definizione", mai dati inventati:
            PromoterName (nome del promotore/titolare), ContactEmail, PecEmail, PromoterAddress (citta'/indirizzo),
            ProjectStartDate (data di inizio del progetto), ServiceName (nome del servizio; vuoto = nome del sito)
        - protezioni del gestore (offerta Free, ANALISI_INFRASTRUCTURE_LANCIO_BETA.md §10-ter, BETA53):
            FreeSignupsClosed (true = le nuove iscrizioni dal sito sono chiuse: la registrazione le rifiuta lato server e la pagina lo dice),
            DiskAlertThresholdPercent (percentuale di disco occupato oltre la quale si avvisa il SuperUser; predefinito 80),
            DiskAlertActive (stato interno del controllo periodico del disco: avviso gia' mandato per il superamento in corso; non si modifica a mano)
    */
    public class BaseConfiguration : BaseEntity
    {
        public const int SingleId = 1;

        public const int PromoterNameMaxLength = 200;
        public const int ContactEmailMaxLength = 200;
        public const int PecEmailMaxLength = 200;
        public const int PromoterAddressMaxLength = 300;
        public const int ServiceNameMaxLength = 100;

        public const int DiskAlertThresholdDefault = 80;
        public const int DiskAlertThresholdMin = 1;
        public const int DiskAlertThresholdMax = 99;

        public PlansMode PlansMode { get; set; } = PlansMode.AllPlans;

        public string? PromoterName { get; set; }
        public string? ContactEmail { get; set; }
        public string? PecEmail { get; set; }
        public string? PromoterAddress { get; set; }
        public DateTime? ProjectStartDate { get; set; }
        public string? ServiceName { get; set; }

        public bool FreeSignupsClosed { get; set; }

        public int DiskAlertThresholdPercent { get; set; } = DiskAlertThresholdDefault;

        public bool DiskAlertActive { get; set; }
    }
}
