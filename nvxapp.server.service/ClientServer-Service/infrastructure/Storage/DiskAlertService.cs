using Microsoft.AspNetCore.Identity;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Localization;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Notification;
using Serilog;
using BaseConfigurationEntity = nvxapp.server.data.Entities.Public.BaseConfiguration;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.Storage
{
    public class DiskAlertResult
    {
        /// <summary>percentuale occupata del volume piu' pieno; null = non misurabile</summary>
        public double? UsedPercent { get; set; }
        public int ThresholdPercent { get; set; }
        /// <summary>true = in questo controllo e' stato mandato l'avviso</summary>
        public bool Notified { get; set; }
    }

    /*
     Avviso al gestore con il disco quasi pieno (BETA53, ANALISI_INFRASTRUCTURE_LICENZE.md §5.5), chiamato dal job periodico DiskSpaceMonitorService.
     Misura il volume piu' occupato tra i file degli applicativi e gli export (IDiskSpaceMonitor); se supera la soglia di BaseConfiguration
     (DiskAlertThresholdPercent, predefinita 80) manda UNA notifica nell'app a tutti i SuperUser e ricorda il superamento in BaseConfiguration.DiskAlertActive:
     finche' resta sopra non ne manda altre. L'avviso si riarma quando il disco scende sotto la soglia di almeno HysteresisPoints punti
     (evita ripetizioni se la percentuale oscilla attorno alla soglia). Non manda email: la notifica e' solo nell'app.
    */
    public class DiskAlertService : IDiskAlertService
    {
        /// <summary>punti sotto la soglia da raggiungere prima di poter avvisare di nuovo</summary>
        public const int HysteresisPoints = 2;

        private readonly IBaseConfigurationRepository _baseConfigurationRepository;
        private readonly IDiskSpaceMonitor _diskSpaceMonitor;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly INotificationSender _notificationSender;

        public DiskAlertService(IBaseConfigurationRepository baseConfigurationRepository,
                                IDiskSpaceMonitor diskSpaceMonitor,
                                UserManager<ApplicationUser> userManager,
                                INotificationSender notificationSender)
        {
            _baseConfigurationRepository = baseConfigurationRepository;
            _diskSpaceMonitor = diskSpaceMonitor;
            _userManager = userManager;
            _notificationSender = notificationSender;
        }

        public async Task<DiskAlertResult> CheckAsync()
        {
            var config = await _baseConfigurationRepository.GetAsync();
            int soglia = config?.DiskAlertThresholdPercent is int s && s >= BaseConfigurationEntity.DiskAlertThresholdMin && s <= BaseConfigurationEntity.DiskAlertThresholdMax
                         ? s : BaseConfigurationEntity.DiskAlertThresholdDefault;
            bool avvisato = config?.DiskAlertActive ?? false;
            var risultato = new DiskAlertResult { ThresholdPercent = soglia };

            var volume = _diskSpaceMonitor.Worst();
            if (volume == null)
                return risultato;
            double usato = volume.UsedPercent;
            risultato.UsedPercent = usato;

            if (usato >= soglia)
            {
                if (avvisato)
                    return risultato;
                var destinatari = (await _userManager.GetUsersInRoleAsync("SuperUser")).Select(x => x.Id).ToList();
                int inviate = await _notificationSender.SendAsync(new NotificationMessage
                {
                    UserIds = destinatari,
                    Categoria = NotificationCategory.Generale.Code,
                    Titolo = InfrastructureMessages.Get("DiskAlertTitle"),
                    Messaggio = InfrastructureMessages.Get("DiskAlertText", Math.Round(usato), soglia, Math.Round(volume.FreeBytes / 1024.0 / 1024.0 / 1024.0, 1)),
                    Url = "/superuser"
                });
                Log.Warning("Disco occupato al {Used}% (soglia {Threshold}%): avviso mandato a {Count} SuperUser", Math.Round(usato), soglia, inviate);
                // il superamento si ricorda solo se qualcuno e' stato avvisato: senza SuperUser si riprova al controllo successivo
                if (inviate > 0)
                {
                    await _baseConfigurationRepository.SetDiskAlertActiveAsync(true);
                    risultato.Notified = true;
                }
            }
            else if (avvisato && usato < soglia - HysteresisPoints)
            {
                await _baseConfigurationRepository.SetDiskAlertActiveAsync(false);
                Log.Information("Disco tornato al {Used}% (soglia {Threshold}%): avviso riarmato", Math.Round(usato), soglia);
            }
            return risultato;
        }
    }

    public interface IDiskAlertService
    {
        /// <summary>misura il disco e, al primo superamento della soglia, avvisa i SuperUser nell'app</summary>
        Task<DiskAlertResult> CheckAsync();
    }
}
