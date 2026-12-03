using Microsoft.EntityFrameworkCore;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Localization;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Legal.Models;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.Legal
{
    /*
     Accettazioni e prese visione dei documenti legali (BETA64, BETA65). Regole, per RUOLO (mai dal solo roles[0]: un utente puo' avere piu' ruoli):
        - SuperUser, centro, studio e utenti senza azienda: nessun obbligo (gestiscono il servizio o altre aziende, non sono dipendenti di
          un'azienda cliente: l'informativa per loro sta nelle pagine pubbliche); non si bloccano mai.
        - CompanyPowerAdmin (anche se ha pure altri ruoli): ACCETTAZIONE esplicita di Condizioni d'uso e DPA a nome dell'azienda, valida per
          l'azienda (basta che la faccia uno dei PowerAdmin: se un altro la ha gia' fatta per la versione corrente non si richiede di nuovo),
          piu' la presa visione personale dell'informativa privacy.
        - ogni altro utente di un'azienda (CompanyAdmin, User, anche insieme): PRESA VISIONE dell'informativa privacy (non e' un consenso).
        Una nuova versione di un documento (LegalDocumentCatalog) fa ripartire la richiesta.
        - Durante l'impersonificazione non si chiede e non si salva niente a nome dell'utente impersonato (lo controlla chi chiama).
     La privacy e' sempre personale: l'amministratore che accetta salva anche la sua presa visione dell'informativa.
    */
    public class LegalAcceptanceManager : ILegalAcceptanceManager
    {
        private readonly ILegalAcceptanceRepository _legalAcceptanceRepository;
        private readonly IUserCompanyRepository _userCompanyRepository;

        public LegalAcceptanceManager(ILegalAcceptanceRepository legalAcceptanceRepository, IUserCompanyRepository userCompanyRepository)
        {
            _legalAcceptanceRepository = legalAcceptanceRepository;
            _userCompanyRepository = userCompanyRepository;
        }

        public async Task<LegalPendingModel> PendingAsync(string userId, IEnumerable<string> roles)
            => (await StatoAsync(userId, roles)).Model;

        public async Task<LegalPendingModel> AcceptAsync(string userId, IEnumerable<string> roles, IEnumerable<LegalDocumentVersionModel> confermati, string? ip)
        {
            var stato = await StatoAsync(userId, roles);
            if (stato.Mancanti.Count == 0)
                return stato.Model;

            // ogni documento da accettare va confermato con la versione corrente: altrimenti il testo e' cambiato dopo che l'utente lo ha visto
            var inviati = confermati?.ToList() ?? new List<LegalDocumentVersionModel>();
            foreach (var tipo in stato.Mancanti)
            {
                var doc = LegalDocumentCatalog.Get(tipo);
                var inviato = inviati.FirstOrDefault(x => string.Equals(x.Id, doc.Id, StringComparison.OrdinalIgnoreCase));
                if (inviato == null)
                    throw new UserMessageException(InfrastructureMessages.Get("LegalAcceptIncomplete"));
                if (!string.Equals(inviato.Version, doc.Version, StringComparison.Ordinal))
                    throw new UserMessageException(InfrastructureMessages.Get("LegalVersionChanged"));
            }

            var ora = DateTime.Now;
            foreach (var tipo in stato.Mancanti)
            {
                var doc = LegalDocumentCatalog.Get(tipo);
                bool accettazione = tipo != LegalDocumentType.Privacy || stato.Amministratore;
                await _legalAcceptanceRepository.CreateAsync(new LegalAcceptance
                {
                    IdAspNetUsers = userId,
                    IdCompany = stato.IdCompany,
                    Document = tipo,
                    Kind = accettazione ? LegalAcceptanceKind.Acceptance : LegalAcceptanceKind.Receipt,
                    Version = doc.Version,
                    AcceptedAt = ora,
                    IpAddress = Taglia(ip)
                });
            }
            return (await StatoAsync(userId, roles)).Model;
        }

        public async Task RecordAsync(IEnumerable<string> userIds, int? idCompany, DateTime at, string? ip, string terms, string privacy, string dpa)
        {
            foreach (var userId in userIds.Where(x => !string.IsNullOrEmpty(x)).Distinct())
            {
                foreach (var (tipo, versione) in new[] { (LegalDocumentType.Terms, terms), (LegalDocumentType.Privacy, privacy), (LegalDocumentType.Dpa, dpa) })
                {
                    await _legalAcceptanceRepository.CreateAsync(new LegalAcceptance
                    {
                        IdAspNetUsers = userId,
                        IdCompany = idCompany,
                        Document = tipo,
                        Kind = LegalAcceptanceKind.Acceptance,
                        Version = versione,
                        AcceptedAt = at,
                        IpAddress = Taglia(ip)
                    });
                }
            }
        }

        private class Stato
        {
            public bool Amministratore { get; set; }
            public int? IdCompany { get; set; }
            public List<LegalDocumentType> Mancanti { get; set; } = new List<LegalDocumentType>();
            public LegalPendingModel Model { get; set; } = new LegalPendingModel();
        }

        private async Task<Stato> StatoAsync(string userId, IEnumerable<string> roles)
        {
            var stato = new Stato();
            var ruoli = roles?.ToHashSet() ?? new HashSet<string>();
            if (string.IsNullOrEmpty(userId) || ruoli.Contains("SuperUser"))
                return stato;

            var idCompany = await _userCompanyRepository.FindAll(x => x.IdAspNetUsers == userId && !x.Disabled)
                                                        .OrderBy(x => x.Id).Select(x => (int?)x.IdCompany).FirstOrDefaultAsync();
            if (idCompany == null)
                return stato;
            stato.IdCompany = idCompany;
            stato.Amministratore = ruoli.Contains("CompanyPowerAdmin");

            if (stato.Amministratore)
            {
                foreach (var tipo in new[] { LegalDocumentType.Terms, LegalDocumentType.Dpa })
                {
                    string versione = LegalDocumentCatalog.Get(tipo).Version;
                    bool fatta = await _legalAcceptanceRepository.FindAll(x => x.IdCompany == idCompany && x.Document == tipo && x.Version == versione
                                                                               && x.Kind == LegalAcceptanceKind.Acceptance).AnyAsync();
                    if (!fatta)
                        stato.Mancanti.Add(tipo);
                }
            }
            // informativa: sempre personale (accettazione o presa visione dell'utente per la versione corrente)
            string versionePrivacy = LegalDocumentCatalog.Get(LegalDocumentType.Privacy).Version;
            if (!await _legalAcceptanceRepository.FindAll(x => x.IdAspNetUsers == userId && x.Document == LegalDocumentType.Privacy && x.Version == versionePrivacy).AnyAsync())
                stato.Mancanti.Add(LegalDocumentType.Privacy);

            if (stato.Mancanti.Count == 0)
                return stato;

            // ordine di presentazione: condizioni, informativa, DPA
            stato.Mancanti = stato.Mancanti.OrderBy(x => x == LegalDocumentType.Terms ? 0 : x == LegalDocumentType.Privacy ? 1 : 2).ToList();
            stato.Model = new LegalPendingModel
            {
                Mode = stato.Mancanti.Any(x => x != LegalDocumentType.Privacy) ? 1 : 2,
                Documents = stato.Mancanti.Select(x => Modello(LegalDocumentCatalog.Get(x))).ToList()
            };
            return stato;
        }

        public static LegalDocumentVersionModel Modello(LegalDocumentInfo doc)
            => new() { Id = doc.Id, Version = doc.Version, Updated = doc.Updated };

        private static string? Taglia(string? ip)
            => string.IsNullOrWhiteSpace(ip) ? null : ip.Trim().Length > LegalAcceptance.IpMaxLength ? ip.Trim().Substring(0, LegalAcceptance.IpMaxLength) : ip.Trim();
    }

    public interface ILegalAcceptanceManager
    {
        /// <summary>cosa l'utente deve ancora accettare (Mode 0 = niente); i ruoli sono quelli dell'utente</summary>
        Task<LegalPendingModel> PendingAsync(string userId, IEnumerable<string> roles);

        /// <summary>salva le accettazioni mancanti se i documenti confermati hanno la versione corrente; restituisce cosa resta da accettare</summary>
        Task<LegalPendingModel> AcceptAsync(string userId, IEnumerable<string> roles, IEnumerable<LegalDocumentVersionModel> confermati, string? ip);

        /// <summary>salva l'accettazione di condizioni, informativa e DPA fatta alla registrazione (data e IP della richiesta)</summary>
        Task RecordAsync(IEnumerable<string> userIds, int? idCompany, DateTime at, string? ip, string terms, string privacy, string dpa);
    }
}
