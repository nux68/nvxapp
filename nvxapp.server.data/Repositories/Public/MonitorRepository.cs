using System.Linq.Expressions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Infrastructure;
using nvxapp.server.data.Interfaces;

namespace nvxapp.server.data.Repositories.Public
{
    /*
     Repository del monitoraggio (ANALISI_INFRASTRUCTURE_MONITORAGGIO.md, schema "monitor").
     Le scritture arrivano a gruppi dal servizio in background (MonitorWriterService); le letture dalle viste
     (MonitoringService). La pulizia a scadenza usa ExecuteDelete (nessun caricamento in memoria).
    */
    public abstract class MonitorRepositoryBase<T> : Repository<PublicDbContext, T> where T : class
    {
        protected MonitorRepositoryBase(PublicDbContext dbContext, IServiceProvider provider, IHttpContextAccessor httpContextAccessor)
            : base(dbContext, provider, httpContextAccessor)
        {
        }

        /// <summary>aggiunge le righe e salva una volta sola</summary>
        public async Task AddBatchAsync(IEnumerable<T> rows, CancellationToken cancellationToken = default)
        {
            DbContext.Set<T>().AddRange(rows);
            await DbContext.SaveChangesAsync(cancellationToken);
        }

        /// <summary>cancella le righe che soddisfano la condizione (scadenza); restituisce quante</summary>
        public Task<int> DeleteWhereAsync(Expression<Func<T, bool>> where, CancellationToken cancellationToken = default)
            => DbContext.Set<T>().Where(where).ExecuteDeleteAsync(cancellationToken);

        /// <summary>lettura senza tracciamento per le viste</summary>
        public IQueryable<T> Query(Expression<Func<T, bool>> where) => DbContext.Set<T>().AsNoTracking().Where(where);
    }

    public interface IMonitorRepositoryBase<T> : IRepository<T> where T : class
    {
        Task AddBatchAsync(IEnumerable<T> rows, CancellationToken cancellationToken = default);
        Task<int> DeleteWhereAsync(Expression<Func<T, bool>> where, CancellationToken cancellationToken = default);
        IQueryable<T> Query(Expression<Func<T, bool>> where);
    }

    // ---------------------------------------------------------------------------------------------

    public class MonAccessEventRepository : MonitorRepositoryBase<Mon_AccessEvent>, IMonAccessEventRepository
    {
        public MonAccessEventRepository(PublicDbContext dbContext, IServiceProvider provider, IHttpContextAccessor httpContextAccessor)
            : base(dbContext, provider, httpContextAccessor) { }

        /// <summary>ultimo accesso dell'utente (campi su AspNetUsers), senza passare da UserManager (niente nuovo stamp)</summary>
        public Task UpdateLastAccessAsync(string idAspNetUsers, DateTime when, MonDevice device, CancellationToken cancellationToken = default)
            => DbContext.Set<ApplicationUser>()
                        .Where(u => u.Id == idAspNetUsers && (u.LastAccessAt == null || u.LastAccessAt < when))
                        .ExecuteUpdateAsync(s => s.SetProperty(u => u.LastAccessAt, when).SetProperty(u => u.LastAccessDevice, device), cancellationToken);
    }

    public interface IMonAccessEventRepository : IMonitorRepositoryBase<Mon_AccessEvent>
    {
        Task UpdateLastAccessAsync(string idAspNetUsers, DateTime when, MonDevice device, CancellationToken cancellationToken = default);
    }

    // ---------------------------------------------------------------------------------------------

    public class MonUsageEventRepository : MonitorRepositoryBase<Mon_UsageEvent>, IMonUsageEventRepository
    {
        public MonUsageEventRepository(PublicDbContext dbContext, IServiceProvider provider, IHttpContextAccessor httpContextAccessor)
            : base(dbContext, provider, httpContextAccessor) { }
    }

    public interface IMonUsageEventRepository : IMonitorRepositoryBase<Mon_UsageEvent>
    {
    }

    // ---------------------------------------------------------------------------------------------

    public class MonUsageDailyRepository : MonitorRepositoryBase<Mon_UsageDaily>, IMonUsageDailyRepository
    {
        public MonUsageDailyRepository(PublicDbContext dbContext, IServiceProvider provider, IHttpContextAccessor httpContextAccessor)
            : base(dbContext, provider, httpContextAccessor) { }

        /// <summary>ricalcola l'aggregato del giorno dagli eventi (esclusi quelli marcati); restituisce le righe scritte</summary>
        public async Task<int> AggregateDayAsync(DateTime day, CancellationToken cancellationToken = default)
        {
            var dal = day.Date;
            var al = dal.AddDays(1);

            var righe = await DbContext.Set<Mon_UsageEvent>().AsNoTracking()
                .Where(e => e.Data >= dal && e.Data < al && !e.Excluded)
                .GroupBy(e => new { e.IdCompany, e.Application, e.Type, e.Code, e.Role, e.Device, e.Channel })
                .Select(g => new Mon_UsageDaily
                {
                    Day = dal,
                    IdCompany = g.Key.IdCompany,
                    Application = g.Key.Application,
                    Type = g.Key.Type,
                    Code = g.Key.Code,
                    Role = g.Key.Role,
                    Device = g.Key.Device,
                    Channel = g.Key.Channel,
                    Events = g.Count(),
                    Users = g.Select(x => x.IdAspNetUsers).Distinct().Count()
                })
                .ToListAsync(cancellationToken);

            await DbContext.Set<Mon_UsageDaily>().Where(d => d.Day == dal).ExecuteDeleteAsync(cancellationToken);
            if (righe.Count > 0)
            {
                DbContext.Set<Mon_UsageDaily>().AddRange(righe);
                await DbContext.SaveChangesAsync(cancellationToken);
            }
            return righe.Count;
        }

        /// <summary>giorni con eventi ma senza aggregato (prima di oggi)</summary>
        public async Task<List<DateTime>> DaysToAggregateAsync(DateTime before, CancellationToken cancellationToken = default)
        {
            var conEventi = await DbContext.Set<Mon_UsageEvent>().AsNoTracking()
                .Where(e => e.Data < before)
                .Select(e => e.Data.Date).Distinct().ToListAsync(cancellationToken);
            var aggregati = await DbContext.Set<Mon_UsageDaily>().AsNoTracking()
                .Select(d => d.Day).Distinct().ToListAsync(cancellationToken);
            return conEventi.Except(aggregati).OrderBy(d => d).ToList();
        }
    }

    public interface IMonUsageDailyRepository : IMonitorRepositoryBase<Mon_UsageDaily>
    {
        Task<int> AggregateDayAsync(DateTime day, CancellationToken cancellationToken = default);
        Task<List<DateTime>> DaysToAggregateAsync(DateTime before, CancellationToken cancellationToken = default);
    }

    // ---------------------------------------------------------------------------------------------

    public class MonAssistantEventRepository : MonitorRepositoryBase<Mon_AssistantEvent>, IMonAssistantEventRepository
    {
        public MonAssistantEventRepository(PublicDbContext dbContext, IServiceProvider provider, IHttpContextAccessor httpContextAccessor)
            : base(dbContext, provider, httpContextAccessor) { }
    }

    public interface IMonAssistantEventRepository : IMonitorRepositoryBase<Mon_AssistantEvent>
    {
    }

    // ---------------------------------------------------------------------------------------------

    public class MonApiStatRepository : MonitorRepositoryBase<Mon_ApiStat>, IMonApiStatRepository
    {
        public MonApiStatRepository(PublicDbContext dbContext, IServiceProvider provider, IHttpContextAccessor httpContextAccessor)
            : base(dbContext, provider, httpContextAccessor) { }

        /// <summary>somma i contatori alle righe esistenti (stessa ora ed endpoint) o le crea</summary>
        public async Task MergeAsync(IReadOnlyCollection<Mon_ApiStat> parziali, CancellationToken cancellationToken = default)
        {
            if (parziali.Count == 0) return;
            var ore = parziali.Select(p => p.Hour).Distinct().ToList();
            var esistenti = await DbContext.Set<Mon_ApiStat>().Where(s => ore.Contains(s.Hour)).ToListAsync(cancellationToken);
            foreach (var p in parziali)
            {
                var riga = esistenti.FirstOrDefault(s => s.Hour == p.Hour && s.Endpoint == p.Endpoint);
                if (riga == null)
                {
                    DbContext.Set<Mon_ApiStat>().Add(p);
                    esistenti.Add(p);
                    continue;
                }
                riga.Calls += p.Calls;
                riga.Errors4xx += p.Errors4xx;
                riga.Errors5xx += p.Errors5xx;
                riga.TotalMs += p.TotalMs;
                riga.Slow += p.Slow;
                riga.MaxMs = Math.Max(riga.MaxMs, p.MaxMs);
            }
            await DbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public interface IMonApiStatRepository : IMonitorRepositoryBase<Mon_ApiStat>
    {
        Task MergeAsync(IReadOnlyCollection<Mon_ApiStat> parziali, CancellationToken cancellationToken = default);
    }

    // ---------------------------------------------------------------------------------------------

    public class MonErrorGroupRepository : MonitorRepositoryBase<Mon_ErrorGroup>, IMonErrorGroupRepository
    {
        public MonErrorGroupRepository(PublicDbContext dbContext, IServiceProvider provider, IHttpContextAccessor httpContextAccessor)
            : base(dbContext, provider, httpContextAccessor) { }

        /// <summary>aggiorna i gruppi con la stessa firma (conteggio, ultima volta) o li crea</summary>
        public async Task MergeAsync(IReadOnlyCollection<Mon_ErrorGroup> parziali, CancellationToken cancellationToken = default)
        {
            if (parziali.Count == 0) return;
            var firme = parziali.Select(p => p.Signature).Distinct().ToList();
            var esistenti = await DbContext.Set<Mon_ErrorGroup>().Where(g => firme.Contains(g.Signature)).ToListAsync(cancellationToken);
            foreach (var p in parziali)
            {
                var riga = esistenti.FirstOrDefault(g => g.Source == p.Source && g.Signature == p.Signature);
                if (riga == null)
                {
                    DbContext.Set<Mon_ErrorGroup>().Add(p);
                    esistenti.Add(p);
                    continue;
                }
                riga.Count += p.Count;
                if (p.LastSeen >= riga.LastSeen)
                {
                    riga.LastSeen = p.LastSeen;
                    riga.Message = p.Message;
                    riga.LastGuid = p.LastGuid;
                    riga.LastIdCompany = p.LastIdCompany;
                    riga.Page = p.Page ?? riga.Page;
                    riga.Version = p.Version ?? riga.Version;
                }
            }
            await DbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public interface IMonErrorGroupRepository : IMonitorRepositoryBase<Mon_ErrorGroup>
    {
        Task MergeAsync(IReadOnlyCollection<Mon_ErrorGroup> parziali, CancellationToken cancellationToken = default);
    }

    // ---------------------------------------------------------------------------------------------

    public class MonJobRunRepository : MonitorRepositoryBase<Mon_JobRun>, IMonJobRunRepository
    {
        public MonJobRunRepository(PublicDbContext dbContext, IServiceProvider provider, IHttpContextAccessor httpContextAccessor)
            : base(dbContext, provider, httpContextAccessor) { }
    }

    public interface IMonJobRunRepository : IMonitorRepositoryBase<Mon_JobRun>
    {
    }

    // ---------------------------------------------------------------------------------------------

    public class MonAuditEventRepository : MonitorRepositoryBase<Mon_AuditEvent>, IMonAuditEventRepository
    {
        public MonAuditEventRepository(PublicDbContext dbContext, IServiceProvider provider, IHttpContextAccessor httpContextAccessor)
            : base(dbContext, provider, httpContextAccessor) { }
    }

    public interface IMonAuditEventRepository : IMonitorRepositoryBase<Mon_AuditEvent>
    {
    }

    // ---------------------------------------------------------------------------------------------

    public class MonAiCallEventRepository : MonitorRepositoryBase<Mon_AiCallEvent>, IMonAiCallEventRepository
    {
        public MonAiCallEventRepository(PublicDbContext dbContext, IServiceProvider provider, IHttpContextAccessor httpContextAccessor)
            : base(dbContext, provider, httpContextAccessor) { }
    }

    public interface IMonAiCallEventRepository : IMonitorRepositoryBase<Mon_AiCallEvent>
    {
    }

    // ---------------------------------------------------------------------------------------------

    public class MonAiUsageDailyRepository : MonitorRepositoryBase<Mon_AiUsageDaily>, IMonAiUsageDailyRepository
    {
        public MonAiUsageDailyRepository(PublicDbContext dbContext, IServiceProvider provider, IHttpContextAccessor httpContextAccessor)
            : base(dbContext, provider, httpContextAccessor) { }

        /// <summary>ricalcola l'aggregato del giorno dalle chiamate AI; restituisce le righe scritte</summary>
        public async Task<int> AggregateDayAsync(DateTime day, CancellationToken cancellationToken = default)
        {
            var dal = day.Date;
            var al = dal.AddDays(1);

            var righe = await DbContext.Set<Mon_AiCallEvent>().AsNoTracking()
                .Where(e => e.Data >= dal && e.Data < al)
                .GroupBy(e => new { e.IdCompany, e.Provider, e.Model, e.Kind })
                .Select(g => new Mon_AiUsageDaily
                {
                    Day = dal,
                    IdCompany = g.Key.IdCompany,
                    Provider = g.Key.Provider,
                    Model = g.Key.Model,
                    Kind = g.Key.Kind,
                    Calls = g.Count(),
                    Errors = g.Count(x => !x.Success),
                    TokenIn = g.Sum(x => (long)(x.TokenIn ?? 0)),
                    TokenOut = g.Sum(x => (long)(x.TokenOut ?? 0))
                })
                .ToListAsync(cancellationToken);

            await DbContext.Set<Mon_AiUsageDaily>().Where(d => d.Day == dal).ExecuteDeleteAsync(cancellationToken);
            if (righe.Count > 0)
            {
                DbContext.Set<Mon_AiUsageDaily>().AddRange(righe);
                await DbContext.SaveChangesAsync(cancellationToken);
            }
            return righe.Count;
        }

        /// <summary>giorni con chiamate ma senza aggregato (prima di oggi)</summary>
        public async Task<List<DateTime>> DaysToAggregateAsync(DateTime before, CancellationToken cancellationToken = default)
        {
            var conEventi = await DbContext.Set<Mon_AiCallEvent>().AsNoTracking()
                .Where(e => e.Data < before)
                .Select(e => e.Data.Date).Distinct().ToListAsync(cancellationToken);
            var aggregati = await DbContext.Set<Mon_AiUsageDaily>().AsNoTracking()
                .Select(d => d.Day).Distinct().ToListAsync(cancellationToken);
            return conEventi.Except(aggregati).OrderBy(d => d).ToList();
        }
    }

    public interface IMonAiUsageDailyRepository : IMonitorRepositoryBase<Mon_AiUsageDaily>
    {
        Task<int> AggregateDayAsync(DateTime day, CancellationToken cancellationToken = default);
        Task<List<DateTime>> DaysToAggregateAsync(DateTime before, CancellationToken cancellationToken = default);
    }
}
