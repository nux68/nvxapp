using Microsoft.EntityFrameworkCore;
using nvxapp.server.data.Localization;
using nvxapp.server.data.Repositories.Public;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.License
{
    /*
     Domande alla chat AI per azienda (ANALISI_INFRASTRUCTURE_LICENZE.md §5.2).
     Il limite mensile e' quello del piano di livello piu' alto tra le coperture dell'azienda (ILicenseGuard.AiQuestionLimitAsync);
     con le licenze spente non c'e' limite, ma le domande si contano comunque (statistica).
     Il contatore sta in AiConsumoMensile (una riga per azienda e mese) e si incrementa con un'istruzione atomica:
     TryConsumeAsync conta la domanda solo se il limite non e' raggiunto. Se la chiamata al fornitore non riesce si chiama ReleaseAsync.
    */
    public class AiQuotaStatus
    {
        /// <summary>domande al mese consentite (null = illimitate)</summary>
        public int? Limite { get; set; }
        public int Usate { get; set; }
        /// <summary>domande ancora disponibili questo mese (null = illimitate)</summary>
        public int? Rimaste => Limite == null ? null : Math.Max(0, Limite.Value - Usate);
    }

    /// <summary>Esito di TryConsumeAsync: la domanda e' stata conta (Consumata) oppure il limite del mese e' raggiunto.</summary>
    public class AiQuotaTicket
    {
        public bool Consumata { get; set; }
        public int Anno { get; set; }
        public int Mese { get; set; }
        public int? Limite { get; set; }
        public int? Rimaste { get; set; }
        /// <summary>lunghezza massima della risposta del piano in token (null = predefinito del fornitore)</summary>
        public int? MaxTokenRisposta { get; set; }
    }

    /// <summary>Limite mensile di domande AI raggiunto: il messaggio e' per l'utente (UserMessageException).</summary>
    public class AiQuotaExceededException : UserMessageException
    {
        public AiQuotaExceededException(string message) : base(message) { }
    }

    public interface IAiQuotaService
    {
        /// <summary>Limite e domande fatte nel mese corrente.</summary>
        Task<AiQuotaStatus> StatusAsync(int idCompany);

        /// <summary>Conta una domanda al fornitore AI; Consumata = false se il limite del mese e' raggiunto.</summary>
        Task<AiQuotaTicket> TryConsumeAsync(int idCompany);

        /// <summary>Toglie la domanda contata da TryConsumeAsync (chiamata al fornitore non riuscita).</summary>
        Task ReleaseAsync(int idCompany, AiQuotaTicket ticket);
    }

    public class AiQuotaService : IAiQuotaService
    {
        private readonly IAiConsumoMensileRepository _consumoRepository;
        private readonly ILicenseGuard _licenseGuard;

        public AiQuotaService(IAiConsumoMensileRepository consumoRepository, ILicenseGuard licenseGuard)
        {
            _consumoRepository = consumoRepository;
            _licenseGuard = licenseGuard;
        }

        public async Task<AiQuotaStatus> StatusAsync(int idCompany)
        {
            var oggi = DateTime.Now;
            int anno = oggi.Year, mese = oggi.Month;
            var usate = await _consumoRepository.FindAll(x => x.IdCompany == idCompany && x.Anno == anno && x.Mese == mese)
                                                .Select(x => x.Domande)
                                                .FirstOrDefaultAsync();
            return new AiQuotaStatus { Limite = await _licenseGuard.AiQuestionLimitAsync(idCompany), Usate = usate };
        }

        public async Task<AiQuotaTicket> TryConsumeAsync(int idCompany)
        {
            var oggi = DateTime.Now;
            var piano = await _licenseGuard.CompanyLimitsAsync(idCompany);
            var limite = piano.MaxDomandeAIMese;
            bool ok = await _consumoRepository.TryIncrementAsync(idCompany, oggi.Year, oggi.Month, limite ?? int.MaxValue);
            var ticket = new AiQuotaTicket { Consumata = ok, Anno = oggi.Year, Mese = oggi.Month, Limite = limite, MaxTokenRisposta = piano.MaxTokenRisposta };
            if (limite != null)
            {
                var usate = await _consumoRepository.FindAll(x => x.IdCompany == idCompany && x.Anno == ticket.Anno && x.Mese == ticket.Mese)
                                                    .Select(x => x.Domande)
                                                    .FirstOrDefaultAsync();
                ticket.Rimaste = Math.Max(0, limite.Value - usate);
            }
            return ticket;
        }

        /// <summary>Lunghezza massima della risposta: il piu' basso tra quello di chi chiama e quello del piano (null = nessun limite).</summary>
        public static int? TokenEffettivi(int? chiamante, int? piano)
            => chiamante == null ? piano : piano == null ? chiamante : Math.Min(chiamante.Value, piano.Value);

        public async Task ReleaseAsync(int idCompany, AiQuotaTicket ticket)
        {
            if (ticket.Consumata)
                await _consumoRepository.DecrementAsync(idCompany, ticket.Anno, ticket.Mese);
        }
    }
}
