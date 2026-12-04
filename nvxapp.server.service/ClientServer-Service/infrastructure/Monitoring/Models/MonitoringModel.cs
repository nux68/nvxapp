using nvxapp.server.service.ClientServer_Service.ModelsBase;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.Monitoring.Models
{
    // Monitoraggio dell'utilizzo (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_MONITORAGGIO.md)

    // ---------------------------------------------------------------------------------------------
    // Filtri comuni
    // ---------------------------------------------------------------------------------------------

    /// <summary>periodo (date incluse), centro / studio / azienda, applicativo; vuoti = tutto</summary>
    public class MonitoringFilterModel
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int? IdDealer { get; set; }
        public int? IdFinancialAdvisor { get; set; }
        public int? IdCompany { get; set; }
        public int? Application { get; set; }
    }

    public class MonitoringLookupItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int? IdParent { get; set; }
    }

    public class MonitoringFiltersInModel { }

    public class MonitoringFiltersOutModel : ModelResult
    {
        public List<MonitoringLookupItem> Dealers { get; set; } = new();
        public List<MonitoringLookupItem> FinancialAdvisors { get; set; } = new();
        public List<MonitoringLookupItem> Companies { get; set; } = new();
        public List<int> Applications { get; set; } = new();
    }

    /// <summary>riga generica: etichetta, valore, secondo valore (es. utenti), percentuale</summary>
    public class MonitoringCount
    {
        public string Key { get; set; } = string.Empty;
        public string? Label { get; set; }
        public long Value { get; set; }
        public long Value2 { get; set; }
        public double? Percent { get; set; }
    }

    // ---------------------------------------------------------------------------------------------
    // Riepilogo
    // ---------------------------------------------------------------------------------------------

    public class MonitoringKpi
    {
        public string Key { get; set; } = string.Empty;
        public long Value { get; set; }
        public long Previous { get; set; }
    }

    public class MonitoringDay
    {
        public DateTime Day { get; set; }
        public long Users { get; set; }
        public long Events { get; set; }
        public long Logins { get; set; }
    }

    public class MonitoringCompanyRow
    {
        public int IdCompany { get; set; }
        public string Company { get; set; } = string.Empty;
        public string? FinancialAdvisor { get; set; }
        public string? Dealer { get; set; }
        public long Users { get; set; }
        public long Events { get; set; }
        public long Logins { get; set; }
        public DateTime? LastActivity { get; set; }
        public int? DaysInactive { get; set; }
        public List<int> ActiveApplications { get; set; } = new();
        public List<int> UsedApplications { get; set; } = new();
        public long Online { get; set; }
    }

    public class MonitoringSummaryInModel
    {
        public MonitoringFilterModel Filter { get; set; } = new();
    }

    public class MonitoringSummaryOutModel : ModelResult
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public List<MonitoringKpi> Kpi { get; set; } = new();
        public List<MonitoringDay> Trend { get; set; } = new();
        public List<MonitoringCompanyRow> TopCompanies { get; set; } = new();
        public List<MonitoringCompanyRow> InactiveCompanies { get; set; } = new();
        public List<MonitoringCount> Applications { get; set; } = new();
        public long OnlineNow { get; set; }
    }

    // ---------------------------------------------------------------------------------------------
    // Utilizzo
    // ---------------------------------------------------------------------------------------------

    public class MonitoringUnusedLicense
    {
        public int IdCompany { get; set; }
        public string Company { get; set; } = string.Empty;
        public int Application { get; set; }
        public DateTime? ActivationDate { get; set; }
    }

    public class MonitoringUsageInModel
    {
        public MonitoringFilterModel Filter { get; set; } = new();
    }

    public class MonitoringUsageOutModel : ModelResult
    {
        public List<MonitoringCount> Applications { get; set; } = new();
        public List<MonitoringCount> Pages { get; set; } = new();
        public List<MonitoringCount> Functions { get; set; } = new();
        public List<MonitoringCount> Devices { get; set; } = new();
        public List<MonitoringCount> Channels { get; set; } = new();
        public List<MonitoringCount> Roles { get; set; } = new();
        public List<MonitoringCount> Hours { get; set; } = new();
        public List<MonitoringCount> Weekdays { get; set; } = new();
        public List<MonitoringCompanyRow> Companies { get; set; } = new();
        public List<MonitoringUnusedLicense> UnusedLicenses { get; set; } = new();

        /// <summary>utilizzo AI nel periodo: totali per modello e per azienda (ANALISI_INFRASTRUCTURE_MONITORAGGIO.md, token e AI)</summary>
        public MonitoringAiUsage AiUsage { get; set; } = new();
    }

    public class MonitoringAiModelRow
    {
        public string Provider { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        /// <summary>0 = chat, 1 = riconoscimento immagini (visione)</summary>
        public int Kind { get; set; }
        public long Calls { get; set; }
        public long Errors { get; set; }
        public long TokenIn { get; set; }
        public long TokenOut { get; set; }
        public long TokenTotal => TokenIn + TokenOut;
    }

    public class MonitoringAiCompanyRow
    {
        /// <summary>null = chiamate di sistema (job senza azienda, centri, studi, SuperUser)</summary>
        public int? IdCompany { get; set; }
        public string? Company { get; set; }
        public long ChatCalls { get; set; }
        public long VisionCalls { get; set; }
        public long Errors { get; set; }
        public long TokenIn { get; set; }
        public long TokenOut { get; set; }
        public long TokenTotal => TokenIn + TokenOut;
    }

    public class MonitoringAiUsage
    {
        public List<MonitoringAiModelRow> Models { get; set; } = new();
        public List<MonitoringAiCompanyRow> Companies { get; set; } = new();
    }

    // ---------------------------------------------------------------------------------------------
    // Accessi (dettaglio per persona: sicurezza e assistenza, decisione D7)
    // ---------------------------------------------------------------------------------------------

    public class MonitoringAccessRow
    {
        public long Id { get; set; }
        public DateTime Data { get; set; }
        public int Type { get; set; }
        public string? UserName { get; set; }
        public string? UserNameLogin { get; set; }
        public string? Company { get; set; }
        public string? Reason { get; set; }
        public string? Ip { get; set; }
        public int Device { get; set; }
        public string? Browser { get; set; }
        public string? Channel { get; set; }
    }

    public class MonitoringNeverLogged
    {
        public string UserName { get; set; } = string.Empty;
        public string? Company { get; set; }
        public DateTime? CreationDate { get; set; }
    }

    public class MonitoringAccessInModel
    {
        public MonitoringFilterModel Filter { get; set; } = new();
        /// <summary>null = tutti; altrimenti MonAccessType</summary>
        public int? Type { get; set; }
    }

    public class MonitoringAccessOutModel : ModelResult
    {
        public List<MonitoringKpi> Kpi { get; set; } = new();
        public List<MonitoringAccessRow> Events { get; set; } = new();
        public bool Truncated { get; set; }
        public List<MonitoringCount> FailedByUser { get; set; } = new();
        public List<MonitoringCount> FailedByIp { get; set; } = new();
        public List<MonitoringNeverLogged> NeverLogged { get; set; } = new();
        public List<MonitoringCount> Devices { get; set; } = new();
    }

    // ---------------------------------------------------------------------------------------------
    // Assistente e MCP
    // ---------------------------------------------------------------------------------------------

    public class MonitoringPhrase
    {
        public DateTime Data { get; set; }
        public string? Company { get; set; }
        public string? Page { get; set; }
        public string? Phrase { get; set; }
        public string? Channel { get; set; }
    }

    public class MonitoringAssistantInModel
    {
        public MonitoringFilterModel Filter { get; set; } = new();
    }

    public class MonitoringAssistantOutModel : ModelResult
    {
        public List<MonitoringKpi> Kpi { get; set; } = new();
        public List<MonitoringCount> Intents { get; set; } = new();
        public List<MonitoringCount> Companies { get; set; } = new();
        public List<MonitoringCount> Channels { get; set; } = new();
        public List<MonitoringPhrase> Phrases { get; set; } = new();
        public List<MonitoringCount> McpTools { get; set; } = new();
        /// <summary>domande conteggiate dalla quota del piano (AiConsumoMensile) per azienda, nei mesi del periodo</summary>
        public List<MonitoringCount> QuotaByCompany { get; set; } = new();
    }

    // ---------------------------------------------------------------------------------------------
    // Prestazioni ed errori
    // ---------------------------------------------------------------------------------------------

    public class MonitoringEndpointRow
    {
        public string Endpoint { get; set; } = string.Empty;
        public long Calls { get; set; }
        public long Errors4xx { get; set; }
        public long Errors5xx { get; set; }
        public long Slow { get; set; }
        public double AvgMs { get; set; }
        public int MaxMs { get; set; }
    }

    public class MonitoringErrorRow
    {
        public long Id { get; set; }
        public int Source { get; set; }
        public string Signature { get; set; } = string.Empty;
        public string? Message { get; set; }
        public string? Page { get; set; }
        public DateTime FirstSeen { get; set; }
        public DateTime LastSeen { get; set; }
        public int Count { get; set; }
        public string? LastGuid { get; set; }
        public string? Company { get; set; }
        public string? Version { get; set; }
    }

    public class MonitoringPerformanceInModel
    {
        public MonitoringFilterModel Filter { get; set; } = new();
    }

    public class MonitoringPerformanceOutModel : ModelResult
    {
        public List<MonitoringKpi> Kpi { get; set; } = new();
        public List<MonitoringEndpointRow> Endpoints { get; set; } = new();
        public List<MonitoringErrorRow> Errors { get; set; } = new();
        public List<MonitoringDay> Trend { get; set; } = new();
    }

    // ---------------------------------------------------------------------------------------------
    // Sistema e job
    // ---------------------------------------------------------------------------------------------

    public class MonitoringJobRow
    {
        public string Job { get; set; } = string.Empty;
        public DateTime? LastStart { get; set; }
        public DateTime? LastEnd { get; set; }
        public bool? LastSuccess { get; set; }
        public int? LastItems { get; set; }
        public string? LastError { get; set; }
        public int Runs { get; set; }
        public int Failures { get; set; }
    }

    public class MonitoringSystemInModel { }

    public class MonitoringSystemOutModel : ModelResult
    {
        public bool DatabaseOk { get; set; }
        public long DatabaseMs { get; set; }
        public string? Version { get; set; }
        public string? Environment { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime Now { get; set; }
        public long QueuePending { get; set; }
        public long QueueDropped { get; set; }
        public long OnlineUsers { get; set; }
        public List<MonitoringCount> OnlineByCompany { get; set; } = new();
        public long? DiskFreeMb { get; set; }
        public long? DiskTotalMb { get; set; }
        public long MemoryMb { get; set; }
        public List<MonitoringJobRow> Jobs { get; set; } = new();
        public List<MonitoringCount> Tables { get; set; } = new();
        public List<MonitoringCount> Settings { get; set; } = new();
    }

    // ---------------------------------------------------------------------------------------------
    // Operazioni delicate
    // ---------------------------------------------------------------------------------------------

    public class MonitoringAuditRow
    {
        public string Key { get; set; } = string.Empty;
        public DateTime Data { get; set; }
        public string Operation { get; set; } = string.Empty;
        public string? UserNameLogin { get; set; }
        public string? UserName { get; set; }
        public string? Company { get; set; }
        public string? ObjectType { get; set; }
        public string? ObjectId { get; set; }
        public string? Summary { get; set; }
    }

    public class MonitoringAuditInModel
    {
        public MonitoringFilterModel Filter { get; set; } = new();
    }

    public class MonitoringAuditOutModel : ModelResult
    {
        public List<MonitoringAuditRow> Events { get; set; } = new();
        public bool Truncated { get; set; }
        public List<MonitoringCount> Operations { get; set; } = new();
    }

    // ---------------------------------------------------------------------------------------------
    // Raccolta dal client: pagine visitate, logout, errori del browser
    // ---------------------------------------------------------------------------------------------

    public class MonitoringTrackEvent
    {
        /// <summary>page | logout | error</summary>
        public string Type { get; set; } = string.Empty;
        public DateTime? At { get; set; }
        public string? Route { get; set; }
        public int? Application { get; set; }
        /// <summary>errori: messaggio e firma (prima riga dello stack)</summary>
        public string? Message { get; set; }
        public string? Signature { get; set; }
    }

    public class MonitoringTrackInModel
    {
        public List<MonitoringTrackEvent> Events { get; set; } = new();
        /// <summary>standalone (app installata) | browser</summary>
        public string? Display { get; set; }
        public string? Version { get; set; }
    }

    public class MonitoringTrackOutModel : ModelResult
    {
    }
}
