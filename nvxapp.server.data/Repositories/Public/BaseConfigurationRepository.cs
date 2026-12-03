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

        public async Task<BaseConfiguration> SetPlansModeAsync(PlansMode plansMode, CancellationToken cancellationToken = default)
        {
            var row = await GetAsync(cancellationToken);
            if (row == null)
                return await CreateAsync(new BaseConfiguration { Id = BaseConfiguration.SingleId, PlansMode = plansMode });
            row.PlansMode = plansMode;
            return await UpdateAsync(row);
        }
    }

    public interface IBaseConfigurationRepository : IRepository<BaseConfiguration>
    {
        /// <summary>la riga della configurazione; null = non ancora creata (valgono i predefiniti)</summary>
        Task<BaseConfiguration?> GetAsync(CancellationToken cancellationToken = default);
        /// <summary>modalita' piani; senza riga: AllPlans</summary>
        Task<PlansMode> GetPlansModeAsync(CancellationToken cancellationToken = default);
        Task<BaseConfiguration> SetPlansModeAsync(PlansMode plansMode, CancellationToken cancellationToken = default);
    }
}
