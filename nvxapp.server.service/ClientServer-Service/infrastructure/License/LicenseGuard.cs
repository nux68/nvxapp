using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Entities.Tenant;
using nvxapp.server.data.Infrastructure;
using nvxapp.server.data.Infrastructure.Tenancy;
using nvxapp.server.data.Localization;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.data.Repositories.Tenant.Common;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.License
{
    /// <summary>Stato della licenza di una funzione (ANALISI_INFRASTRUCTURE_LICENZE.md §8.1).</summary>
    public enum LicenseState
    {
        NotSubscribed = 0,
        Licensed = 1,
        /// <summary>scaduta da meno dei giorni di grace: vale ancora, si avvisa</summary>
        Grace = 2,
        Expired = 3,
    }

    public enum FonteCopertura
    {
        Nessuna = 0,
        Propria = 1,
        Studio = 2,
    }

    /// <summary>Copertura risolta di una funzione per un'azienda o uno studio.</summary>
    public class LicenseCoverage
    {
        public AmbitoLicenza Ambito { get; set; }
        public LicenseState Stato { get; set; }
        /// <summary>livello effettivo (il piu' alto tra le coperture valide); null = nessuna licenza valida</summary>
        public LivelloLicenza? Livello { get; set; }
        /// <summary>limiti della copertura effettiva (null = illimitati): utenti (Presenze), clienti (CRM), spazio in MB (Documentale)</summary>
        public int? MaxUtenti { get; set; }
        public int? MaxClienti { get; set; }
        public int? MaxSpazioMB { get; set; }
        /// <summary>limiti del Documentale (§5.2): dimensione massima di un file in MB e versioni massime per documento (null = illimitati)</summary>
        public int? MaxFileMB { get; set; }
        public int? MaxVersioni { get; set; }
        public FonteCopertura Fonte { get; set; }
        public DateTime? DataScadenza { get; set; }
        public int? IdAbbonamento { get; set; }
        public string? DescrizionePiano { get; set; }
        public string? Studio { get; set; }
        /// <summary>true = sistema licenze non attivo, risposta neutra</summary>
        public bool Neutra { get; set; }
        /// <summary>true = la copertura effettiva e' una licenza con la forzatura Pro del SuperUser (§5.4): Livello e limiti sono quelli del Pro</summary>
        public bool Forzata { get; set; }
        /// <summary>piano reale della licenza che copre (diverso da Livello solo se Forzata)</summary>
        public LivelloLicenza? LivelloReale { get; set; }
    }

    /// <summary>
    /// Livello e limiti effettivi di un abbonamento (§5.4): quelli della fotografia del piano, oppure del Pro delle impostazioni se forzato.
    /// </summary>
    public class AbbonamentoEffettivo
    {
        public LivelloLicenza Livello { get; set; }
        public LivelloLicenza LivelloReale { get; set; }
        public bool Forzata { get; set; }
        public int? MaxUtenti { get; set; }
        public int? MaxClienti { get; set; }
        public int? MaxSpazioMB { get; set; }
        public int? MaxFileMB { get; set; }
        public int? MaxVersioni { get; set; }
        public int? MaxDomandeAIMese { get; set; }
        public bool EmailNotifiche { get; set; }
        public int? MaxTokenRisposta { get; set; }
        public int? MaxSedi { get; set; }
        public int? MaxReparti { get; set; }
        public int? MaxDipendentiSenzaAccesso { get; set; }
        public int? GiorniExport { get; set; }
    }

    /// <summary>
    /// Limiti dell'azienda non legati a una funzione (ANALISI_INFRASTRUCTURE_LICENZE.md §5.2): vale il piano di livello piu' alto
    /// tra tutte le coperture valide dell'azienda (propria, studio con DisponibileSuCompany, cumulativa).
    /// </summary>
    public class LicenseCompanyLimits
    {
        /// <summary>livello del piano che vale; null = nessuna copertura valida (valgono i valori del piano Free delle impostazioni) o sistema non attivo</summary>
        public LivelloLicenza? Livello { get; set; }
        /// <summary>true = vale una licenza forzata a Pro dal SuperUser (§5.4)</summary>
        public bool Forzata { get; set; }
        /// <summary>domande alla chat AI al mese (null = illimitate)</summary>
        public int? MaxDomandeAIMese { get; set; }
        /// <summary>le notifiche partono anche via email</summary>
        public bool EmailNotifiche { get; set; } = true;
        /// <summary>lunghezza massima delle risposte AI in token per ogni chiamata al fornitore (null = predefinito del fornitore)</summary>
        public int? MaxTokenRisposta { get; set; }
        /// <summary>sedi, reparti e dipendenti senza utente collegato ammessi per l'azienda (null = illimitati)</summary>
        public int? MaxSedi { get; set; }
        public int? MaxReparti { get; set; }
        public int? MaxDipendentiSenzaAccesso { get; set; }
        /// <summary>dopo quanti giorni si cancellano i file degli export generati (null = non si cancellano in automatico)</summary>
        public int? GiorniExport { get; set; }
        /// <summary>true = sistema licenze non attivo: nessun limite, email consentite</summary>
        public bool Neutra { get; set; }
    }

    /// <summary>Quota dello spazio data dalla licenza del Documentale (ANALISI_INFRASTRUCTURE_LICENZE.md §5.1).</summary>
    public class LicenseStorageQuota
    {
        public long QuotaBytes { get; set; }
        public string Descrizione { get; set; } = string.Empty;
    }

    /*
     Punto di verita' delle licenze (ANALISI_INFRASTRUCTURE_LICENZE.md §8.1, §8.1.1, §8.1.2, §5.1).
     Copertura di una funzione per un'azienda (§4.3):
        1. abbonamento proprio dell'azienda valido (anche Cumulativo)
        2. abbonamento dello studio valido, con DisponibileSuCompany (anche Cumulativo)
        3. se valgono piu' coperture vince il Livello piu' alto (a parita', il limite piu' alto della funzione)
     Un abbonamento e' valido se Attivo e oggi <= DataScadenza + giorni di grace (dopo la scadenza: stato Grace).
     Limiti per funzione (§5.1), ognuno vale solo se l'azienda e' coperta per quella funzione:
        - Presenze    -> utenti attivi (creazione e riabilitazione degli utenti)
        - CRM         -> clienti attivi (Az_Cliente attivi di tipo Cliente o Entrambi)
        - Documentale -> spazio dei file (la quota della licenza sostituisce il pacchetto di spazio)
     Limiti dell'azienda non legati a una funzione (§5.2), valgono quelli del piano di livello piu' alto tra le coperture (come domande AI ed email):
        - sedi, reparti, dipendenti senza accesso: EnsureCanAdd...Async da chiamare PRIMA di creare una sede, un reparto o un dipendente senza utente
          collegato; il superamento (downgrade) non cancella niente, blocca solo le nuove creazioni
        - giorni di conservazione degli export: ExportRetentionDaysAsync (lo usa il job notturno che pulisce i file degli export)
     Forzatura Pro (§5.4): un abbonamento con ForzaturaPro vale come Pro (livello e limiti del Pro delle impostazioni) finche' e' valido;
     la risolve solo LicenseGuard.Effettivo, usato da ogni copertura e da CompanyLimitsAsync: nessun altro codice legge Livello o i limiti *Bloccato.
     Con il sistema licenze non attivo (AppSetting Licenze_Attive) tutte le risposte sono neutre: come Pro, senza limiti.
     Le funzioni non soggette a licenza (Common, Moke) risultano sempre licenziate al livello Pro.
     Le funzioni usano HasAtLeastAsync ("serve almeno Standard"); IsFree/IsStandard/IsPro per il livello esatto.
     Per gli studi (funzioni lato studio) ci sono gli stessi metodi con prefisso Studio.
    */
    public interface ILicenseGuard
    {
        Task<bool> EnabledAsync();

        /// <summary>reale = true: copertura effettiva anche con il sistema licenze non attivo (pagine di gestione)</summary>
        Task<LicenseCoverage> CoverageAsync(int idCompany, AmbitoLicenza ambito, bool reale = false);
        Task<LicenseState> StateAsync(int idCompany, ApplicationType ambito);
        Task<LivelloLicenza?> LevelAsync(int idCompany, ApplicationType ambito);
        Task<bool> IsLicensedAsync(int idCompany, ApplicationType ambito);
        Task<bool> IsFreeAsync(int idCompany, ApplicationType ambito);
        Task<bool> IsStandardAsync(int idCompany, ApplicationType ambito);
        Task<bool> IsProAsync(int idCompany, ApplicationType ambito);
        Task<bool> HasAtLeastAsync(int idCompany, ApplicationType ambito, LivelloLicenza minimo);

        // utenti (Presenze)
        /// <summary>limite utenti della funzione: solo le Presenze hanno un limite utenti (null = illimitati o non applicabile)</summary>
        Task<int?> MaxUsersAsync(int idCompany, ApplicationType ambito);
        Task<int> ActiveUsersAsync(int idCompany);
        Task<bool> IsWithinUserLimitAsync(int idCompany, ApplicationType ambito);
        /// <summary>limite utenti dell'azienda = quello della licenza Presenze (null = illimitati, o Presenze non coperte)</summary>
        Task<int?> CompanyUserLimitAsync(int idCompany);
        Task<bool> CanAddUserAsync(int idCompany);

        // clienti (CRM)
        /// <summary>limite clienti = quello della licenza CRM (null = illimitati, o CRM non coperto)</summary>
        Task<int?> ClientLimitAsync(int idCompany);
        Task<int> ActiveClientsAsync(int idCompany);
        Task<bool> CanAddClientAsync(int idCompany);
        /// <summary>Errore per l'utente (UserMessageException) se un cliente in piu' supera il limite della licenza CRM.</summary>
        Task EnsureCanAddClientAsync(int idCompany);
        /// <summary>Il cliente conta per il limite del CRM: attivo e di tipo Cliente o Entrambi (i soli fornitori no).</summary>
        bool ContaComeCliente(Az_Cliente? cliente);

        // spazio (Documentale)
        /// <summary>quota dello spazio data dalla licenza Documentale; null = la licenza non si applica (si usa il pacchetto)</summary>
        Task<LicenseStorageQuota?> StorageQuotaAsync(int idCompany);
        /// <summary>dimensione massima di un file in MB (§5.2): quella della licenza Documentale; null = illimitata, licenze spente o Documentale non coperto</summary>
        Task<int?> MaxFileMBAsync(int idCompany);
        /// <summary>versioni massime per documento (§5.2): quelle della licenza Documentale; null = illimitate, licenze spente o Documentale non coperto</summary>
        Task<int?> MaxVersionsAsync(int idCompany);
        /// <summary>Errore per l'utente (UserMessageException) se il file supera la dimensione massima del piano. Da chiamare prima del caricamento (anche prima di StorageQuotaService.ReserveAsync).</summary>
        Task EnsureFileSizeAsync(int idCompany, long bytes);
        /// <summary>Errore per l'utente se il documento ha gia' il numero massimo di versioni del piano (versioniAttuali = quante ne ha oggi).</summary>
        Task EnsureCanAddVersionAsync(int idCompany, int versioniAttuali);

        // limiti dell'azienda (§5.2)
        /// <summary>limiti non legati a una funzione: piano di livello piu' alto tra le coperture; licenze spente = illimitato, email si</summary>
        Task<LicenseCompanyLimits> CompanyLimitsAsync(int idCompany);
        /// <summary>domande alla chat AI al mese consentite all'azienda (null = illimitate)</summary>
        Task<int?> AiQuestionLimitAsync(int idCompany);
        /// <summary>true se le notifiche dell'azienda possono partire anche via email (le email dell'account partono sempre)</summary>
        Task<bool> EmailNotificationsAllowedAsync(int idCompany);

        // sedi, reparti e dipendenti senza accesso (§5.2, offerta Free)
        /// <summary>sedi ammesse per l'azienda (null = illimitate, o licenze spente)</summary>
        Task<int?> MaxLocationsAsync(int idCompany);
        /// <summary>reparti ammessi per l'azienda, di tutte le sedi (null = illimitati, o licenze spente)</summary>
        Task<int?> MaxDepartmentsAsync(int idCompany);
        /// <summary>dipendenti attivi in anagrafica senza utente collegato ammessi per l'azienda (null = illimitati, o licenze spente)</summary>
        Task<int?> MaxEmployeesWithoutAccessAsync(int idCompany);
        Task<int> ActiveLocationsAsync(int idCompany);
        Task<int> ActiveDepartmentsAsync(int idCompany);
        Task<int> EmployeesWithoutAccessAsync(int idCompany);
        /// <summary>Errore per l'utente (UserMessageException) se una sede in piu' supera il limite del piano. Da chiamare prima di creare una sede nuova (il collegamento sta nel ramo che gestisce le sedi).</summary>
        Task EnsureCanAddLocationAsync(int idCompany);
        /// <summary>Errore per l'utente se un reparto in piu' supera il limite del piano. Da chiamare prima di creare un reparto nuovo.</summary>
        Task EnsureCanAddDepartmentAsync(int idCompany);
        /// <summary>Errore per l'utente se un dipendente senza utente collegato in piu' supera il limite del piano. Da chiamare prima di creare un dipendente senza accesso (o di scollegarne l'utente).</summary>
        Task EnsureCanAddEmployeeWithoutAccessAsync(int idCompany);
        /// <summary>giorni dopo i quali si cancellano i file degli export generati per l'azienda (null = non si cancellano in automatico; licenze spente: null)</summary>
        Task<int?> ExportRetentionDaysAsync(int idCompany);

        Task<LicenseCoverage> StudioCoverageAsync(int idFinancialAdvisor, AmbitoLicenza ambito, bool reale = false);
        Task<LivelloLicenza?> StudioLevelAsync(int idFinancialAdvisor, ApplicationType ambito);
        Task<bool> StudioIsLicensedAsync(int idFinancialAdvisor, ApplicationType ambito);
        Task<bool> StudioHasAtLeastAsync(int idFinancialAdvisor, ApplicationType ambito, LivelloLicenza minimo);
        Task<int?> StudioMaxUsersAsync(int idFinancialAdvisor, ApplicationType ambito);
        Task<int> StudioActiveUsersAsync(int idFinancialAdvisor);
        Task<int?> StudioUserLimitAsync(int idFinancialAdvisor);
        Task<bool> StudioCanAddUserAsync(int idFinancialAdvisor);
    }

    public class LicenseGuard : ILicenseGuard
    {
        public static readonly AmbitoLicenza[] Funzioni =
        {
            AmbitoLicenza.AttendanceTracking, AmbitoLicenza.Crm, AmbitoLicenza.DocumentManagement,
            AmbitoLicenza.HumanResources, AmbitoLicenza.Compliance, AmbitoLicenza.Assets
        };

        /// <summary>spazio "illimitato": il massimo che le pagine dello spazio sanno mostrare in MB</summary>
        public const long SpazioIllimitatoBytes = (long)int.MaxValue * 1024L * 1024L;
        private const long MB = 1024L * 1024L;

        private readonly ILic_AbbonamentoRepository _abbonamentoRepository;
        private readonly ICompanyRepository _companyRepository;
        private readonly IUserCompanyRepository _userCompanyRepository;
        private readonly IUserFinancialAdvisorRepository _userFinancialAdvisorRepository;
        private readonly ILicenseSettingsProvider _settingsProvider;
        private readonly TenancySettings _tenancySettings;
        private readonly IApplicationDbContextFactory _applicationDbContextFactory;
        private readonly ITenantProvisioningService _tenantProvisioningService;
        private readonly IServiceProvider _serviceProvider;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public LicenseGuard(ILic_AbbonamentoRepository abbonamentoRepository,
                            ICompanyRepository companyRepository,
                            IUserCompanyRepository userCompanyRepository,
                            IUserFinancialAdvisorRepository userFinancialAdvisorRepository,
                            ILicenseSettingsProvider settingsProvider,
                            TenancySettings tenancySettings,
                            IApplicationDbContextFactory applicationDbContextFactory,
                            ITenantProvisioningService tenantProvisioningService,
                            IServiceProvider serviceProvider,
                            IHttpContextAccessor httpContextAccessor)
        {
            _abbonamentoRepository = abbonamentoRepository;
            _companyRepository = companyRepository;
            _userCompanyRepository = userCompanyRepository;
            _userFinancialAdvisorRepository = userFinancialAdvisorRepository;
            _settingsProvider = settingsProvider;
            _tenancySettings = tenancySettings;
            _applicationDbContextFactory = applicationDbContextFactory;
            _tenantProvisioningService = tenantProvisioningService;
            _serviceProvider = serviceProvider;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<bool> EnabledAsync() => (await _settingsProvider.GetAsync()).Attive;

        // ---------------------------------------------------------------------------
        // Azienda

        public async Task<LicenseCoverage> CoverageAsync(int idCompany, AmbitoLicenza ambito, bool reale = false)
        {
            var settings = await _settingsProvider.GetAsync();
            if (!settings.Attive && !reale)
                return Neutra(ambito);

            var idStudio = await _companyRepository.FindAll(x => x.Id == idCompany).Select(x => (int?)x.IdFinancialAdvisor).FirstOrDefaultAsync();
            var righe = await _abbonamentoRepository
                .FindAll(x => x.Stato == StatoAbbonamento.Attivo
                              && (x.Ambito == ambito || x.Ambito == AmbitoLicenza.Cumulativo)
                              && (x.IdCompany == idCompany
                                  || (idStudio != null && x.IdFinancialAdvisor == idStudio && x.DisponibileSuCompany)))
                .Include(x => x.FinancialAdvisorNavigation)
                .ToListAsync();
            return Risolvi(ambito, righe, settings);
        }

        public async Task<LicenseState> StateAsync(int idCompany, ApplicationType ambito)
            => Funzione(ambito) is AmbitoLicenza a ? (await CoverageAsync(idCompany, a)).Stato : LicenseState.Licensed;

        public async Task<LivelloLicenza?> LevelAsync(int idCompany, ApplicationType ambito)
            => Funzione(ambito) is AmbitoLicenza a ? (await CoverageAsync(idCompany, a)).Livello : LivelloLicenza.Pro;

        public async Task<bool> IsLicensedAsync(int idCompany, ApplicationType ambito) => await LevelAsync(idCompany, ambito) != null;
        public async Task<bool> IsFreeAsync(int idCompany, ApplicationType ambito) => await LevelAsync(idCompany, ambito) == LivelloLicenza.Free;
        public async Task<bool> IsStandardAsync(int idCompany, ApplicationType ambito) => await LevelAsync(idCompany, ambito) == LivelloLicenza.Standard;
        public async Task<bool> IsProAsync(int idCompany, ApplicationType ambito) => await LevelAsync(idCompany, ambito) == LivelloLicenza.Pro;

        public async Task<bool> HasAtLeastAsync(int idCompany, ApplicationType ambito, LivelloLicenza minimo)
            => await LevelAsync(idCompany, ambito) is LivelloLicenza livello && livello >= minimo;

        // --- utenti (Presenze)

        public async Task<int?> MaxUsersAsync(int idCompany, ApplicationType ambito)
            => ambito == ApplicationType.AttendanceTracking ? await CompanyUserLimitAsync(idCompany) : null;

        public Task<int> ActiveUsersAsync(int idCompany)
            => _userCompanyRepository.FindAll(x => x.IdCompany == idCompany && !x.Disabled).CountAsync();

        public async Task<bool> IsWithinUserLimitAsync(int idCompany, ApplicationType ambito)
        {
            var max = await MaxUsersAsync(idCompany, ambito);
            return max == null || await ActiveUsersAsync(idCompany) <= max;
        }

        public async Task<int?> CompanyUserLimitAsync(int idCompany)
        {
            if (!await EnabledAsync())
                return null;
            var c = await CoverageAsync(idCompany, AmbitoLicenza.AttendanceTracking);
            return c.Livello == null ? null : c.MaxUtenti;
        }

        public async Task<bool> CanAddUserAsync(int idCompany)
        {
            var limite = await CompanyUserLimitAsync(idCompany);
            return limite == null || await ActiveUsersAsync(idCompany) + 1 <= limite;
        }

        // --- clienti (CRM)

        public async Task<int?> ClientLimitAsync(int idCompany)
        {
            if (!await EnabledAsync())
                return null;
            var c = await CoverageAsync(idCompany, AmbitoLicenza.Crm);
            return c.Livello == null ? null : c.MaxClienti;
        }

        // clienti attivi dell'azienda (schema Common): tipo Cliente o Entrambi, i soli fornitori non contano
        public async Task<int> ActiveClientsAsync(int idCompany)
        {
            string schema = TenantSchemaName.Public;
            if (_tenancySettings.MultiTenant)
            {
                schema = TenantSchemaName.For(idCompany, ApplicationType.Common);
                if (!(await _tenantProvisioningService.CompanySchemasAsync(idCompany)).Contains(schema))
                    return 0;
            }
            await using var context = (CommonDbContext)_applicationDbContextFactory.Create(ApplicationType.Common, schema);
            return await new Az_ClienteRepository(context, _serviceProvider, _httpContextAccessor)
                .FindAll(x => x.Az_AnagraficaNavigation!.IdCompany == idCompany && x.Attivo && x.Tipo != TipoCliente.Fornitore)
                .CountAsync();
        }

        public async Task<bool> CanAddClientAsync(int idCompany)
        {
            var limite = await ClientLimitAsync(idCompany);
            return limite == null || await ActiveClientsAsync(idCompany) + 1 <= limite;
        }

        public async Task EnsureCanAddClientAsync(int idCompany)
        {
            if (!await CanAddClientAsync(idCompany))
                throw new UserMessageException(InfrastructureMessages.Get("LicenseClientLimitReached", await ClientLimitAsync(idCompany)));
        }

        public bool ContaComeCliente(Az_Cliente? cliente) => cliente != null && cliente.Attivo && cliente.Tipo != TipoCliente.Fornitore;

        // --- spazio (Documentale)

        public async Task<LicenseStorageQuota?> StorageQuotaAsync(int idCompany)
        {
            if (!await EnabledAsync())
                return null;
            var c = await CoverageAsync(idCompany, AmbitoLicenza.DocumentManagement);
            if (c.Livello == null)
                return null;
            return new LicenseStorageQuota
            {
                QuotaBytes = c.MaxSpazioMB is int mb ? mb * MB : SpazioIllimitatoBytes,
                Descrizione = c.DescrizionePiano ?? c.Livello.ToString()!
            };
        }

        public async Task<int?> MaxFileMBAsync(int idCompany)
        {
            if (!await EnabledAsync())
                return null;
            var c = await CoverageAsync(idCompany, AmbitoLicenza.DocumentManagement);
            return c.Livello == null ? null : c.MaxFileMB;
        }

        public async Task<int?> MaxVersionsAsync(int idCompany)
        {
            if (!await EnabledAsync())
                return null;
            var c = await CoverageAsync(idCompany, AmbitoLicenza.DocumentManagement);
            return c.Livello == null ? null : c.MaxVersioni;
        }

        public async Task EnsureFileSizeAsync(int idCompany, long bytes)
        {
            var max = await MaxFileMBAsync(idCompany);
            if (max != null && bytes > max.Value * MB)
                throw new UserMessageException(InfrastructureMessages.Get("LicenseFileTooLarge", max));
        }

        public async Task EnsureCanAddVersionAsync(int idCompany, int versioniAttuali)
        {
            var max = await MaxVersionsAsync(idCompany);
            if (max != null && versioniAttuali + 1 > max.Value)
                throw new UserMessageException(InfrastructureMessages.Get("LicenseVersionLimitReached", max));
        }

        // --- limiti dell'azienda non legati a una funzione (§5.2)

        public async Task<LicenseCompanyLimits> CompanyLimitsAsync(int idCompany)
        {
            var settings = await _settingsProvider.GetAsync();
            if (!settings.Attive)
                return new LicenseCompanyLimits { Neutra = true, EmailNotifiche = true };

            var idStudio = await _companyRepository.FindAll(x => x.Id == idCompany).Select(x => (int?)x.IdFinancialAdvisor).FirstOrDefaultAsync();
            var righe = await _abbonamentoRepository
                .FindAll(x => x.Stato == StatoAbbonamento.Attivo
                              && (x.IdCompany == idCompany
                                  || (idStudio != null && x.IdFinancialAdvisor == idStudio && x.DisponibileSuCompany)))
                .ToListAsync();
            var oggi = DateTime.Today;
            var migliore = righe.Where(x => oggi <= FineValidita(x.DataScadenza, settings.GraceGiorni))
                                .Select(x => Effettivo(x, settings))
                                .OrderByDescending(x => x.Livello)
                                .ThenByDescending(x => x.MaxDomandeAIMese ?? int.MaxValue)
                                .ThenByDescending(x => x.EmailNotifiche)
                                .ThenByDescending(x => x.MaxTokenRisposta ?? int.MaxValue)
                                .ThenByDescending(x => x.MaxSedi ?? int.MaxValue)
                                .ThenByDescending(x => x.MaxReparti ?? int.MaxValue)
                                .ThenByDescending(x => x.MaxDipendentiSenzaAccesso ?? int.MaxValue)
                                .ThenByDescending(x => x.GiorniExport ?? int.MaxValue)
                                .FirstOrDefault();
            if (migliore != null)
                return new LicenseCompanyLimits
                {
                    Livello = migliore.Livello,
                    Forzata = migliore.Forzata,
                    MaxDomandeAIMese = migliore.MaxDomandeAIMese,
                    EmailNotifiche = migliore.EmailNotifiche,
                    MaxTokenRisposta = migliore.MaxTokenRisposta,
                    MaxSedi = migliore.MaxSedi,
                    MaxReparti = migliore.MaxReparti,
                    MaxDipendentiSenzaAccesso = migliore.MaxDipendentiSenzaAccesso,
                    GiorniExport = migliore.GiorniExport
                };

            // nessuna copertura valida: valgono i valori del piano Free delle impostazioni
            return new LicenseCompanyLimits
            {
                MaxDomandeAIMese = settings.MaxDomandeAI(LivelloLicenza.Free),
                EmailNotifiche = settings.EmailNotifiche(LivelloLicenza.Free),
                MaxTokenRisposta = settings.MaxTokenRisposta(LivelloLicenza.Free),
                MaxSedi = settings.MaxSedi(LivelloLicenza.Free),
                MaxReparti = settings.MaxReparti(LivelloLicenza.Free),
                MaxDipendentiSenzaAccesso = settings.MaxDipendentiSenzaAccesso(LivelloLicenza.Free),
                GiorniExport = settings.GiorniExport(LivelloLicenza.Free)
            };
        }

        public async Task<int?> AiQuestionLimitAsync(int idCompany) => (await CompanyLimitsAsync(idCompany)).MaxDomandeAIMese;

        public async Task<bool> EmailNotificationsAllowedAsync(int idCompany) => (await CompanyLimitsAsync(idCompany)).EmailNotifiche;

        // --- sedi, reparti, dipendenti senza accesso, giorni degli export (§5.2)

        public async Task<int?> MaxLocationsAsync(int idCompany) => (await CompanyLimitsAsync(idCompany)).MaxSedi;
        public async Task<int?> MaxDepartmentsAsync(int idCompany) => (await CompanyLimitsAsync(idCompany)).MaxReparti;
        public async Task<int?> MaxEmployeesWithoutAccessAsync(int idCompany) => (await CompanyLimitsAsync(idCompany)).MaxDipendentiSenzaAccesso;
        public async Task<int?> ExportRetentionDaysAsync(int idCompany) => (await CompanyLimitsAsync(idCompany)).GiorniExport;

        // le tabelle comuni (schema Common dell'azienda) si leggono con i repository sul contesto Common creato dalla factory,
        // come per i clienti; azienda senza schema = niente da contare
        private async Task<int> ContaComuneAsync(int idCompany, Func<CommonDbContext, Task<int>> conta)
        {
            string schema = TenantSchemaName.Public;
            if (_tenancySettings.MultiTenant)
            {
                schema = TenantSchemaName.For(idCompany, ApplicationType.Common);
                if (!(await _tenantProvisioningService.CompanySchemasAsync(idCompany)).Contains(schema))
                    return 0;
            }
            await using var context = (CommonDbContext)_applicationDbContextFactory.Create(ApplicationType.Common, schema);
            return await conta(context);
        }

        public Task<int> ActiveLocationsAsync(int idCompany)
            => ContaComuneAsync(idCompany, context => new Az_SediCommonRepository(context, _serviceProvider, _httpContextAccessor)
                                                          .FindAll(x => x.Az_AnagraficaNavigation!.IdCompany == idCompany).CountAsync());

        public Task<int> ActiveDepartmentsAsync(int idCompany)
            => ContaComuneAsync(idCompany, context => new Az_SediRepartoCommonRepository(context, _serviceProvider, _httpContextAccessor)
                                                          .FindAll(x => x.Az_SediNavigation!.Az_AnagraficaNavigation!.IdCompany == idCompany).CountAsync());

        // dipendenti attivi senza utente collegato (IdAspNetUsers vuoto): chi ha l'accesso conta tra gli utenti, non qui
        public Task<int> EmployeesWithoutAccessAsync(int idCompany)
            => ContaComuneAsync(idCompany, context => new Dip_AnagraficaCommonRepository(context, _serviceProvider, _httpContextAccessor)
                                                          .FindAll(x => x.Az_AnagraficaNavigation!.IdCompany == idCompany && x.IdAspNetUsers == null && x.Attivo).CountAsync());

        public async Task EnsureCanAddLocationAsync(int idCompany)
        {
            var max = await MaxLocationsAsync(idCompany);
            if (max != null && await ActiveLocationsAsync(idCompany) + 1 > max.Value)
                throw new UserMessageException(InfrastructureMessages.Get("LicenseLocationLimitReached", max));
        }

        public async Task EnsureCanAddDepartmentAsync(int idCompany)
        {
            var max = await MaxDepartmentsAsync(idCompany);
            if (max != null && await ActiveDepartmentsAsync(idCompany) + 1 > max.Value)
                throw new UserMessageException(InfrastructureMessages.Get("LicenseDepartmentLimitReached", max));
        }

        public async Task EnsureCanAddEmployeeWithoutAccessAsync(int idCompany)
        {
            var max = await MaxEmployeesWithoutAccessAsync(idCompany);
            if (max != null && await EmployeesWithoutAccessAsync(idCompany) + 1 > max.Value)
                throw new UserMessageException(InfrastructureMessages.Get("LicenseEmployeeWithoutAccessLimitReached", max));
        }

        // ---------------------------------------------------------------------------
        // Studio (funzioni lato studio)

        public async Task<LicenseCoverage> StudioCoverageAsync(int idFinancialAdvisor, AmbitoLicenza ambito, bool reale = false)
        {
            var settings = await _settingsProvider.GetAsync();
            if (!settings.Attive && !reale)
                return Neutra(ambito);

            var righe = await _abbonamentoRepository
                .FindAll(x => x.Stato == StatoAbbonamento.Attivo
                              && x.IdFinancialAdvisor == idFinancialAdvisor
                              && (x.Ambito == ambito || x.Ambito == AmbitoLicenza.Cumulativo))
                .ToListAsync();
            var c = Risolvi(ambito, righe, settings);
            if (c.Fonte == FonteCopertura.Studio)
                c.Fonte = FonteCopertura.Propria; // per lo studio e' la sua licenza
            return c;
        }

        public async Task<LivelloLicenza?> StudioLevelAsync(int idFinancialAdvisor, ApplicationType ambito)
            => Funzione(ambito) is AmbitoLicenza a ? (await StudioCoverageAsync(idFinancialAdvisor, a)).Livello : LivelloLicenza.Pro;

        public async Task<bool> StudioIsLicensedAsync(int idFinancialAdvisor, ApplicationType ambito) => await StudioLevelAsync(idFinancialAdvisor, ambito) != null;

        public async Task<bool> StudioHasAtLeastAsync(int idFinancialAdvisor, ApplicationType ambito, LivelloLicenza minimo)
            => await StudioLevelAsync(idFinancialAdvisor, ambito) is LivelloLicenza livello && livello >= minimo;

        public async Task<int?> StudioMaxUsersAsync(int idFinancialAdvisor, ApplicationType ambito)
            => ambito == ApplicationType.AttendanceTracking ? await StudioUserLimitAsync(idFinancialAdvisor) : null;

        public Task<int> StudioActiveUsersAsync(int idFinancialAdvisor)
            => _userFinancialAdvisorRepository.FindAll(x => x.IdFinancialAdvisor == idFinancialAdvisor && !x.Disabled).CountAsync();

        public async Task<int?> StudioUserLimitAsync(int idFinancialAdvisor)
        {
            if (!await EnabledAsync())
                return null;
            var c = await StudioCoverageAsync(idFinancialAdvisor, AmbitoLicenza.AttendanceTracking);
            return c.Livello == null ? null : c.MaxUtenti;
        }

        public async Task<bool> StudioCanAddUserAsync(int idFinancialAdvisor)
        {
            var limite = await StudioUserLimitAsync(idFinancialAdvisor);
            return limite == null || await StudioActiveUsersAsync(idFinancialAdvisor) + 1 <= limite;
        }

        // ---------------------------------------------------------------------------

        /// <summary>Funzione soggetta a licenza corrispondente all'applicativo; null = non soggetto (Common, Moke).</summary>
        public static AmbitoLicenza? Funzione(ApplicationType application)
            => Funzioni.Contains((AmbitoLicenza)(int)application) ? (AmbitoLicenza)(int)application : null;

        /// <summary>Ultimo giorno in cui la licenza vale ancora (scadenza + grace).</summary>
        public static DateTime FineValidita(DateTime dataScadenza, int graceGiorni) => dataScadenza.Date.AddDays(graceGiorni);

        /// <summary>Limite effettivo di un abbonamento per la funzione (null = illimitati): utenti, clienti o spazio.</summary>
        public static int? LimiteFunzione(AbbonamentoEffettivo x, AmbitoLicenza ambito) => ambito switch
        {
            AmbitoLicenza.Crm => x.MaxClienti,
            AmbitoLicenza.DocumentManagement => x.MaxSpazioMB,
            _ => x.MaxUtenti
        };

        /// <summary>
        /// Livello e limiti effettivi di un abbonamento (§5.4). Senza forzatura (o con un piano gia' Pro) valgono la fotografia del piano;
        /// con ForzaturaPro su un piano inferiore al Pro valgono livello Pro e limiti del Pro delle impostazioni (ai Max*Bloccato non si guarda).
        /// La forzatura non e' un controllo di validita': chi chiama considera solo gli abbonamenti validi.
        /// </summary>
        public static AbbonamentoEffettivo Effettivo(Lic_Abbonamento x, LicenseSettings settings)
        {
            if (x.ForzaturaPro && x.Livello < LivelloLicenza.Pro)
                return new AbbonamentoEffettivo
                {
                    Livello = LivelloLicenza.Pro,
                    LivelloReale = x.Livello,
                    Forzata = true,
                    MaxUtenti = settings.MaxUtenti(LivelloLicenza.Pro),
                    MaxClienti = settings.MaxClienti(LivelloLicenza.Pro),
                    MaxSpazioMB = settings.MaxSpazioMB(LivelloLicenza.Pro),
                    MaxFileMB = settings.MaxFileMB(LivelloLicenza.Pro),
                    MaxVersioni = settings.MaxVersioni(LivelloLicenza.Pro),
                    MaxDomandeAIMese = settings.MaxDomandeAI(LivelloLicenza.Pro),
                    EmailNotifiche = settings.EmailNotifiche(LivelloLicenza.Pro),
                    MaxTokenRisposta = settings.MaxTokenRisposta(LivelloLicenza.Pro),
                    MaxSedi = settings.MaxSedi(LivelloLicenza.Pro),
                    MaxReparti = settings.MaxReparti(LivelloLicenza.Pro),
                    MaxDipendentiSenzaAccesso = settings.MaxDipendentiSenzaAccesso(LivelloLicenza.Pro),
                    GiorniExport = settings.GiorniExport(LivelloLicenza.Pro)
                };
            return new AbbonamentoEffettivo
            {
                Livello = x.Livello,
                LivelloReale = x.Livello,
                MaxUtenti = x.MaxUtentiBloccato,
                MaxClienti = x.MaxClientiBloccato,
                MaxSpazioMB = x.MaxSpazioMBBloccato,
                MaxFileMB = x.MaxFileMBBloccato,
                MaxVersioni = x.MaxVersioniBloccato,
                MaxDomandeAIMese = x.MaxDomandeAIMeseBloccato,
                EmailNotifiche = x.EmailNotificheBloccato,
                MaxTokenRisposta = x.MaxTokenRispostaBloccato,
                MaxSedi = x.MaxSediBloccato,
                MaxReparti = x.MaxRepartiBloccato,
                MaxDipendentiSenzaAccesso = x.MaxDipendentiSenzaAccessoBloccato,
                GiorniExport = x.GiorniExportBloccato
            };
        }

        private static LicenseCoverage Neutra(AmbitoLicenza ambito) => new()
        {
            Ambito = ambito,
            Stato = LicenseState.Licensed,
            Livello = LivelloLicenza.Pro,
            Neutra = true
        };

        private static LicenseCoverage Risolvi(AmbitoLicenza ambito, List<Lic_Abbonamento> righe, LicenseSettings settings)
        {
            var oggi = DateTime.Today;
            var valide = righe.Where(x => oggi <= FineValidita(x.DataScadenza, settings.GraceGiorni)).ToList();
            if (valide.Count == 0)
            {
                // scaduta: c'era una licenza attiva, ma oltre la grace
                return new LicenseCoverage { Ambito = ambito, Stato = righe.Count > 0 ? LicenseState.Expired : LicenseState.NotSubscribed };
            }

            // vince il livello piu' alto; a parita' il limite piu' alto della funzione (null = illimitati), poi la scadenza piu' lontana
            var migliore = valide.Select(x => (Riga: x, Eff: Effettivo(x, settings)))
                                 .OrderByDescending(x => x.Eff.Livello)
                                 .ThenByDescending(x => LimiteFunzione(x.Eff, ambito) ?? int.MaxValue)
                                 .ThenByDescending(x => x.Riga.DataScadenza)
                                 .First();
            var eff = migliore.Eff;
            var riga = migliore.Riga;
            return new LicenseCoverage
            {
                Ambito = ambito,
                Stato = oggi > riga.DataScadenza.Date ? LicenseState.Grace : LicenseState.Licensed,
                Livello = eff.Livello,
                Forzata = eff.Forzata,
                LivelloReale = eff.LivelloReale,
                MaxUtenti = eff.MaxUtenti,
                MaxClienti = eff.MaxClienti,
                MaxSpazioMB = eff.MaxSpazioMB,
                MaxFileMB = eff.MaxFileMB,
                MaxVersioni = eff.MaxVersioni,
                Fonte = riga.IdCompany != null ? FonteCopertura.Propria : FonteCopertura.Studio,
                DataScadenza = riga.DataScadenza,
                IdAbbonamento = riga.Id,
                DescrizionePiano = riga.DescrizionePiano,
                Studio = riga.IdCompany == null ? riga.FinancialAdvisorNavigation?.Descrizione : null
            };
        }
    }
}
