using Microsoft.AspNetCore.Http;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Infrastructure;
using nvxapp.server.data.Interfaces;

namespace nvxapp.server.data.Repositories.Public
{
    // accettazioni e prese visione dei documenti legali (BETA64, BETA65)
    public class LegalAcceptanceRepository : Repository<PublicDbContext, LegalAcceptance>, ILegalAcceptanceRepository
    {
        public LegalAcceptanceRepository(PublicDbContext dbContext, IServiceProvider provider, IHttpContextAccessor httpContextAccessor)
            : base(dbContext, provider, httpContextAccessor)
        {
        }
    }

    public interface ILegalAcceptanceRepository : IRepository<LegalAcceptance>
    {
    }
}
