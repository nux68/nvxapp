using nvxapp.server.service.ClientServer_Service.Infrastructure.Storage;
using nvxapp.server.service.Helpers;
using Serilog;

namespace nvxapp.server.Utility
{
    /*
     Pulizia automatica dei file dei job (export, cartellini, report) nella cartella NVXSystem.ExportFolder (BETA48,
     ANALISI_INFRASTRUCTURE_LICENZE.md §5.5): contengono dati dei dipendenti e prima restavano per sempre.
     Una volta al giorno dopo le 4 di notte (e al primo giro dopo l'avvio), come le altre manutenzioni notturne:
        - i file di un'azienda si cancellano dopo i GIORNI DI CONSERVAZIONE DEL SUO PIANO (Free 7, parametrici: IExportCleanupService)
        - gli altri (utenti senza azienda, file senza registrazione, licenze spente) dopo Export:RetentionHours ore (default 24)
     Prima girava ogni ora con la sola conservazione di Export:RetentionHours per tutti. Sta nel progetto server (non nel service) perche'
     lo scanner dei servizi registra tutte le classi come Scoped, che per un hosted service non va bene.
    */
    public class JobFileCleanupService : BackgroundService
    {
        private static readonly TimeSpan Intervallo = TimeSpan.FromMinutes(30);
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly TimeSpan _retention;
        private DateTime? _ultimoGiorno;

        public JobFileCleanupService(IConfiguration configuration, IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
            var ore = int.TryParse(configuration["Export:RetentionHours"], out var n) && n > 0 ? n : 24;
            _retention = TimeSpan.FromHours(ore);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // si lascia finire l'avvio (migration degli schemi)
            try { await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken); } catch (OperationCanceledException) { return; }

            using var timer = new PeriodicTimer(Intervallo);
            do
            {
                var adesso = DateTime.Now;
                bool primoGiro = _ultimoGiorno == null;
                if (primoGiro || (_ultimoGiorno < adesso.Date && adesso.Hour >= 4))
                {
                    var inizioJob = DateTime.Now;
                    try
                    {
                        using var scope = _scopeFactory.CreateScope();
                        var risultato = await scope.ServiceProvider.GetRequiredService<IExportCleanupService>().CleanAsync(_retention, stoppingToken);
                        Log.Information("Pulizia file dei job: {Examined} file esaminati, {Plan} cancellati per il piano dell'azienda, {Fallback} con la conservazione tecnica di {Hours} ore, {Kept} conservati (piano senza limite)",
                                        risultato.Examined, risultato.DeletedByPlan, risultato.DeletedByFallback, _retention.TotalHours, risultato.KeptByPlan);
                        _ultimoGiorno = adesso.Date;
                        MonitorQueue.Job("JobFileCleanup", inizioJob, true, risultato.DeletedByPlan + risultato.DeletedByFallback);
                    }
                    catch (OperationCanceledException) { return; }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "Pulizia file dei job non riuscita");
                        MonitorQueue.Job("JobFileCleanup", inizioJob, false, null, ex.Message);
                        _ultimoGiorno ??= DateTime.MinValue;
                    }
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
