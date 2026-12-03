using nvxapp.server.service.ClientServer_Service.ModelsBase;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.BaseConfiguration.Models
{
    // Configurazione di base del SuperUser (ANALISI_INFRASTRUCTURE_LICENZE.md, "Configurazione di base e modalita' piani")

    /// <summary>configurazione di base (una sola riga); PlansMode: 0 = tutti i piani, 1 = solo Free (enum PlansMode)</summary>
    public class BaseConfigurationModel
    {
        public int PlansMode { get; set; }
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
}
