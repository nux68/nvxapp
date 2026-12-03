using nvxapp.server.service.ClientServer_Service.ModelsBase;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.Legal.Models
{
    // Accettazioni e prese visione dei documenti legali (BETA64, BETA65)

    /// <summary>documento legale con la versione corrente decisa dal server (Id = id della pagina /legal/&lt;id&gt;)</summary>
    public class LegalDocumentVersionModel
    {
        public string Id { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        /// <summary>data di aggiornamento aaaa-mm-gg</summary>
        public string Updated { get; set; } = string.Empty;
    }

    // lettura anonima (registrazione, pagine legali): versioni correnti di condizioni, informativa e DPA
    public class LegalVersionsGetInModel { }

    public class LegalVersionsGetOutModel : ModelResult
    {
        public List<LegalDocumentVersionModel> Documents { get; set; } = new List<LegalDocumentVersionModel>();
    }

    /// <summary>
    /// cosa l'utente deve ancora accettare per usare l'app. Mode: 0 = niente, 1 = accettazione (amministratore dell'azienda: condizioni, DPA e informativa),
    /// 2 = presa visione dell'informativa. Documents: i documenti da confermare, con la versione da mostrare.
    /// </summary>
    public class LegalPendingModel
    {
        public int Mode { get; set; }
        public List<LegalDocumentVersionModel> Documents { get; set; } = new List<LegalDocumentVersionModel>();
    }

    public class LegalAcceptPutInModel
    {
        /// <summary>documenti confermati, con la versione che l'utente ha visto (il server la confronta con quella corrente)</summary>
        public List<LegalDocumentVersionModel> Documents { get; set; } = new List<LegalDocumentVersionModel>();
    }

    public class LegalAcceptPutOutModel : ModelResult
    {
        /// <summary>cosa resta da accettare dopo il salvataggio (di norma niente)</summary>
        public LegalPendingModel Pending { get; set; } = new LegalPendingModel();
    }
}
