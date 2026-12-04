using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Monitoring;
using nvxapp.server.service.Helpers;
using Serilog;

namespace nvxapp.server.Utility
{
    /*
     Manutenzione del monitoraggio (ANALISI_INFRASTRUCTURE_MONITORAGGIO.md, decisioni D5 e D6). Ogni ora:
        - aggregato giornaliero (Mon_UsageDaily) dei giorni passati che non ce l'hanno, e di ieri ogni volta
          (gli eventi dei telefoni senza rete possono arrivare in ritardo)
        - una volta al giorno: cancellazione a scadenza (Monitoring:Retention:*, in giorni)
     Ogni esecuzione finisce nello storico dei job (scheda "Sistema e job").
     Sta nel progetto server (non nel service) perche' lo scanner dei servizi registra tutto come Scoped.
    */
    public class MonitorMaintenanceService : BackgroundService
    {
        private static readonly TimeSpan Intervallo = TimeSpan.FromHours(1);
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private DateTime _ultimaPulizia = DateTime.MinValue;

        public MonitorMaintenanceService(IServiceScopeFactory scopeFactory, IConfiguration configuration)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!MonitorQueue.Enabled)
                return;

            // si lascia finire l'avvio (migration degli schemi)
            try { await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken); } catch (OperationCanceledException) { return; }

            using var timer = new PeriodicTimer(Intervallo);
            do
            {
                await AggregaAsync(stoppingToken);
                if (DateTime.Today > _ultimaPulizia.Date)
                    await PulisciAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }

        private async Task AggregaAsync(CancellationToken ct)
        {
            var inizio = DateTime.Now;
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var daily = scope.ServiceProvider.GetRequiredService<IMonUsageDailyRepository>();
                var giorni = await daily.DaysToAggregateAsync(DateTime.Today, ct);
                var ieri = DateTime.Today.AddDays(-1);
                if (!giorni.Contains(ieri)) giorni.Add(ieri);

                int righe = 0;
                foreach (var giorno in giorni.OrderBy(g => g))
                    righe += await daily.AggregateDayAsync(giorno, ct);

                // chiamate AI: stesso schema (giorni passati senza aggregato e ieri)
                var dailyAi = scope.ServiceProvider.GetRequiredService<IMonAiUsageDailyRepository>();
                var giorniAi = await dailyAi.DaysToAggregateAsync(DateTime.Today, ct);
                if (!giorniAi.Contains(ieri)) giorniAi.Add(ieri);
                foreach (var giorno in giorniAi.OrderBy(g => g))
                    righe += await dailyAi.AggregateDayAsync(giorno, ct);
                MonitorQueue.Job("MonitorAggregate", inizio, true, righe);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Log.Error(ex, "Monitoraggio: aggregato giornaliero non riuscito");
                MonitorQueue.Job("MonitorAggregate", inizio, false, null, ex.Message);
            }
        }

        private async Task PulisciAsync(CancellationToken ct)
        {
            var inizio = DateTime.Now;
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var sp = scope.ServiceProvider;
                DateTime Limite(string chiave) =>
                    DateTime.Today.AddDays(-MonitorRetention.Days(_configuration, chiave, MonitorRetention.Defaults.First(d => d.Key == chiave).Days));

                var limiteUso = Limite("Usage");
                var limiteAccessi = Limite("Access");
                var limiteAssistente = Limite("Assistant");
                var limiteErrori = Limite("Errors");
                var limiteApi = Limite("Api");
                var limiteJob = Limite("Jobs");
                var limiteAudit = Limite("Audit");
                var limiteDaily = Limite("Daily");
                var limiteAi = Limite("AiCalls");

                int n = 0;
                n += await sp.GetRequiredService<IMonUsageEventRepository>().DeleteWhereAsync(e => e.Data < limiteUso, ct);
                n += await sp.GetRequiredService<IMonAccessEventRepository>().DeleteWhereAsync(e => e.Data < limiteAccessi, ct);
                n += await sp.GetRequiredService<IMonAssistantEventRepository>().DeleteWhereAsync(e => e.Data < limiteAssistente, ct);
                n += await sp.GetRequiredService<IMonErrorGroupRepository>().DeleteWhereAsync(e => e.LastSeen < limiteErrori, ct);
                n += await sp.GetRequiredService<IMonApiStatRepository>().DeleteWhereAsync(e => e.Hour < limiteApi, ct);
                n += await sp.GetRequiredService<IMonJobRunRepository>().DeleteWhereAsync(e => e.Start < limiteJob, ct);
                n += await sp.GetRequiredService<IMonAuditEventRepository>().DeleteWhereAsync(e => e.Data < limiteAudit, ct);
                n += await sp.GetRequiredService<IMonUsageDailyRepository>().DeleteWhereAsync(e => e.Day < limiteDaily, ct);
                n += await sp.GetRequiredService<IMonAiCallEventRepository>().DeleteWhereAsync(e => e.Data < limiteAi, ct);
                n += await sp.GetRequiredService<IMonAiUsageDailyRepository>().DeleteWhereAsync(e => e.Day < limiteDaily, ct);

                _ultimaPulizia = DateTime.Now;
                if (n > 0)
                    Log.Information("Monitoraggio: cancellate {Count} righe scadute", n);
                MonitorQueue.Job("MonitorCleanup", inizio, true, n);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Log.Error(ex, "Monitoraggio: pulizia a scadenza non riuscita");
                MonitorQueue.Job("MonitorCleanup", inizio, false, null, ex.Message);
            }
        }
    }
}
