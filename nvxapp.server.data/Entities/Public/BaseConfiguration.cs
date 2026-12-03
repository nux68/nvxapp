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
    */
    public class BaseConfiguration : BaseEntity
    {
        public const int SingleId = 1;

        public PlansMode PlansMode { get; set; } = PlansMode.AllPlans;
    }
}
