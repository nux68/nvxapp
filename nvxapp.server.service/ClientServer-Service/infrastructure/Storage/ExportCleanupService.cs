using Microsoft.EntityFrameworkCore;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.License;
using nvxapp.server.service.Helpers;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.Storage
{
    public class ExportCleanupResult
    {
        public int Examined { get; set; }
        /// <summary>file cancellati perche' piu' vecchi dei giorni del piano dell'azienda di chi li ha lanciati</summary>
        public int DeletedByPlan { get; set; }
        /// <summary>file cancellati con la conservazione tecnica (utente senza azienda, centro, studio, SuperUser, file senza registrazione, licenze spente)</summary>
        public int DeletedByFallback { get; set; }
        public int KeptByPlan { get; set; }
    }

    /*
     Pulizia automatica dei file degli export generati (BETA48, ANALISI_INFRASTRUCTURE_LICENZE.md §5.5), chiamata ogni notte da JobFileCleanupService.
     Ogni file dei job (cartella NVXSystem.ExportFolder) porta, nel suo .meta, l'utente che ha lanciato il job: si risale alla sua azienda e si cancella
     il file quando e' piu' vecchio dei GIORNI DI CONSERVAZIONE DEL PIANO dell'azienda (ILicenseGuard.ExportRetentionDaysAsync: Free 7, parametrici).
     Piano senza limite di giorni (valore vuoto scelto dal SuperUser): i file di quell'azienda non si cancellano in automatico.
     Senza azienda (utente di centro, studio, SuperUser anche in impersonificazione, file senza registrazione) o con le licenze spente vale la
     conservazione tecnica (Export:RetentionHours, 24 ore): nessun file resta per sempre se non per scelta esplicita del piano.
     Un file in uso (download in corso) resta e si riprova la notte dopo.
    */
    public class ExportCleanupService : IExportCleanupService
    {
        private readonly IUserCompanyRepository _userCompanyRepository;
        private readonly ILicenseGuard _licenseGuard;

        public ExportCleanupService(IUserCompanyRepository userCompanyRepository, ILicenseGuard licenseGuard)
        {
            _userCompanyRepository = userCompanyRepository;
            _licenseGuard = licenseGuard;
        }

        public async Task<ExportCleanupResult> CleanAsync(TimeSpan fallbackRetention, CancellationToken cancellationToken = default)
        {
            var risultato = new ExportCleanupResult();
            var adesso = DateTime.UtcNow;
            bool licenzeAttive = await _licenseGuard.EnabledAsync();
            // giorni per utente (una sola lettura per utente): null = nessuna azienda o licenze spente -> conservazione tecnica; -1 = mai
            var perUtente = new Dictionary<string, int?>();

            foreach (var file in NVXSystem.ElencoFileJob())
            {
                cancellationToken.ThrowIfCancellationRequested();
                risultato.Examined++;
                var eta = adesso - file.LastWriteUtc;

                int? giorni = null;
                if (licenzeAttive && !string.IsNullOrEmpty(file.Owner))
                {
                    if (!perUtente.TryGetValue(file.Owner, out giorni))
                    {
                        var idCompany = await _userCompanyRepository.FindAll(x => x.IdAspNetUsers == file.Owner && !x.Disabled)
                                                                    .OrderBy(x => x.Id).Select(x => (int?)x.IdCompany).FirstOrDefaultAsync(cancellationToken);
                        giorni = idCompany == null ? null : (await _licenseGuard.ExportRetentionDaysAsync(idCompany.Value)) ?? -1;
                        perUtente[file.Owner] = giorni;
                    }
                }

                if (giorni == -1)
                {
                    risultato.KeptByPlan++;
                    continue;
                }
                bool perPiano = giorni != null;
                var conservazione = perPiano ? TimeSpan.FromDays(giorni!.Value) : fallbackRetention;
                if (eta < conservazione)
                    continue;
                if (NVXSystem.EliminaFileJob(file.FileName))
                {
                    if (perPiano)
                        risultato.DeletedByPlan++;
                    else
                        risultato.DeletedByFallback++;
                }
            }

            // registrazioni rimaste senza file
            risultato.DeletedByFallback += NVXSystem.PulisciMetaOrfani(fallbackRetention);
            return risultato;
        }
    }

    public interface IExportCleanupService
    {
        /// <summary>cancella i file degli export oltre i giorni del piano dell'azienda (o la conservazione tecnica per gli altri)</summary>
        Task<ExportCleanupResult> CleanAsync(TimeSpan fallbackRetention, CancellationToken cancellationToken = default);
    }
}
