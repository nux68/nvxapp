using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Infrastructure;
using nvxapp.server.data.Interfaces;

namespace nvxapp.server.data.Repositories.Public
{
    // credenziali offline dei dispositivi (ANALISI_INFRASTRUCTURE_OFFLINE.md): vedi Entities/Public/Offline.cs
    public class OfflineDeviceRepository : Repository<PublicDbContext, OfflineDevice>, IOfflineDeviceRepository
    {
        public OfflineDeviceRepository(PublicDbContext dbContext,
                                       IServiceProvider provider,
                                       IHttpContextAccessor httpContextAccessor) : base(dbContext, provider, httpContextAccessor)
        {
        }

        // la richiesta si autentica con la credenziale stessa: UPDATE diretto, senza toccare data e utente della modifica
        public async Task SegnaUsoAsync(int id, DateTime quando)
        {
            await DbContext.Set<OfflineDevice>().Where(x => x.Id == id)
                           .ExecuteUpdateAsync(s => s.SetProperty(x => x.LastUsedAt, quando));
        }

        public async Task<int> RevocaDiUtenteAsync(string idAspNetUsers, int? idCompany, DateTime quando)
        {
            return await DbContext.Set<OfflineDevice>()
                                  .Where(x => x.IdAspNetUsers == idAspNetUsers && x.RevokedAt == null && (idCompany == null || x.IdCompany == idCompany))
                                  .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, quando));
        }

        public async Task<int> RevocaDiDispositivoAsync(string deviceId, DateTime quando)
        {
            return await DbContext.Set<OfflineDevice>()
                                  .Where(x => x.DeviceId == deviceId && x.RevokedAt == null)
                                  .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, quando));
        }
    }

    public interface IOfflineDeviceRepository : IRepository<OfflineDevice>
    {
        /// <summary>registra l'ultimo uso della credenziale</summary>
        Task SegnaUsoAsync(int id, DateTime quando);
        /// <summary>revoca le credenziali attive di un utente (di una sola azienda se indicata); restituisce quante</summary>
        Task<int> RevocaDiUtenteAsync(string idAspNetUsers, int? idCompany, DateTime quando);
        /// <summary>revoca la credenziale attiva di un dispositivo (di chiunque sia); restituisce quante</summary>
        Task<int> RevocaDiDispositivoAsync(string deviceId, DateTime quando);
    }
}
