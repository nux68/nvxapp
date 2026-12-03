using nvxapp.server.service.ClientServer_Service.ModelsBase;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.License.Models
{
    // Forzatura del piano (SuperUser, ANALISI_INFRASTRUCTURE_LICENZE.md §5.4)

    /// <summary>Licenza di un soggetto con lo stato della forzatura. DelloStudio = licenza dello studio che copre l'azienda: sola lettura.</summary>
    public class LicenseForcingItemModel
    {
        public int IdAbbonamento { get; set; }
        public int Ambito { get; set; }
        /// <summary>piano reale della licenza (1 Free, 2 Standard, 3 Pro)</summary>
        public int Livello { get; set; }
        public string? DescrizionePiano { get; set; }
        public int Stato { get; set; }
        public DateTime DataScadenza { get; set; }
        /// <summary>l'abbonamento e' valido oggi (attivo, anche nella grace): solo allora la forzatura agisce</summary>
        public bool Valida { get; set; }
        public bool InGrace { get; set; }
        public bool ForzaturaPro { get; set; }
        public string? Nota { get; set; }
        public DateTime? ForzaturaDal { get; set; }
        public string? ForzaturaUtente { get; set; }
        /// <summary>la forzatura si puo' impostare: licenza non annullata e piano inferiore al Pro</summary>
        public bool Forzabile { get; set; }
        public bool DelloStudio { get; set; }
        public string? Studio { get; set; }
    }

    // IdCompany oppure IdFinancialAdvisor (uno solo)
    public class LicenseForcingGetInModel
    {
        public int? IdCompany { get; set; }
        public int? IdFinancialAdvisor { get; set; }
    }
    public class LicenseForcingGetOutModel : ModelResult
    {
        public string Soggetto { get; set; } = string.Empty;
        public List<LicenseForcingItemModel> Licenza { get; set; } = new List<LicenseForcingItemModel>();
    }

    public class LicenseForcingPutItemModel
    {
        public int IdAbbonamento { get; set; }
        public bool ForzaturaPro { get; set; }
        public string? Nota { get; set; }
    }
    // salva in una volta le sole licenze modificate; non si puo' impostare la forzatura su una licenza dello studio dalla pagina dell'azienda
    public class LicenseForcingPutInModel
    {
        public List<LicenseForcingPutItemModel> Licenza { get; set; } = new List<LicenseForcingPutItemModel>();
    }
    public class LicenseForcingPutOutModel : ModelResult
    {
        public int Modificate { get; set; }
    }
}
