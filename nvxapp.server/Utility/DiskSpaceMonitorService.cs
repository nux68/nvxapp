using nvxapp.server.service.ClientServer_Service.Infrastructure.Storage;
using Serilog;

namespace nvxapp.server.Utility
{
    /*
     Controllo periodico dello spazio su disco (BETA53, ANALISI_INFRASTRUCTURE_LICENZE.md §5.5): ogni 30 minuti (e al primo giro dopo l'avvio)
     misura il volume dei file e degli export e, al primo superamento della soglia (BaseConfiguration, predefinita 80%), manda una notifica
     nell'app ai SuperUser (IDiskAlertService). Sta nel progetto server (non nel service) perche' lo scanner dei servizi registra tutto come Scoped.
    */
    public class DiskSpaceMonitorService : BackgroundService
    {
        private static readonly TimeSpan Intervallo = TimeSpan.FromMinutes(30);
        private readonly IServiceScopeFactory _scopeFactory;

        public DiskSpaceMonitorService(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // si lascia finire l'avvio (migration degli schemi)
            try { await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken); } catch (OperationCanceledException) { return; }

            using var timer = new PeriodicTimer(Intervallo);
            do
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<IDiskAlertService>().CheckAsync();
                }
                catch (OperationCanceledException) { return; }
                catch (Exception ex)
                {
                    Log.Error(ex, "Controllo dello spazio su disco non riuscito");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
