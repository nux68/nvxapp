using nvxapp.server.data.Entities.Tenant.GestionePresenze;
using nvxapp.server.data.Infrastructure;
using nvxapp.server.data.Interfaces;

namespace nvxapp.server.data.Repositories.Tenant.GestionePresenze
{
    public class Dip_GG_RichiestaOfflineRepository : Repository<AttendanceTrackingDbContext, Dip_GG_RichiestaOffline>, IDip_GG_RichiestaOfflineRepository
    {
        public Dip_GG_RichiestaOfflineRepository(AttendanceTrackingDbContext dbContext,
                             IServiceProvider provider,
                             Microsoft.AspNetCore.Http.IHttpContextAccessor httpContextAccessor)
            : base(dbContext, provider, httpContextAccessor)
        {
        }
    }

    public interface IDip_GG_RichiestaOfflineRepository : IRepository<Dip_GG_RichiestaOffline>
    {
    }
}
