using nvxapp.server.data.Entities.Public;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.Legal
{
    /// <summary>Documento legale per cui si salva l'accettazione: id della pagina /legal/&lt;id&gt;, versione e data di aggiornamento.</summary>
    public sealed record LegalDocumentInfo(LegalDocumentType Type, string Id, string Version, string Updated);

    /*
     Versioni dei documenti legali che si accettano o di cui si prende visione (ANALISI_INFRASTRUCTURE_LANCIO_BETA.md §10-quinquies, BETA64 e BETA65).
     FONTE UNICA DELLA VERSIONE: e' il server. Il client legge le versioni da LegalAcceptance/LegalVersionsGet (anonimo) e le mostra in testa alle
     pagine /legal/terms, /legal/privacy e /legal/dpa; alla registrazione e alla nuova accettazione rimanda quelle che ha mostrato, ma il server le
     SALVA sempre da qui e rifiuta la richiesta se non coincidono (documento cambiato nel frattempo). Il client non decide mai la versione.

     Come si aggiorna un documento: si modifica il testo in nvxapp.client/src/assets/legal/*.json e si alza qui la versione (e la data):
     al primo accesso l'amministratore dell'azienda (CompanyPowerAdmin) deve accettare di nuovo Condizioni e DPA, e ogni utente prendere visione
     della nuova informativa (Privacy). Le altre pagine legali non si accettano e hanno la versione in legal-documents.ts del client.
    */
    public static class LegalDocumentCatalog
    {
        public static readonly IReadOnlyList<LegalDocumentInfo> Documents = new[]
        {
            new LegalDocumentInfo(LegalDocumentType.Terms, "terms", "1.0", "2026-12-03"),
            new LegalDocumentInfo(LegalDocumentType.Privacy, "privacy", "1.0", "2026-12-03"),
            new LegalDocumentInfo(LegalDocumentType.Dpa, "dpa", "1.0", "2026-12-03"),
        };

        public static LegalDocumentInfo Get(LegalDocumentType type) => Documents.First(x => x.Type == type);

        public static LegalDocumentInfo? ById(string? id) => Documents.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
    }
}
