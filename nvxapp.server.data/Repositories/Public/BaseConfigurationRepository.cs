using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Infrastructure;
using nvxapp.server.data.Interfaces;

namespace nvxapp.server.data.Repositories.Public
{
    // configurazione di base dell'installazione: una sola riga (BaseConfiguration.SingleId)
    public class BaseConfigurationRepository : Repository<PublicDbContext, BaseConfiguration>, IBaseConfigurationRepository
    {
        public BaseConfigurationRepository(PublicDbContext dbContext, IServiceProvider provider, IHttpContextAccessor httpContextAccessor)
            : base(dbContext, provider, httpContextAccessor)
        {
        }

        public Task<BaseConfiguration?> GetAsync(CancellationToken cancellationToken = default)
            => FindAll(x => x.Id == BaseConfiguration.SingleId).FirstOrDefaultAsync(cancellationToken);

        public async Task<PlansMode> GetPlansModeAsync(CancellationToken cancellationToken = default)
            => (await GetAsync(cancellationToken))?.PlansMode ?? PlansMode.AllPlans;

        public async Task<bool> GetFreeSignupsClosedAsync(CancellationToken cancellationToken = default)
            => (await GetAsync(cancellationToken))?.FreeSignupsClosed ?? false;

        public Task<int> SetDiskAlertActiveAsync(bool active, CancellationToken cancellationToken = default)
            => FindAll(x => x.Id == BaseConfiguration.SingleId && x.DiskAlertActive != active)
                   .ExecuteUpdateAsync(u => u.SetProperty(x => x.DiskAlertActive, active), cancellationToken);

        public async Task<BaseConfiguration> SetAsync(BaseConfiguration values, CancellationToken cancellationToken = default)
        {
            var row = await GetAsync(cancellationToken);
            if (row == null)
            {
                row = new BaseConfiguration { Id = BaseConfiguration.SingleId };
                Copy(values, row);
                return await CreateAsync(row);
            }
            Copy(values, row);
            return await UpdateAsync(row);
        }

        // campi modificabili dal SuperUser (Id e dati di audit restano della riga)
        private static void Copy(BaseConfiguration from, BaseConfiguration to)
        {
            to.PlansMode = from.PlansMode;
            to.PromoterName = from.PromoterName;
            to.ContactEmail = from.ContactEmail;
            to.PecEmail = from.PecEmail;
            to.PromoterAddress = from.PromoterAddress;
            to.ProjectStartDate = from.ProjectStartDate;
            to.ServiceName = from.ServiceName;
            to.FreeSignupsClosed = from.FreeSignupsClosed;
            to.DiskAlertThresholdPercent = from.DiskAlertThresholdPercent;
            // DiskAlertActive non si copia: e' lo stato del controllo periodico del disco, non una scelta del SuperUser
        }
    }

    public interface IBaseConfigurationRepository : IRepository<BaseConfiguration>
    {
        /// <summary>la riga della configurazione; null = non ancora creata (valgono i predefiniti)</summary>
        Task<BaseConfiguration?> GetAsync(CancellationToken cancellationToken = default);
        /// <summary>modalita' piani; senza riga: AllPlans</summary>
        Task<PlansMode> GetPlansModeAsync(CancellationToken cancellationToken = default);
        /// <summary>true = le nuove iscrizioni dal sito sono chiuse (BETA53); senza riga: false</summary>
        Task<bool> GetFreeSignupsClosedAsync(CancellationToken cancellationToken = default);
        /// <summary>imposta lo stato interno "avviso del disco gia' mandato" (solo il controllo periodico); restituisce le righe cambiate</summary>
        Task<int> SetDiskAlertActiveAsync(bool active, CancellationToken cancellationToken = default);
        /// <summary>salva la configurazione (modalita' piani, dati del promotore, iscrizioni e soglia del disco): crea la riga se manca</summary>
        Task<BaseConfiguration> SetAsync(BaseConfiguration values, CancellationToken cancellationToken = default);
    }
}
