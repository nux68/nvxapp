using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Infrastructure;
using nvxapp.server.data.Repositories.Public;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.License
{
    /*
     Impostazioni delle licenze (ANALISI_INFRASTRUCTURE_LICENZE.md §5.1, §8.1.1), nella tabella AppSetting:
        - Attive        : false = ILicenseGuard risponde in modo neutro (come Pro, utenti illimitati), nessuno viene bloccato
        - MaxUtenti*    : utenti predefiniti dei piani dei nuovi listini (Presenze; null = illimitati)
        - MaxClienti*   : clienti predefiniti (CRM), MaxSpazioMB*: spazio predefinito in MB (Documentale)
        - MaxDomandeAI* : domande alla chat AI al mese per azienda (null = illimitate); EmailNotifiche*: le notifiche partono anche via email (§5.2)
        - MaxTokenRisposta*: lunghezza massima delle risposte AI in token (null = predefinito del fornitore)
        - MaxFileMB*    : dimensione massima di un file in MB, MaxVersioni*: versioni massime per documento (Documentale; null = illimitati)
        - MaxSedi*, MaxReparti*, MaxDipendentiSenzaAccesso*: sedi, reparti e dipendenti senza utente collegato dell'azienda (null = illimitati);
          GiorniExport*: giorni dopo i quali si cancellano i file degli export generati (null = mai) (§5.2)
        - GraceGiorni   : giorni dopo la scadenza in cui la licenza vale ancora
        - AvvisoGiorni  : giorni prima della scadenza in cui parte l'avviso
     Letti una volta per richiesta (servizio Scoped).
    */
    public class LicenseSettings
    {
        public bool Attive { get; set; }
        public int? MaxUtentiFree { get; set; } = LicenseDefaults.MaxUtenti(LivelloLicenza.Free);
        public int? MaxUtentiStandard { get; set; } = LicenseDefaults.MaxUtenti(LivelloLicenza.Standard);
        public int? MaxUtentiPro { get; set; } = LicenseDefaults.MaxUtenti(LivelloLicenza.Pro);
        public int? MaxClientiFree { get; set; } = LicenseDefaults.MaxClienti(LivelloLicenza.Free);
        public int? MaxClientiStandard { get; set; } = LicenseDefaults.MaxClienti(LivelloLicenza.Standard);
        public int? MaxClientiPro { get; set; } = LicenseDefaults.MaxClienti(LivelloLicenza.Pro);
        public int? MaxSpazioMBFree { get; set; } = LicenseDefaults.MaxSpazioMB(LivelloLicenza.Free);
        public int? MaxSpazioMBStandard { get; set; } = LicenseDefaults.MaxSpazioMB(LivelloLicenza.Standard);
        public int? MaxSpazioMBPro { get; set; } = LicenseDefaults.MaxSpazioMB(LivelloLicenza.Pro);
        public int? MaxDomandeAIFree { get; set; } = LicenseDefaults.MaxDomandeAIMese(LivelloLicenza.Free);
        public int? MaxDomandeAIStandard { get; set; } = LicenseDefaults.MaxDomandeAIMese(LivelloLicenza.Standard);
        public int? MaxDomandeAIPro { get; set; } = LicenseDefaults.MaxDomandeAIMese(LivelloLicenza.Pro);
        public bool EmailNotificheFree { get; set; } = LicenseDefaults.EmailNotifiche(LivelloLicenza.Free);
        public bool EmailNotificheStandard { get; set; } = LicenseDefaults.EmailNotifiche(LivelloLicenza.Standard);
        public bool EmailNotifichePro { get; set; } = LicenseDefaults.EmailNotifiche(LivelloLicenza.Pro);
        public int? MaxFileMBFree { get; set; } = LicenseDefaults.MaxFileMB(LivelloLicenza.Free);
        public int? MaxFileMBStandard { get; set; } = LicenseDefaults.MaxFileMB(LivelloLicenza.Standard);
        public int? MaxFileMBPro { get; set; } = LicenseDefaults.MaxFileMB(LivelloLicenza.Pro);
        public int? MaxVersioniFree { get; set; } = LicenseDefaults.MaxVersioni(LivelloLicenza.Free);
        public int? MaxVersioniStandard { get; set; } = LicenseDefaults.MaxVersioni(LivelloLicenza.Standard);
        public int? MaxVersioniPro { get; set; } = LicenseDefaults.MaxVersioni(LivelloLicenza.Pro);
        public int? MaxTokenRispostaFree { get; set; } = LicenseDefaults.MaxTokenRisposta(LivelloLicenza.Free);
        public int? MaxTokenRispostaStandard { get; set; } = LicenseDefaults.MaxTokenRisposta(LivelloLicenza.Standard);
        public int? MaxTokenRispostaPro { get; set; } = LicenseDefaults.MaxTokenRisposta(LivelloLicenza.Pro);
        public int? MaxSediFree { get; set; } = LicenseDefaults.MaxSedi(LivelloLicenza.Free);
        public int? MaxSediStandard { get; set; } = LicenseDefaults.MaxSedi(LivelloLicenza.Standard);
        public int? MaxSediPro { get; set; } = LicenseDefaults.MaxSedi(LivelloLicenza.Pro);
        public int? MaxRepartiFree { get; set; } = LicenseDefaults.MaxReparti(LivelloLicenza.Free);
        public int? MaxRepartiStandard { get; set; } = LicenseDefaults.MaxReparti(LivelloLicenza.Standard);
        public int? MaxRepartiPro { get; set; } = LicenseDefaults.MaxReparti(LivelloLicenza.Pro);
        public int? MaxDipendentiSenzaAccessoFree { get; set; } = LicenseDefaults.MaxDipendentiSenzaAccesso(LivelloLicenza.Free);
        public int? MaxDipendentiSenzaAccessoStandard { get; set; } = LicenseDefaults.MaxDipendentiSenzaAccesso(LivelloLicenza.Standard);
        public int? MaxDipendentiSenzaAccessoPro { get; set; } = LicenseDefaults.MaxDipendentiSenzaAccesso(LivelloLicenza.Pro);
        public int? GiorniExportFree { get; set; } = LicenseDefaults.GiorniExport(LivelloLicenza.Free);
        public int? GiorniExportStandard { get; set; } = LicenseDefaults.GiorniExport(LivelloLicenza.Standard);
        public int? GiorniExportPro { get; set; } = LicenseDefaults.GiorniExport(LivelloLicenza.Pro);
        public int GraceGiorni { get; set; } = 7;
        public int AvvisoGiorni { get; set; } = 10;

        public int? MaxUtenti(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => MaxUtentiFree,
            LivelloLicenza.Standard => MaxUtentiStandard,
            _ => MaxUtentiPro
        };

        public int? MaxClienti(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => MaxClientiFree,
            LivelloLicenza.Standard => MaxClientiStandard,
            _ => MaxClientiPro
        };

        public int? MaxSpazioMB(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => MaxSpazioMBFree,
            LivelloLicenza.Standard => MaxSpazioMBStandard,
            _ => MaxSpazioMBPro
        };

        public int? MaxDomandeAI(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => MaxDomandeAIFree,
            LivelloLicenza.Standard => MaxDomandeAIStandard,
            _ => MaxDomandeAIPro
        };

        public bool EmailNotifiche(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => EmailNotificheFree,
            LivelloLicenza.Standard => EmailNotificheStandard,
            _ => EmailNotifichePro
        };

        public int? MaxFileMB(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => MaxFileMBFree,
            LivelloLicenza.Standard => MaxFileMBStandard,
            _ => MaxFileMBPro
        };

        public int? MaxTokenRisposta(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => MaxTokenRispostaFree,
            LivelloLicenza.Standard => MaxTokenRispostaStandard,
            _ => MaxTokenRispostaPro
        };

        public int? MaxVersioni(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => MaxVersioniFree,
            LivelloLicenza.Standard => MaxVersioniStandard,
            _ => MaxVersioniPro
        };

        public int? MaxSedi(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => MaxSediFree,
            LivelloLicenza.Standard => MaxSediStandard,
            _ => MaxSediPro
        };

        public int? MaxReparti(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => MaxRepartiFree,
            LivelloLicenza.Standard => MaxRepartiStandard,
            _ => MaxRepartiPro
        };

        public int? MaxDipendentiSenzaAccesso(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => MaxDipendentiSenzaAccessoFree,
            LivelloLicenza.Standard => MaxDipendentiSenzaAccessoStandard,
            _ => MaxDipendentiSenzaAccessoPro
        };

        public int? GiorniExport(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => GiorniExportFree,
            LivelloLicenza.Standard => GiorniExportStandard,
            _ => GiorniExportPro
        };
    }

    public interface ILicenseSettingsProvider
    {
        Task<LicenseSettings> GetAsync();
        Task SaveAsync(LicenseSettings settings);
    }

    public class LicenseSettingsProvider : ILicenseSettingsProvider
    {
        private readonly IAppSettingRepository _appSettingRepository;
        private LicenseSettings? _cache;

        public LicenseSettingsProvider(IAppSettingRepository appSettingRepository)
        {
            _appSettingRepository = appSettingRepository;
        }

        public async Task<LicenseSettings> GetAsync()
        {
            if (_cache != null)
                return _cache;

            async Task<int?> Utenti(string key, int? def)
            {
                var v = await _appSettingRepository.GetValueAsync(key);
                if (v == null)
                    return def;
                return int.TryParse(v, out var n) && n > 0 ? n : null; // vuoto = illimitati
            }
            async Task<bool> Flag(string key, bool def)
            {
                var v = await _appSettingRepository.GetValueAsync(key);
                return v == null ? def : string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
            }
            async Task<int> Giorni(string key, int def)
            {
                var v = await _appSettingRepository.GetValueAsync(key);
                return int.TryParse(v, out var n) && n >= 0 ? n : def;
            }

            _cache = new LicenseSettings
            {
                Attive = string.Equals(await _appSettingRepository.GetValueAsync(PublicDbContext.Key_LicenzeAttive), "true", StringComparison.OrdinalIgnoreCase),
                MaxUtentiFree = await Utenti(PublicDbContext.Key_LicenzeMaxUtentiFree, LicenseDefaults.MaxUtenti(LivelloLicenza.Free)),
                MaxUtentiStandard = await Utenti(PublicDbContext.Key_LicenzeMaxUtentiStandard, LicenseDefaults.MaxUtenti(LivelloLicenza.Standard)),
                MaxUtentiPro = await Utenti(PublicDbContext.Key_LicenzeMaxUtentiPro, LicenseDefaults.MaxUtenti(LivelloLicenza.Pro)),
                MaxClientiFree = await Utenti(PublicDbContext.Key_LicenzeMaxClientiFree, LicenseDefaults.MaxClienti(LivelloLicenza.Free)),
                MaxClientiStandard = await Utenti(PublicDbContext.Key_LicenzeMaxClientiStandard, LicenseDefaults.MaxClienti(LivelloLicenza.Standard)),
                MaxClientiPro = await Utenti(PublicDbContext.Key_LicenzeMaxClientiPro, LicenseDefaults.MaxClienti(LivelloLicenza.Pro)),
                MaxSpazioMBFree = await Utenti(PublicDbContext.Key_LicenzeMaxSpazioMBFree, LicenseDefaults.MaxSpazioMB(LivelloLicenza.Free)),
                MaxSpazioMBStandard = await Utenti(PublicDbContext.Key_LicenzeMaxSpazioMBStandard, LicenseDefaults.MaxSpazioMB(LivelloLicenza.Standard)),
                MaxSpazioMBPro = await Utenti(PublicDbContext.Key_LicenzeMaxSpazioMBPro, LicenseDefaults.MaxSpazioMB(LivelloLicenza.Pro)),
                MaxDomandeAIFree = await Utenti(PublicDbContext.Key_LicenzeMaxDomandeAIFree, LicenseDefaults.MaxDomandeAIMese(LivelloLicenza.Free)),
                MaxDomandeAIStandard = await Utenti(PublicDbContext.Key_LicenzeMaxDomandeAIStandard, LicenseDefaults.MaxDomandeAIMese(LivelloLicenza.Standard)),
                MaxDomandeAIPro = await Utenti(PublicDbContext.Key_LicenzeMaxDomandeAIPro, LicenseDefaults.MaxDomandeAIMese(LivelloLicenza.Pro)),
                EmailNotificheFree = await Flag(PublicDbContext.Key_LicenzeEmailNotificheFree, LicenseDefaults.EmailNotifiche(LivelloLicenza.Free)),
                EmailNotificheStandard = await Flag(PublicDbContext.Key_LicenzeEmailNotificheStandard, LicenseDefaults.EmailNotifiche(LivelloLicenza.Standard)),
                EmailNotifichePro = await Flag(PublicDbContext.Key_LicenzeEmailNotifichePro, LicenseDefaults.EmailNotifiche(LivelloLicenza.Pro)),
                MaxFileMBFree = await Utenti(PublicDbContext.Key_LicenzeMaxFileMBFree, LicenseDefaults.MaxFileMB(LivelloLicenza.Free)),
                MaxFileMBStandard = await Utenti(PublicDbContext.Key_LicenzeMaxFileMBStandard, LicenseDefaults.MaxFileMB(LivelloLicenza.Standard)),
                MaxFileMBPro = await Utenti(PublicDbContext.Key_LicenzeMaxFileMBPro, LicenseDefaults.MaxFileMB(LivelloLicenza.Pro)),
                MaxVersioniFree = await Utenti(PublicDbContext.Key_LicenzeMaxVersioniFree, LicenseDefaults.MaxVersioni(LivelloLicenza.Free)),
                MaxVersioniStandard = await Utenti(PublicDbContext.Key_LicenzeMaxVersioniStandard, LicenseDefaults.MaxVersioni(LivelloLicenza.Standard)),
                MaxVersioniPro = await Utenti(PublicDbContext.Key_LicenzeMaxVersioniPro, LicenseDefaults.MaxVersioni(LivelloLicenza.Pro)),
                MaxTokenRispostaFree = await Utenti(PublicDbContext.Key_LicenzeMaxTokenRispostaFree, LicenseDefaults.MaxTokenRisposta(LivelloLicenza.Free)),
                MaxTokenRispostaStandard = await Utenti(PublicDbContext.Key_LicenzeMaxTokenRispostaStandard, LicenseDefaults.MaxTokenRisposta(LivelloLicenza.Standard)),
                MaxTokenRispostaPro = await Utenti(PublicDbContext.Key_LicenzeMaxTokenRispostaPro, LicenseDefaults.MaxTokenRisposta(LivelloLicenza.Pro)),
                MaxSediFree = await Utenti(PublicDbContext.Key_LicenzeMaxSediFree, LicenseDefaults.MaxSedi(LivelloLicenza.Free)),
                MaxSediStandard = await Utenti(PublicDbContext.Key_LicenzeMaxSediStandard, LicenseDefaults.MaxSedi(LivelloLicenza.Standard)),
                MaxSediPro = await Utenti(PublicDbContext.Key_LicenzeMaxSediPro, LicenseDefaults.MaxSedi(LivelloLicenza.Pro)),
                MaxRepartiFree = await Utenti(PublicDbContext.Key_LicenzeMaxRepartiFree, LicenseDefaults.MaxReparti(LivelloLicenza.Free)),
                MaxRepartiStandard = await Utenti(PublicDbContext.Key_LicenzeMaxRepartiStandard, LicenseDefaults.MaxReparti(LivelloLicenza.Standard)),
                MaxRepartiPro = await Utenti(PublicDbContext.Key_LicenzeMaxRepartiPro, LicenseDefaults.MaxReparti(LivelloLicenza.Pro)),
                MaxDipendentiSenzaAccessoFree = await Utenti(PublicDbContext.Key_LicenzeMaxDipendentiSenzaAccessoFree, LicenseDefaults.MaxDipendentiSenzaAccesso(LivelloLicenza.Free)),
                MaxDipendentiSenzaAccessoStandard = await Utenti(PublicDbContext.Key_LicenzeMaxDipendentiSenzaAccessoStandard, LicenseDefaults.MaxDipendentiSenzaAccesso(LivelloLicenza.Standard)),
                MaxDipendentiSenzaAccessoPro = await Utenti(PublicDbContext.Key_LicenzeMaxDipendentiSenzaAccessoPro, LicenseDefaults.MaxDipendentiSenzaAccesso(LivelloLicenza.Pro)),
                GiorniExportFree = await Utenti(PublicDbContext.Key_LicenzeGiorniExportFree, LicenseDefaults.GiorniExport(LivelloLicenza.Free)),
                GiorniExportStandard = await Utenti(PublicDbContext.Key_LicenzeGiorniExportStandard, LicenseDefaults.GiorniExport(LivelloLicenza.Standard)),
                GiorniExportPro = await Utenti(PublicDbContext.Key_LicenzeGiorniExportPro, LicenseDefaults.GiorniExport(LivelloLicenza.Pro)),
                GraceGiorni = await Giorni(PublicDbContext.Key_LicenzeGraceGiorni, 7),
                AvvisoGiorni = await Giorni(PublicDbContext.Key_LicenzeAvvisoGiorni, 10)
            };
            return _cache;
        }

        public async Task SaveAsync(LicenseSettings settings)
        {
            static string Utenti(int? n) => n.HasValue && n > 0 ? n.Value.ToString() : string.Empty;

            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeAttive, settings.Attive ? "true" : "false");
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxUtentiFree, Utenti(settings.MaxUtentiFree));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxUtentiStandard, Utenti(settings.MaxUtentiStandard));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxUtentiPro, Utenti(settings.MaxUtentiPro));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxClientiFree, Utenti(settings.MaxClientiFree));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxClientiStandard, Utenti(settings.MaxClientiStandard));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxClientiPro, Utenti(settings.MaxClientiPro));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxSpazioMBFree, Utenti(settings.MaxSpazioMBFree));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxSpazioMBStandard, Utenti(settings.MaxSpazioMBStandard));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxSpazioMBPro, Utenti(settings.MaxSpazioMBPro));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxDomandeAIFree, Utenti(settings.MaxDomandeAIFree));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxDomandeAIStandard, Utenti(settings.MaxDomandeAIStandard));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxDomandeAIPro, Utenti(settings.MaxDomandeAIPro));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeEmailNotificheFree, settings.EmailNotificheFree ? "true" : "false");
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeEmailNotificheStandard, settings.EmailNotificheStandard ? "true" : "false");
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeEmailNotifichePro, settings.EmailNotifichePro ? "true" : "false");
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxFileMBFree, Utenti(settings.MaxFileMBFree));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxFileMBStandard, Utenti(settings.MaxFileMBStandard));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxFileMBPro, Utenti(settings.MaxFileMBPro));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxVersioniFree, Utenti(settings.MaxVersioniFree));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxVersioniStandard, Utenti(settings.MaxVersioniStandard));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxVersioniPro, Utenti(settings.MaxVersioniPro));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxTokenRispostaFree, Utenti(settings.MaxTokenRispostaFree));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxTokenRispostaStandard, Utenti(settings.MaxTokenRispostaStandard));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxTokenRispostaPro, Utenti(settings.MaxTokenRispostaPro));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxSediFree, Utenti(settings.MaxSediFree));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxSediStandard, Utenti(settings.MaxSediStandard));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxSediPro, Utenti(settings.MaxSediPro));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxRepartiFree, Utenti(settings.MaxRepartiFree));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxRepartiStandard, Utenti(settings.MaxRepartiStandard));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxRepartiPro, Utenti(settings.MaxRepartiPro));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxDipendentiSenzaAccessoFree, Utenti(settings.MaxDipendentiSenzaAccessoFree));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxDipendentiSenzaAccessoStandard, Utenti(settings.MaxDipendentiSenzaAccessoStandard));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeMaxDipendentiSenzaAccessoPro, Utenti(settings.MaxDipendentiSenzaAccessoPro));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeGiorniExportFree, Utenti(settings.GiorniExportFree));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeGiorniExportStandard, Utenti(settings.GiorniExportStandard));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeGiorniExportPro, Utenti(settings.GiorniExportPro));
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeGraceGiorni, settings.GraceGiorni.ToString());
            await _appSettingRepository.SetValueAsync(PublicDbContext.Key_LicenzeAvvisoGiorni, settings.AvvisoGiorni.ToString());
            _cache = null;
        }
    }
}
