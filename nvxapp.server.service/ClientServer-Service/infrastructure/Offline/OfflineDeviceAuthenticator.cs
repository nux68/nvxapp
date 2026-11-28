using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using nvxapp.server.data.Repositories.Public;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.Offline
{
    /// <summary>
    /// Identita' ricavata da una credenziale offline: gli stessi dati del token dell'applicazione (ServiceBase li legge
    /// dai claim della richiesta), piu' la credenziale usata. L'utente e' sempre quello del login: la credenziale non
    /// si rilascia mentre si impersona qualcuno.
    /// </summary>
    public class OfflineDeviceIdentity
    {
        public int IdDevice { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string Tenant { get; set; } = string.Empty;
        public string Dealer { get; set; } = string.Empty;
        public string FinancialAdvisor { get; set; } = string.Empty;
        public string Company { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
    }

    /*
     Verifica di una credenziale offline (ANALISI_INFRASTRUCTURE_OFFLINE.md, sezione 4). La credenziale vale se:
        - esiste (ricerca per impronta), non e' revocata e non e' scaduta
        - l'utente esiste ancora e non ha cambiato password (il security stamp e' quello della registrazione)
        - l'utente e' ancora collegato all'azienda e non e' disabilitato
        - il lavoro senza rete e' ancora attivo per l'azienda
     Tentativi falliti: non bloccano mai chi ha una credenziale valida (stesso IP di un ufficio o di un proxy); dallo stesso
     indirizzo se ne segnalano nel log MaxFallimenti in FinestraFallimenti (contatore in memoria, per istanza). La protezione
     vera e' il token (256 bit, non indovinabile) e il limite di frequenza.
    */
    public class OfflineDeviceAuthenticator : IOfflineDeviceAuthenticator
    {
        public const int MaxFallimenti = 20;
        public static readonly TimeSpan FinestraFallimenti = TimeSpan.FromMinutes(10);
        // l'ultimo uso si aggiorna al massimo una volta al minuto
        private static readonly TimeSpan _intervalloUltimoUso = TimeSpan.FromMinutes(1);
        private static readonly ConcurrentDictionary<string, (int Count, DateTime Start)> _fallimenti = new();

        private readonly IOfflineDeviceRepository _offlineDeviceRepository;
        private readonly IOfflineCompanySettingRepository _offlineCompanySettingRepository;
        private readonly IAspNetUsersRepository _aspNetUsersRepository;
        private readonly IUserCompanyRepository _userCompanyRepository;

        public OfflineDeviceAuthenticator(IOfflineDeviceRepository offlineDeviceRepository,
                                          IOfflineCompanySettingRepository offlineCompanySettingRepository,
                                          IAspNetUsersRepository aspNetUsersRepository,
                                          IUserCompanyRepository userCompanyRepository)
        {
            _offlineDeviceRepository = offlineDeviceRepository;
            _offlineCompanySettingRepository = offlineCompanySettingRepository;
            _aspNetUsersRepository = aspNetUsersRepository;
            _userCompanyRepository = userCompanyRepository;
        }

        public async Task<OfflineDeviceIdentity?> AuthenticateAsync(string? token, string clientKey)
        {
            // una credenziale valida non si rifiuta mai per i tentativi falliti dello stesso indirizzo
            // (un ufficio o un proxy condividono l'IP): i fallimenti si contano solo per segnalarli nel log
            var identita = await VerificaAsync(token);
            if (identita == null)
                Fallito(clientKey);
            return identita;
        }

        private async Task<OfflineDeviceIdentity?> VerificaAsync(string? token)
        {
            if (!OfflineTokenValue.LooksValid(token))
                return null;

            string hash = OfflineTokenValue.Hash(token!);
            var now = DateTime.Now;
            var entity = await _offlineDeviceRepository.FindAll(x => x.TokenHash == hash).FirstOrDefaultAsync();
            if (entity == null || entity.RevokedAt != null || entity.ExpiresAt <= now)
                return null;

            // utente esistente e password invariata dalla registrazione
            var stamp = await _aspNetUsersRepository.FindAll(x => x.Id == entity.IdAspNetUsers).Select(x => x.SecurityStamp).FirstOrDefaultAsync();
            if (stamp == null || !OfflineTokenValue.SameHash(OfflineTokenValue.Hash(stamp), entity.StampHash))
                return null;

            bool collegato = await _userCompanyRepository
                .FindAll(x => x.IdCompany == entity.IdCompany && x.IdAspNetUsers == entity.IdAspNetUsers && !x.Disabled)
                .AnyAsync();
            if (!collegato || !await _offlineCompanySettingRepository.IsEnabledAsync(entity.IdCompany))
                return null;

            if (entity.LastUsedAt == null || now - entity.LastUsedAt.Value > _intervalloUltimoUso)
                await _offlineDeviceRepository.SegnaUsoAsync(entity.Id, now);

            return new OfflineDeviceIdentity
            {
                IdDevice = entity.Id,
                DeviceName = entity.Name,
                UserId = entity.IdAspNetUsers,
                Tenant = entity.Tenant ?? string.Empty,
                Dealer = entity.IdDealer?.ToString() ?? string.Empty,
                FinancialAdvisor = entity.IdFinancialAdvisor?.ToString() ?? string.Empty,
                Company = entity.IdCompany.ToString(),
                ExpiresAt = entity.ExpiresAt
            };
        }

        private static void Fallito(string clientKey)
        {
            var now = DateTime.UtcNow;
            var f = _fallimenti.AddOrUpdate(clientKey, (1, now),
                (_, f) => now - f.Start > FinestraFallimenti ? (1, now) : (f.Count + 1, f.Start));
            if (f.Count == MaxFallimenti)
                Serilog.Log.Warning("Credenziali offline non valide ripetute da {Client}: {Count} in {Minutes} minuti", clientKey, f.Count, FinestraFallimenti.TotalMinutes);

            // la tabella non cresce senza limite: ogni tanto si tolgono le finestre scadute
            if (_fallimenti.Count > 10000)
                foreach (var k in _fallimenti.Where(x => now - x.Value.Start > FinestraFallimenti).Select(x => x.Key).ToList())
                    _fallimenti.TryRemove(k, out _);
        }
    }

    public interface IOfflineDeviceAuthenticator
    {
        /// <summary>identita' della credenziale; null = assente, sconosciuta, revocata, scaduta, non piu' valida o troppi tentativi falliti</summary>
        Task<OfflineDeviceIdentity?> AuthenticateAsync(string? token, string clientKey);
    }

    /*
     Credenziale offline: "hrpo_" + 32 byte casuali in base64url. Nel database resta solo l'impronta SHA-256: chi legge
     la tabella non puo' usare le credenziali. Il prefisso diverso da quello dei token MCP ("hrpp_") impedisce di
     scambiare i due tipi di token.
    */
    public static class OfflineTokenValue
    {
        public const string Prefix = "hrpo_";
        private const int PrefixLength = 10;

        public static string New() =>
            Prefix + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        public static string Hash(string value) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

        public static bool SameHash(string a, string b) =>
            CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a), Encoding.ASCII.GetBytes(b));

        public static string DisplayPrefix(string token) =>
            token.Length <= PrefixLength ? token : token[..PrefixLength];

        /// <summary>vero se il testo ha la forma di una credenziale (evita la ricerca nel database per i valori evidentemente estranei)</summary>
        public static bool LooksValid(string? token) =>
            !string.IsNullOrEmpty(token) && token.Length is > 20 and <= 80 && token.StartsWith(Prefix, StringComparison.Ordinal);
    }
}
