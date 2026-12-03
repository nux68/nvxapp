using nvxapp.server.service.ClientServer_Service.ModelsBase;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.BaseConfiguration.Models
{
    // Configurazione di base del SuperUser (ANALISI_INFRASTRUCTURE_LICENZE.md, "Configurazione di base e modalita' piani")

    /// <summary>
    /// configurazione di base (una sola riga); PlansMode: 0 = tutti i piani, 1 = solo Free (enum PlansMode).
    /// Dati del promotore (pagine legali pubbliche, ANALISI_INFRASTRUCTURE_LANCIO_BETA.md §10-quater): vuoti = "in corso di definizione".
    /// </summary>
    public class BaseConfigurationModel
    {
        public int PlansMode { get; set; }
        public string? PromoterName { get; set; }
        public string? ContactEmail { get; set; }
        public string? PecEmail { get; set; }
        public string? PromoterAddress { get; set; }
        public DateTime? ProjectStartDate { get; set; }
        public string? ServiceName { get; set; }
        // protezioni del gestore (BETA53): iscrizioni chiuse e soglia (%) di disco occupato oltre la quale si avvisa il SuperUser
        public bool FreeSignupsClosed { get; set; }
        public int DiskAlertThresholdPercent { get; set; } = 80;
        // sola lettura (misurati al momento della richiesta, mai salvati dal client): disco occupato in % sul volume piu' pieno tra file ed export
        // (null = non misurabile) e avviso gia' mandato per il superamento in corso
        public int? DiskUsedPercent { get; set; }
        public bool DiskAlertActive { get; set; }
    }

    public class BaseConfigurationGetInModel { }

    public class BaseConfigurationGetOutModel : ModelResult
    {
        public BaseConfigurationModel Configuration { get; set; } = new BaseConfigurationModel();
    }

    public class BaseConfigurationPutInModel
    {
        public BaseConfigurationModel Configuration { get; set; } = new BaseConfigurationModel();
    }

    public class BaseConfigurationPutOutModel : ModelResult
    {
        public BaseConfigurationModel Configuration { get; set; } = new BaseConfigurationModel();
    }

    // lettura anonima (sito, registrazione, sottoscrizione): SOLO la modalita' piani, niente altro della configurazione
    public class PlansModeGetInModel { }

    public class PlansModeGetOutModel : ModelResult
    {
        public int PlansMode { get; set; }
    }

    // lettura anonima (registrazione): SOLO se le nuove iscrizioni sono chiuse
    public class SignupStatusGetInModel { }

    public class SignupStatusGetOutModel : ModelResult
    {
        public bool Closed { get; set; }
    }

    // lettura anonima per le pagine legali: SOLO i dati pubblici del promotore (mai la modalita' piani ne' altro della configurazione)
    public class PublicInfoGetInModel { }

    public class PublicInfoGetOutModel : ModelResult
    {
        public string? PromoterName { get; set; }
        public string? ContactEmail { get; set; }
        public string? PecEmail { get; set; }
        public string? PromoterAddress { get; set; }
        public DateTime? ProjectStartDate { get; set; }
        public string? ServiceName { get; set; }
    }
}
