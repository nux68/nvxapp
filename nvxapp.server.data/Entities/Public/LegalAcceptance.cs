using System.ComponentModel.DataAnnotations;

namespace nvxapp.server.data.Entities.Public
{
    /// <summary>Documenti legali per i quali si salva l'accettazione o la presa visione (versione decisa dal server: LegalDocumentCatalog).</summary>
    public enum LegalDocumentType
    {
        /// <summary>condizioni d'uso</summary>
        Terms = 1,
        /// <summary>informativa privacy</summary>
        Privacy = 2,
        /// <summary>accordo sul trattamento dei dati (DPA)</summary>
        Dpa = 3
    }

    public enum LegalAcceptanceKind
    {
        /// <summary>accettazione esplicita (alla registrazione, o dell'amministratore dell'azienda dopo un cambio di versione)</summary>
        Acceptance = 1,
        /// <summary>presa visione dell'informativa (non e' un consenso)</summary>
        Receipt = 2
    }

    /*
     Accettazioni e prese visione dei documenti legali (ANALISI_INFRASTRUCTURE_LANCIO_BETA.md §10-quinquies, BETA64 e BETA65):
     una riga per utente, documento e versione.
        - IdAspNetUsers: chi ha accettato o preso visione
        - IdCompany    : azienda dell'utente, se c'e' (le accettazioni di Condizioni e DPA valgono per l'azienda); null per gli studi
        - Document     : documento (LegalDocumentType)
        - Kind         : accettazione esplicita o presa visione
        - Version      : versione del documento decisa dal SERVER (mai quella mandata dal client)
        - AcceptedAt   : data e ora
        - IpAddress    : indirizzo IP della richiesta, se disponibile
     Spariscono con l'utente e con l'azienda (cancellazione fisica).
    */
    public class LegalAcceptance : BaseEntity
    {
        public const int VersionMaxLength = 20;
        public const int IpMaxLength = 45;

        [Required]
        public required string IdAspNetUsers { get; set; }

        public int? IdCompany { get; set; }

        public LegalDocumentType Document { get; set; }

        public LegalAcceptanceKind Kind { get; set; }

        [Required]
        [MaxLength(VersionMaxLength)]
        public string Version { get; set; } = string.Empty;

        public DateTime AcceptedAt { get; set; }

        [MaxLength(IpMaxLength)]
        public string? IpAddress { get; set; }
    }
}
