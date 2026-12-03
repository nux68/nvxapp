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
