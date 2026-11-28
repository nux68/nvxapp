using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Infrastructure;
using nvxapp.server.data.Interfaces;

namespace nvxapp.server.data.Repositories.Public
{
    // lavoro senza rete dell'azienda (ANALISI_INFRASTRUCTURE_OFFLINE.md): vedi Entities/Public/Offline.cs
    public class OfflineCompanySettingRepository : Repository<PublicDbContext, OfflineCompanySetting>, IOfflineCompanySettingRepository
    {
        public OfflineCompanySettingRepository(PublicDbContext dbContext,
                                               IServiceProvider provider,
                                               IHttpContextAccessor httpContextAccessor) : base(dbContext, provider, httpContextAccessor)
        {
        }

        public Task<OfflineCompanySetting?> OfCompanyAsync(int idCompany)
            => FindAll(x => x.IdCompany == idCompany).FirstOrDefaultAsync();

        public async Task<bool> IsEnabledAsync(int idCompany)
        {
            var setting = await OfCompanyAsync(idCompany);
            return setting?.Enabled ?? true;
        }
    }

    public interface IOfflineCompanySettingRepository : IRepository<OfflineCompanySetting>
    {
        /// <summary>impostazione dell'azienda; null = mai impostata (funzione attiva)</summary>
        Task<OfflineCompanySetting?> OfCompanyAsync(int idCompany);
        /// <summary>lavoro senza rete attivo per l'azienda (senza impostazione: si')</summary>
        Task<bool> IsEnabledAsync(int idCompany);
    }
}
