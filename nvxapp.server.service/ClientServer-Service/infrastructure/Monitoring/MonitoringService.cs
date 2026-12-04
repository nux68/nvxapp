using System.Diagnostics;
using System.Reflection;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using nvxapp.server.Base;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Infrastructure.Tenancy;
using nvxapp.server.data.Localization;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Monitoring.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Helpers;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.Monitoring
{
    /*
     Monitoraggio dell'utilizzo (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_MONITORAGGIO.md).
        - viste (Summary, Usage, Access, Assistant, Performance, System, Audit, Filters): solo SuperUser, PowerAdmin e Admin
          (ruolo dell'utente corrente, letto dal server; decisione D9)
        - Track: qualsiasi utente collegato; il client invia a gruppi le pagine visitate, il logout e gli errori del browser
     Utilizzo, assistente e prestazioni sono SOLO per azienda (decisione D7): l'utente degli eventi d'uso serve a contare
     gli utenti distinti e non compare mai nelle risposte. Il dettaglio per persona c'e' solo negli accessi e nelle
     operazioni delicate.
     Fonti: eventi singoli (90 giorni) per oggi e per gli utenti distinti; aggregato giornaliero (Mon_UsageDaily) per i
     giorni passati.
    */
    public class MonitoringService : ServiceBase, IMonitoringService
    {
        public static readonly string[] RuoliMonitoraggio = { nameof(RoleCode.SuperUser), nameof(RoleCode.PowerAdmin), nameof(RoleCode.Admin) };

        private const int MaxRighe = 500;

        private readonly IMonAccessEventRepository _access;
        private readonly IMonUsageEventRepository _usage;
        private readonly IMonUsageDailyRepository _daily;
        private readonly IMonAssistantEventRepository _assistant;
        private readonly IMonAiCallEventRepository _aiCalls;
        private readonly IMonAiUsageDailyRepository _aiDaily;
        private readonly IMonApiStatRepository _api;
        private readonly IMonErrorGroupRepository _errors;
        private readonly IMonJobRunRepository _jobs;
        private readonly IMonAuditEventRepository _audit;
        private readonly ICompanyRepository _companyRepository;
        private readonly IFinancialAdvisorRepository _financialAdvisorRepository;
        private readonly IDealerRepository _dealerRepository;
        private readonly ICompanyApplicationRepository _companyApplicationRepository;
        private readonly IUserCompanyRepository _userCompanyRepository;
        private readonly IDeletionLogRepository _deletionLogRepository;
        private readonly IMcpCallLogRepository _mcpCallLogRepository;
        private readonly IAiConsumoMensileRepository _aiConsumoMensileRepository;

        public MonitoringService(IMapper mapper,
                                 UserManager<ApplicationUser> userManager,
                                 IAspNetUsersRepository aspNetUsersRepository,
                                 IOptions<JwtParameter> jwtParameter,
                                 IHttpContextAccessor httpContextAccessor,
                                 IConfiguration configuration,
                                 IMonAccessEventRepository access,
                                 IMonUsageEventRepository usage,
                                 IMonUsageDailyRepository daily,
                                 IMonAssistantEventRepository assistant,
                                 IMonAiCallEventRepository aiCalls,
                                 IMonAiUsageDailyRepository aiDaily,
                                 IMonApiStatRepository api,
                                 IMonErrorGroupRepository errors,
                                 IMonJobRunRepository jobs,
                                 IMonAuditEventRepository audit,
                                 ICompanyRepository companyRepository,
                                 IFinancialAdvisorRepository financialAdvisorRepository,
                                 IDealerRepository dealerRepository,
                                 ICompanyApplicationRepository companyApplicationRepository,
                                 IUserCompanyRepository userCompanyRepository,
                                 IDeletionLogRepository deletionLogRepository,
                                 IMcpCallLogRepository mcpCallLogRepository,
                                 IAiConsumoMensileRepository aiConsumoMensileRepository)
            : base(mapper, userManager, aspNetUsersRepository, jwtParameter, configuration, httpContextAccessor)
        {
            _access = access;
            _usage = usage;
            _daily = daily;
            _assistant = assistant;
            _aiCalls = aiCalls;
            _aiDaily = aiDaily;
            _api = api;
            _errors = errors;
            _jobs = jobs;
            _audit = audit;
            _companyRepository = companyRepository;
            _financialAdvisorRepository = financialAdvisorRepository;
            _dealerRepository = dealerRepository;
            _companyApplicationRepository = companyApplicationRepository;
            _userCompanyRepository = userCompanyRepository;
            _deletionLogRepository = deletionLogRepository;
            _mcpCallLogRepository = mcpCallLogRepository;
            _aiConsumoMensileRepository = aiConsumoMensileRepository;
        }

        // =========================================================================================
        // Raccolta dal client
        // =========================================================================================

        public virtual async Task<GenericResult<MonitoringTrackOutModel>> MonitoringTrack(GenericRequest<MonitoringTrackInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await Task.CompletedTask;
                var dati = model.Data;
                if (dati?.Events == null || dati.Events.Count == 0 || string.IsNullOrEmpty(CurrentUserId))
                    return new MonitoringTrackOutModel();

                var http = _httpContextAccessor.HttpContext;
                var (device, browser) = MonitorQueue.Device(http?.Request.Headers.UserAgent.ToString());
                string canale = string.Equals(dati.Display, "standalone", StringComparison.OrdinalIgnoreCase) ? "app" : "web";
                int? idCompany = int.TryParse(CurrentCompany, out var c) ? c : null;
                bool escluso = !string.Equals(UserIdFirstConnection, CurrentUserId, StringComparison.Ordinal);
                var adesso = DateTime.Now;

                foreach (var e in dati.Events.Take(200))
                {
                    // ora dell'evento (anche se arriva in ritardo, es. dal telefono senza rete), al massimo 7 giorni indietro
                    var quando = e.At.HasValue ? (e.At.Value.Kind == DateTimeKind.Utc ? e.At.Value.ToLocalTime() : e.At.Value) : adesso;
                    if (quando > adesso || quando < adesso.AddDays(-7)) quando = adesso;

                    switch ((e.Type ?? string.Empty).ToLowerInvariant())
                    {
                        case "page":
                            MonitorQueue.Usage(new Mon_UsageEvent
                            {
                                Data = quando,
                                IdAspNetUsers = CurrentUserId,
                                IdCompany = idCompany,
                                Application = e.Application is int a && Enum.IsDefined(typeof(ApplicationType), a) ? a : null,
                                Type = MonUsageType.Page,
                                Code = MonitorQueue.NormalizeRoute(e.Route),
                                Device = device,
                                Channel = canale,
                                Excluded = escluso
                            });
                            break;

                        case "logout":
                            var ev = MonitorQueue.AccessFrom(http, MonAccessType.Logout);
                            ev.Data = quando;
                            ev.IdAspNetUsers = CurrentUserId;
                            ev.IdAspNetUsersLogin = UserIdFirstConnection;
                            ev.IdCompany = idCompany;
                            ev.Channel = canale;
                            MonitorQueue.Access(ev);
                            break;

                        case "error":
                            var messaggio = MonitorQueue.Cut(LogSanitizer.MaskText(e.Message), 1000);
                            var firma = string.IsNullOrWhiteSpace(e.Signature) ? messaggio : e.Signature;
                            if (string.IsNullOrWhiteSpace(firma)) break;
                            MonitorQueue.Error(new Mon_ErrorGroup
                            {
                                Source = MonErrorSource.Client,
                                Signature = MonitorQueue.Cut(LogSanitizer.MaskText(firma), 300)!,
                                Message = messaggio,
                                Page = MonitorQueue.NormalizeRoute(e.Route),
                                FirstSeen = quando,
                                LastSeen = quando,
                                Count = 1,
                                LastIdCompany = idCompany,
                                Version = MonitorQueue.Cut(dati.Version, 40)
                            });
                            break;
                    }
                }
                return new MonitoringTrackOutModel();
            }, isSubProcess);
        }

        // =========================================================================================
        // Filtri
        // =========================================================================================

        public virtual async Task<GenericResult<MonitoringFiltersOutModel>> MonitoringFilters(GenericRequest<MonitoringFiltersInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await SoloMonitoraggio();
                var dealers = await _dealerRepository.FindAll(x => true).AsNoTracking().ToListAsync();
                var studi = await _financialAdvisorRepository.FindAll(x => true).AsNoTracking().ToListAsync();
                var aziende = await _companyRepository.FindAll(x => true).AsNoTracking().ToListAsync();
                return new MonitoringFiltersOutModel
                {
                    Dealers = dealers.Select(d => new MonitoringLookupItem { Id = d.Id, Name = d.Descrizione ?? $"#{d.Id}" }).OrderBy(x => x.Name).ToList(),
                    FinancialAdvisors = studi.Select(f => new MonitoringLookupItem { Id = f.Id, Name = f.Descrizione ?? $"#{f.Id}", IdParent = f.IdDealer }).OrderBy(x => x.Name).ToList(),
                    Companies = aziende.Select(a => new MonitoringLookupItem { Id = a.Id, Name = a.Descrizione ?? $"#{a.Id}", IdParent = a.IdFinancialAdvisor }).OrderBy(x => x.Name).ToList(),
                    Applications = Enum.GetValues<ApplicationType>().Where(a => a.IsActivatable() && a != ApplicationType.Moke).Select(a => (int)a).ToList()
                };
            }, isSubProcess);
        }

        // =========================================================================================
        // Riepilogo
        // =========================================================================================

        public virtual async Task<GenericResult<MonitoringSummaryOutModel>> MonitoringSummary(GenericRequest<MonitoringSummaryInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await SoloMonitoraggio();
                var f = await Contesto(model.Data?.Filter);
                var prima = f.Precedente();

                var giorni = await Giornaliero(f);
                var giorniPrima = await Giornaliero(prima);
                var loginF = await Login(f);
                var loginPrima = await Login(prima);

                var retVal = new MonitoringSummaryOutModel { From = f.From, To = f.ToEx.AddDays(-1) };
                retVal.Kpi.Add(Kpi("activeUsers", await UtentiDistinti(f), await UtentiDistinti(prima)));
                retVal.Kpi.Add(Kpi("activeCompanies", AziendeAttive(giorni, loginF), AziendeAttive(giorniPrima, loginPrima)));
                retVal.Kpi.Add(Kpi("logins", loginF.Count(l => l.Type == MonAccessType.Login), loginPrima.Count(l => l.Type == MonAccessType.Login)));
                retVal.Kpi.Add(Kpi("failedLogins", loginF.Count(l => l.Type == MonAccessType.LoginFailed), loginPrima.Count(l => l.Type == MonAccessType.LoginFailed)));
                retVal.Kpi.Add(Kpi("pageViews", giorni.Where(g => g.Type == MonUsageType.Page).Sum(g => (long)g.Events), giorniPrima.Where(g => g.Type == MonUsageType.Page).Sum(g => (long)g.Events)));
                retVal.Kpi.Add(Kpi("operations", giorni.Where(g => g.Type == MonUsageType.Function).Sum(g => (long)g.Events), giorniPrima.Where(g => g.Type == MonUsageType.Function).Sum(g => (long)g.Events)));
                retVal.Kpi.Add(Kpi("assistantCommands", await ComandiAssistente(f), await ComandiAssistente(prima)));
                retVal.Kpi.Add(Kpi("errors", await ErroriApi(f), await ErroriApi(prima)));

                // andamento giornaliero: utenti distinti (eventi singoli), eventi, login
                var utentiGiorno = await UtentiPerGiorno(f);
                for (var d = f.From; d < f.ToEx; d = d.AddDays(1))
                    retVal.Trend.Add(new MonitoringDay
                    {
                        Day = d,
                        Users = utentiGiorno.TryGetValue(d, out var u) ? u : 0,
                        Events = giorni.Where(g => g.Day == d).Sum(g => (long)g.Events),
                        Logins = loginF.Count(l => l.Type == MonAccessType.Login && l.Data.Date == d)
                    });

                var righe = await RigheAziende(f, giorni, loginF);
                retVal.TopCompanies = righe.Where(r => r.Events > 0 || r.Logins > 0).OrderByDescending(r => r.Events).ThenByDescending(r => r.Logins).Take(10).ToList();
                retVal.InactiveCompanies = righe.Where(r => r.ActiveApplications.Count > 0 && (r.DaysInactive == null || r.DaysInactive >= 14))
                                                .OrderByDescending(r => r.DaysInactive ?? int.MaxValue).Take(20).ToList();
                retVal.Applications = PerApplicativo(giorni);
                retVal.OnlineNow = f.Aziende == null ? MonitorQueue.OnlineUsers
                                 : MonitorQueue.OnlineByCompany().Where(o => f.Aziende.Contains(o.Key)).Sum(o => o.Value);
                return retVal;
            }, isSubProcess);
        }

        // =========================================================================================
        // Utilizzo
        // =========================================================================================

        public virtual async Task<GenericResult<MonitoringUsageOutModel>> MonitoringUsage(GenericRequest<MonitoringUsageInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await SoloMonitoraggio();
                var f = await Contesto(model.Data?.Filter);
                var giorni = await Giornaliero(f);
                var login = await Login(f);
                var retVal = new MonitoringUsageOutModel
                {
                    Applications = PerApplicativo(giorni),
                    Pages = Gruppi(giorni.Where(g => g.Type == MonUsageType.Page), g => g.Code).Take(40).ToList(),
                    Functions = Gruppi(giorni.Where(g => g.Type == MonUsageType.Function), g => g.Code).Take(40).ToList(),
                    Devices = Gruppi(giorni, g => ((int)g.Device).ToString()),
                    Channels = Gruppi(giorni, g => g.Channel ?? "web"),
                    Roles = Gruppi(giorni, g => g.Role ?? "-"),
                    Weekdays = Enumerable.Range(0, 7).Select(i => new MonitoringCount
                    {
                        Key = i.ToString(),
                        Value = giorni.Where(g => (int)g.Day.DayOfWeek == i).Sum(g => (long)g.Events)
                    }).ToList()
                };

                // ore del giorno: dagli eventi singoli (non esistono nell'aggregato)
                var ore = await Grezzi(f).GroupBy(e => e.Data.Hour).Select(g => new { Ora = g.Key, N = g.LongCount() }).ToListAsync();
                retVal.Hours = Enumerable.Range(0, 24).Select(h => new MonitoringCount { Key = h.ToString(), Value = ore.FirstOrDefault(o => o.Ora == h)?.N ?? 0 }).ToList();

                retVal.Companies = (await RigheAziende(f, giorni, login)).OrderByDescending(r => r.Events).ToList();
                retVal.AiUsage = await UtilizzoAi(f);

                // licenze attive senza utilizzo nel periodo (pagine dell'applicativo)
                var usati = giorni.Where(g => g.Application != null && g.IdCompany != null)
                                  .Select(g => (g.IdCompany!.Value, g.Application!.Value)).ToHashSet();
                var attivi = await ApplicativiAttivi(f);
                retVal.UnusedLicenses = attivi.Where(a => !usati.Contains((a.IdCompany, (int)a.ApplicationType)))
                    .Select(a => new MonitoringUnusedLicense
                    {
                        IdCompany = a.IdCompany,
                        Company = f.NomeAzienda(a.IdCompany),
                        Application = (int)a.ApplicationType,
                        ActivationDate = a.ActivationDate
                    })
                    .OrderBy(a => a.Company).ThenBy(a => a.Application).Take(MaxRighe).ToList();
                return retVal;
            }, isSubProcess);
        }

        // =========================================================================================
        // Accessi
        // =========================================================================================

        public virtual async Task<GenericResult<MonitoringAccessOutModel>> MonitoringAccess(GenericRequest<MonitoringAccessInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await SoloMonitoraggio();
                var f = await Contesto(model.Data?.Filter);
                var tutti = await Login(f);
                var retVal = new MonitoringAccessOutModel();

                retVal.Kpi.Add(Kpi("logins", tutti.Count(x => x.Type == MonAccessType.Login), 0));
                retVal.Kpi.Add(Kpi("failedLogins", tutti.Count(x => x.Type == MonAccessType.LoginFailed), 0));
                retVal.Kpi.Add(Kpi("users", tutti.Where(x => x.Type == MonAccessType.Login && x.IdAspNetUsers != null).Select(x => x.IdAspNetUsers).Distinct().Count(), 0));
                retVal.Kpi.Add(Kpi("impersonations", tutti.Count(x => x.Type == MonAccessType.ImpersonateStart), 0));

                var elenco = model.Data?.Type is int t ? tutti.Where(x => (int)x.Type == t).ToList() : tutti;
                retVal.Truncated = elenco.Count > MaxRighe;

                // nomi degli utenti del login (per "lavora come")
                var idLogin = elenco.Take(MaxRighe).Where(x => x.IdAspNetUsersLogin != null && x.IdAspNetUsersLogin != x.IdAspNetUsers)
                                    .Select(x => x.IdAspNetUsersLogin!).Distinct().ToList();
                var nomiLogin = await _aspNetUsersRepository.FindAll(u => idLogin.Contains(u.Id)).AsNoTracking()
                                    .Select(u => new { u.Id, u.UserName }).ToDictionaryAsync(u => u.Id, u => u.UserName);

                retVal.Events = elenco.OrderByDescending(x => x.Data).Take(MaxRighe).Select(x => new MonitoringAccessRow
                {
                    Id = x.Id,
                    Data = x.Data,
                    Type = (int)x.Type,
                    UserName = x.UserName,
                    UserNameLogin = x.IdAspNetUsersLogin != null && x.IdAspNetUsersLogin != x.IdAspNetUsers && nomiLogin.TryGetValue(x.IdAspNetUsersLogin, out var n) ? n : null,
                    Company = x.IdCompany is int c ? f.NomeAzienda(c) : null,
                    Reason = x.Reason,
                    Ip = x.Ip,
                    Device = (int)x.Device,
                    Browser = x.Browser,
                    Channel = x.Channel
                }).ToList();

                var falliti = tutti.Where(x => x.Type == MonAccessType.LoginFailed).ToList();
                retVal.FailedByUser = Gruppi(falliti, x => x.UserName ?? "-").Take(20).ToList();
                retVal.FailedByIp = Gruppi(falliti, x => x.Ip ?? "-").Take(20).ToList();
                retVal.Devices = Gruppi(tutti.Where(x => x.Type == MonAccessType.Login), x => $"{(int)x.Device}|{x.Browser}").Take(20).ToList();

                // utenti delle aziende mai entrati da quando c'e' il monitoraggio (creati da almeno 7 giorni)
                var limite = DateTime.Now.AddDays(-7);
                var utentiAzienda = await _userCompanyRepository.FindAll(x => true).AsNoTracking().Select(x => new { x.IdAspNetUsers, x.IdCompany }).ToListAsync();
                if (f.Aziende != null)
                    utentiAzienda = utentiAzienda.Where(x => f.Aziende.Contains(x.IdCompany)).ToList();
                var idUtenti = utentiAzienda.Select(x => x.IdAspNetUsers).Distinct().ToList();
                var mai = await _aspNetUsersRepository.FindAll(u => idUtenti.Contains(u.Id) && u.LastAccessAt == null && (u.CreationDate == null || u.CreationDate < limite))
                                .AsNoTracking().Select(u => new { u.Id, u.UserName, u.CreationDate }).Take(MaxRighe).ToListAsync();
                retVal.NeverLogged = mai.Select(u => new MonitoringNeverLogged
                {
                    UserName = u.UserName ?? u.Id,
                    CreationDate = u.CreationDate,
                    Company = utentiAzienda.FirstOrDefault(x => x.IdAspNetUsers == u.Id) is { } uc ? f.NomeAzienda(uc.IdCompany) : null
                }).OrderBy(u => u.Company).ThenBy(u => u.UserName).ToList();
                return retVal;
            }, isSubProcess);
        }

        // =========================================================================================
        // Assistente e MCP
        // =========================================================================================

        public virtual async Task<GenericResult<MonitoringAssistantOutModel>> MonitoringAssistant(GenericRequest<MonitoringAssistantInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await SoloMonitoraggio();
                var f = await Contesto(model.Data?.Filter);
                var eventi = await Assistente(f).ToListAsync();
                var prima = await Assistente(f.Precedente()).CountAsync(e => e.Understood);
                var capiti = eventi.Where(e => e.Understood).ToList();

                var retVal = new MonitoringAssistantOutModel();
                retVal.Kpi.Add(Kpi("commands", capiti.Count, prima));
                retVal.Kpi.Add(Kpi("notUnderstood", eventi.Count(e => !e.Understood), 0));
                retVal.Kpi.Add(Kpi("failed", capiti.Count(e => !e.Success), 0));
                retVal.Kpi.Add(Kpi("voice", eventi.Count(e => e.Channel == "voice"), 0));
                retVal.Kpi.Add(Kpi("avgMs", capiti.Count == 0 ? 0 : (long)capiti.Average(e => e.DurationMs), 0));
                retVal.Kpi.Add(Kpi("companies", eventi.Where(e => e.IdCompany != null).Select(e => e.IdCompany).Distinct().Count(), 0));

                retVal.Intents = capiti.GroupBy(e => e.Intent ?? "-")
                    .Select(g => new MonitoringCount { Key = g.Key, Value = g.Count(), Value2 = g.Count(x => !x.Success) })
                    .OrderByDescending(x => x.Value).Take(40).ToList();
                retVal.Companies = Gruppi(eventi.Where(e => e.IdCompany != null), e => e.IdCompany!.Value.ToString())
                    .Select(x => { x.Label = f.NomeAzienda(int.Parse(x.Key)); return x; }).Take(30).ToList();
                retVal.Channels = Gruppi(eventi, e => e.Channel ?? "text");
                retVal.Phrases = eventi.Where(e => !e.Understood).OrderByDescending(e => e.Data).Take(100).Select(e => new MonitoringPhrase
                {
                    Data = e.Data,
                    Company = e.IdCompany is int c ? f.NomeAzienda(c) : null,
                    Page = e.Page,
                    Phrase = e.Phrase,
                    Channel = e.Channel
                }).ToList();

                // client AI esterni (MCP): chiamate per strumento
                var mcp = _mcpCallLogRepository.FindAll(x => x.Data >= f.From && x.Data < f.ToEx).AsNoTracking();
                if (f.Aziende != null)
                {
                    var aziende = f.Aziende;
                    mcp = mcp.Where(x => x.IdCompany != null && aziende.Contains(x.IdCompany.Value));
                }
                var strumenti = await mcp.GroupBy(x => x.Tool).Select(g => new { g.Key, N = g.LongCount(), Ko = g.LongCount(x => !x.Success) }).ToListAsync();
                retVal.McpTools = strumenti.Select(s => new MonitoringCount { Key = s.Key, Value = s.N, Value2 = s.Ko }).OrderByDescending(s => s.Value).Take(30).ToList();

                // quota del piano: domande contate per azienda nei mesi del periodo
                int daMese = f.From.Year * 100 + f.From.Month, aMese = f.ToEx.AddDays(-1).Year * 100 + f.ToEx.AddDays(-1).Month;
                var quote = await _aiConsumoMensileRepository.FindAll(x => x.Anno * 100 + x.Mese >= daMese && x.Anno * 100 + x.Mese <= aMese)
                                    .AsNoTracking().ToListAsync();
                if (f.Aziende != null) quote = quote.Where(q => f.Aziende.Contains(q.IdCompany)).ToList();
                retVal.QuotaByCompany = quote.GroupBy(q => q.IdCompany)
                    .Select(g => new MonitoringCount { Key = g.Key.ToString(), Label = f.NomeAzienda(g.Key), Value = g.Sum(x => (long)x.Domande) })
                    .OrderByDescending(x => x.Value).Take(30).ToList();
                return retVal;
            }, isSubProcess);
        }

        // =========================================================================================
        // Prestazioni ed errori
        // =========================================================================================

        public virtual async Task<GenericResult<MonitoringPerformanceOutModel>> MonitoringPerformance(GenericRequest<MonitoringPerformanceInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await SoloMonitoraggio();
                var f = await Contesto(model.Data?.Filter);
                var stat = await _api.Query(s => s.Hour >= f.From && s.Hour < f.ToEx).ToListAsync();

                var retVal = new MonitoringPerformanceOutModel();
                long chiamate = stat.Sum(s => (long)s.Calls);
                retVal.Kpi.Add(Kpi("calls", chiamate, 0));
                retVal.Kpi.Add(Kpi("errors5xx", stat.Sum(s => (long)s.Errors5xx), 0));
                retVal.Kpi.Add(Kpi("errors4xx", stat.Sum(s => (long)s.Errors4xx), 0));
                retVal.Kpi.Add(Kpi("slow", stat.Sum(s => (long)s.Slow), 0));
                retVal.Kpi.Add(Kpi("avgMs", chiamate == 0 ? 0 : stat.Sum(s => s.TotalMs) / chiamate, 0));

                retVal.Endpoints = stat.GroupBy(s => s.Endpoint).Select(g =>
                {
                    long n = g.Sum(x => (long)x.Calls);
                    return new MonitoringEndpointRow
                    {
                        Endpoint = g.Key,
                        Calls = n,
                        Errors4xx = g.Sum(x => (long)x.Errors4xx),
                        Errors5xx = g.Sum(x => (long)x.Errors5xx),
                        Slow = g.Sum(x => (long)x.Slow),
                        AvgMs = n == 0 ? 0 : Math.Round((double)g.Sum(x => x.TotalMs) / n, 1),
                        MaxMs = g.Max(x => x.MaxMs)
                    };
                }).OrderByDescending(e => e.Calls).Take(MaxRighe).ToList();

                // andamento: Events = chiamate, Users = errori tecnici, Logins = chiamate lente
                for (var d = f.From; d < f.ToEx; d = d.AddDays(1))
                {
                    var delGiorno = stat.Where(s => s.Hour.Date == d).ToList();
                    retVal.Trend.Add(new MonitoringDay { Day = d, Events = delGiorno.Sum(s => (long)s.Calls), Users = delGiorno.Sum(s => (long)s.Errors5xx), Logins = delGiorno.Sum(s => (long)s.Slow) });
                }

                var errori = _errors.Query(g => g.LastSeen >= f.From && g.FirstSeen < f.ToEx);
                if (f.Aziende != null)
                {
                    var aziende = f.Aziende;
                    errori = errori.Where(g => g.LastIdCompany != null && aziende.Contains(g.LastIdCompany.Value));
                }
                retVal.Errors = (await errori.OrderByDescending(g => g.LastSeen).Take(MaxRighe).ToListAsync()).Select(g => new MonitoringErrorRow
                {
                    Id = g.Id,
                    Source = (int)g.Source,
                    Signature = g.Signature,
                    Message = g.Message,
                    Page = g.Page,
                    FirstSeen = g.FirstSeen,
                    LastSeen = g.LastSeen,
                    Count = g.Count,
                    LastGuid = g.LastGuid,
                    Company = g.LastIdCompany is int c ? f.NomeAzienda(c) : null,
                    Version = g.Version
                }).ToList();
                return retVal;
            }, isSubProcess);
        }

        // =========================================================================================
        // Sistema e job
        // =========================================================================================

        public virtual async Task<GenericResult<MonitoringSystemOutModel>> MonitoringSystem(GenericRequest<MonitoringSystemInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await SoloMonitoraggio();
                var retVal = new MonitoringSystemOutModel
                {
                    Version = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion?.Split('+')[0]
                              ?? Assembly.GetEntryAssembly()?.GetName().Version?.ToString(),
                    Environment = System.Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
                    StartedAt = MonitorQueue.StartedAt,
                    Now = DateTime.Now,
                    QueuePending = MonitorQueue.Pending,
                    QueueDropped = MonitorQueue.Dropped,
                    OnlineUsers = MonitorQueue.OnlineUsers,
                    MemoryMb = Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024)
                };

                // database: una lettura semplice e il suo tempo
                var sw = Stopwatch.StartNew();
                try
                {
                    retVal.Tables.Add(new MonitoringCount { Key = "Mon_AccessEvent", Value = await _access.Query(x => true).LongCountAsync() });
                    retVal.DatabaseOk = true;
                }
                catch
                {
                    retVal.DatabaseOk = false;
                }
                retVal.DatabaseMs = sw.ElapsedMilliseconds;

                if (retVal.DatabaseOk)
                {
                    retVal.Tables.Add(new MonitoringCount { Key = "Mon_UsageEvent", Value = await _usage.Query(x => true).LongCountAsync() });
                    retVal.Tables.Add(new MonitoringCount { Key = "Mon_UsageDaily", Value = await _daily.Query(x => true).LongCountAsync() });
                    retVal.Tables.Add(new MonitoringCount { Key = "Mon_AssistantEvent", Value = await _assistant.Query(x => true).LongCountAsync() });
                    retVal.Tables.Add(new MonitoringCount { Key = "Mon_AiCallEvent", Value = await _aiCalls.Query(x => true).LongCountAsync() });
                    retVal.Tables.Add(new MonitoringCount { Key = "Mon_AiUsageDaily", Value = await _aiDaily.Query(x => true).LongCountAsync() });
                    retVal.Tables.Add(new MonitoringCount { Key = "Mon_ApiStat", Value = await _api.Query(x => true).LongCountAsync() });
                    retVal.Tables.Add(new MonitoringCount { Key = "Mon_ErrorGroup", Value = await _errors.Query(x => true).LongCountAsync() });
                    retVal.Tables.Add(new MonitoringCount { Key = "Mon_JobRun", Value = await _jobs.Query(x => true).LongCountAsync() });
                    retVal.Tables.Add(new MonitoringCount { Key = "Mon_AuditEvent", Value = await _audit.Query(x => true).LongCountAsync() });

                    // job: ultima esecuzione ed esiti degli ultimi 30 giorni
                    var dal = DateTime.Now.AddDays(-30);
                    var esecuzioni = await _jobs.Query(j => j.Start >= dal).ToListAsync();
                    retVal.Jobs = esecuzioni.GroupBy(j => j.Job).Select(g =>
                    {
                        var ultima = g.OrderByDescending(x => x.Start).First();
                        return new MonitoringJobRow
                        {
                            Job = g.Key,
                            LastStart = ultima.Start,
                            LastEnd = ultima.End,
                            LastSuccess = ultima.Success,
                            LastItems = ultima.Items,
                            LastError = ultima.Error,
                            Runs = g.Count(),
                            Failures = g.Count(x => !x.Success)
                        };
                    }).OrderBy(j => j.Job).ToList();

                    var nomi = (await _companyRepository.FindAll(x => true).AsNoTracking().Select(c => new { c.Id, c.Descrizione }).ToListAsync())
                               .ToDictionary(c => c.Id, c => c.Descrizione ?? $"#{c.Id}");
                    retVal.OnlineByCompany = MonitorQueue.OnlineByCompany()
                        .Select(o => new MonitoringCount { Key = o.Key.ToString(), Label = o.Key == 0 ? null : nomi.GetValueOrDefault(o.Key, $"#{o.Key}"), Value = o.Value })
                        .OrderByDescending(o => o.Value).Take(30).ToList();
                }

                try
                {
                    var disco = new DriveInfo(Path.GetPathRoot(AppContext.BaseDirectory) ?? "/");
                    retVal.DiskFreeMb = disco.AvailableFreeSpace / (1024 * 1024);
                    retVal.DiskTotalMb = disco.TotalSize / (1024 * 1024);
                }
                catch
                {
                    // disco non leggibile (permessi): si lascia vuoto
                }

                foreach (var chiave in new[] { "Enabled", "Access", "Usage", "Assistant", "Performance" })
                    retVal.Settings.Add(new MonitoringCount { Key = "Monitoring:" + chiave, Label = _configuration["Monitoring:" + chiave] ?? "true" });
                foreach (var (chiave, predefinito) in MonitorRetention.Defaults)
                    retVal.Settings.Add(new MonitoringCount { Key = "Monitoring:Retention:" + chiave, Value = MonitorRetention.Days(_configuration, chiave, predefinito) });
                return retVal;
            }, isSubProcess);
        }

        // =========================================================================================
        // Operazioni delicate
        // =========================================================================================

        public virtual async Task<GenericResult<MonitoringAuditOutModel>> MonitoringAudit(GenericRequest<MonitoringAuditInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await SoloMonitoraggio();
                var f = await Contesto(model.Data?.Filter);

                var audit = _audit.Query(a => a.Data >= f.From && a.Data < f.ToEx);
                if (f.Aziende != null)
                {
                    var aziende = f.Aziende;
                    audit = audit.Where(a => a.IdCompany != null && aziende.Contains(a.IdCompany.Value));
                }
                var righe = (await audit.OrderByDescending(a => a.Data).Take(MaxRighe + 1).ToListAsync()).Select(a => new MonitoringAuditRow
                {
                    Key = "a" + a.Id,
                    Data = a.Data,
                    Operation = a.Operation,
                    UserNameLogin = a.UserNameLogin,
                    UserName = a.UserName,
                    Company = a.IdCompany is int c ? f.NomeAzienda(c) : null,
                    ObjectType = a.ObjectType,
                    ObjectId = a.ObjectId,
                    Summary = a.Summary
                }).ToList();

                // cancellazioni fisiche (registro gia' esistente, ANALISI_INFRASTRUCTURE_CANCELLAZIONE.md): senza filtro azienda
                if (f.Aziende == null)
                {
                    var cancellazioni = await _deletionLogRepository.FindAll(d => d.Data >= f.From && d.Data < f.ToEx).AsNoTracking()
                                            .OrderByDescending(d => d.Data).Take(MaxRighe + 1).ToListAsync();
                    righe.AddRange(cancellazioni.Select(d => new MonitoringAuditRow
                    {
                        Key = "d" + d.Id,
                        Data = d.Data,
                        Operation = "delete." + d.NodeType.ToString().ToLowerInvariant(),
                        UserName = d.UserName,
                        ObjectType = d.NodeType.ToString(),
                        ObjectId = d.NodeId?.ToString(),
                        Summary = d.Descrizione
                    }));
                }

                var retVal = new MonitoringAuditOutModel
                {
                    Truncated = righe.Count > MaxRighe,
                    Events = righe.OrderByDescending(r => r.Data).Take(MaxRighe).ToList()
                };
                retVal.Operations = Gruppi(righe, r => r.Operation);
                return retVal;
            }, isSubProcess);
        }

        // =========================================================================================
        // Supporto
        // =========================================================================================

        /// <summary>solo SuperUser, PowerAdmin e Admin (ruolo dell'utente corrente)</summary>
        private async Task SoloMonitoraggio()
        {
            var utente = string.IsNullOrEmpty(CurrentUserId) ? null : await _userManager.FindByIdAsync(CurrentUserId);
            var ruoli = utente == null ? new List<string>() : await _userManager.GetRolesAsync(utente);
            if (!ruoli.Any(r => RuoliMonitoraggio.Contains(r)))
                throw new UserMessageException(InfrastructureMessages.Get("MonitoringNotAllowed"));
        }

        /// <summary>filtro risolto: periodo, aziende ammesse (null = tutte), applicativo, nomi delle aziende</summary>
        private sealed class Filtro
        {
            public DateTime From;
            public DateTime ToEx;
            public List<int>? Aziende;
            public int? Applicativo;
            public Dictionary<int, (string Nome, string? Studio, string? Centro)> Nomi = new();

            public string NomeAzienda(int id) => Nomi.TryGetValue(id, out var n) ? n.Nome : $"#{id}";

            /// <summary>periodo precedente della stessa lunghezza</summary>
            public Filtro Precedente()
            {
                var durata = ToEx - From;
                return new Filtro { From = From - durata, ToEx = From, Aziende = Aziende, Applicativo = Applicativo, Nomi = Nomi };
            }
        }

        private async Task<Filtro> Contesto(MonitoringFilterModel? filtro)
        {
            filtro ??= new MonitoringFilterModel();
            var oggi = DateTime.Today;
            var al = (filtro.To ?? oggi).Date;
            var dal = (filtro.From ?? al.AddDays(-29)).Date;
            if (dal > al) (dal, al) = (al, dal);
            if ((al - dal).TotalDays > 731) dal = al.AddDays(-731);

            var aziende = await _companyRepository.FindAll(x => true).AsNoTracking().Select(c => new { c.Id, c.Descrizione, c.IdFinancialAdvisor }).ToListAsync();
            var studi = await _financialAdvisorRepository.FindAll(x => true).AsNoTracking().Select(s => new { s.Id, s.Descrizione, s.IdDealer }).ToListAsync();
            var centri = await _dealerRepository.FindAll(x => true).AsNoTracking().Select(d => new { d.Id, d.Descrizione }).ToListAsync();

            var f = new Filtro { From = dal, ToEx = al.AddDays(1), Applicativo = filtro.Application };
            foreach (var a in aziende)
            {
                var studio = studi.FirstOrDefault(s => s.Id == a.IdFinancialAdvisor);
                var centro = studio == null ? null : centri.FirstOrDefault(d => d.Id == studio.IdDealer);
                f.Nomi[a.Id] = (a.Descrizione ?? $"#{a.Id}", studio?.Descrizione, centro?.Descrizione);
            }

            if (filtro.IdCompany is int idCompany)
                f.Aziende = new List<int> { idCompany };
            else if (filtro.IdFinancialAdvisor is int idStudio)
                f.Aziende = aziende.Where(a => a.IdFinancialAdvisor == idStudio).Select(a => a.Id).ToList();
            else if (filtro.IdDealer is int idCentro)
            {
                var studiCentro = studi.Where(s => s.IdDealer == idCentro).Select(s => s.Id).ToHashSet();
                f.Aziende = aziende.Where(a => studiCentro.Contains(a.IdFinancialAdvisor)).Select(a => a.Id).ToList();
            }
            return f;
        }

        /// <summary>eventi d'uso singoli del filtro (esclusi quelli del SuperUser e in "lavora come")</summary>
        private IQueryable<Mon_UsageEvent> Grezzi(Filtro f)
        {
            var q = _usage.Query(e => e.Data >= f.From && e.Data < f.ToEx && !e.Excluded);
            if (f.Aziende != null)
            {
                var aziende = f.Aziende;
                q = q.Where(e => e.IdCompany != null && aziende.Contains(e.IdCompany.Value));
            }
            if (f.Applicativo is int app)
                q = q.Where(e => e.Application == app);
            return q;
        }

        /// <summary>aggregato giornaliero del periodo: tabella per i giorni passati, eventi singoli per oggi</summary>
        private async Task<List<Mon_UsageDaily>> Giornaliero(Filtro f)
        {
            var oggi = DateTime.Today;
            var q = _daily.Query(d => d.Day >= f.From && d.Day < f.ToEx && d.Day < oggi);
            if (f.Aziende != null)
            {
                var aziende = f.Aziende;
                q = q.Where(d => d.IdCompany != null && aziende.Contains(d.IdCompany.Value));
            }
            if (f.Applicativo is int app)
                q = q.Where(d => d.Application == app);
            var righe = await q.ToListAsync();

            if (f.ToEx > oggi)
            {
                var dioggi = new Filtro { From = oggi > f.From ? oggi : f.From, ToEx = f.ToEx, Aziende = f.Aziende, Applicativo = f.Applicativo };
                var oggiRighe = await Grezzi(dioggi)
                    .GroupBy(e => new { e.IdCompany, e.Application, e.Type, e.Code, e.Role, e.Device, e.Channel })
                    .Select(g => new Mon_UsageDaily
                    {
                        Day = oggi,
                        IdCompany = g.Key.IdCompany,
                        Application = g.Key.Application,
                        Type = g.Key.Type,
                        Code = g.Key.Code,
                        Role = g.Key.Role,
                        Device = g.Key.Device,
                        Channel = g.Key.Channel,
                        Events = g.Count(),
                        Users = g.Select(x => x.IdAspNetUsers).Distinct().Count()
                    }).ToListAsync();
                righe.AddRange(oggiRighe);
            }
            return righe;
        }

        /// <summary>
        /// utilizzo AI del periodo: aggregato giornaliero per i giorni passati, chiamate singole per oggi. Il filtro applicativo
        /// non si applica (le chiamate AI non sono legate a un applicativo); il filtro azienda si'. Nessun dettaglio per persona (D7).
        /// </summary>
        private async Task<MonitoringAiUsage> UtilizzoAi(Filtro f)
        {
            var oggi = DateTime.Today;
            var q = _aiDaily.Query(d => d.Day >= f.From && d.Day < f.ToEx && d.Day < oggi);
            if (f.Aziende != null)
            {
                var aziende = f.Aziende;
                q = q.Where(d => d.IdCompany != null && aziende.Contains(d.IdCompany.Value));
            }
            var righe = await q.ToListAsync();

            if (f.ToEx > oggi)
            {
                var dal = oggi > f.From ? oggi : f.From;
                var al = f.ToEx;
                var qo = _aiCalls.Query(e => e.Data >= dal && e.Data < al);
                if (f.Aziende != null)
                {
                    var aziende = f.Aziende;
                    qo = qo.Where(e => e.IdCompany != null && aziende.Contains(e.IdCompany.Value));
                }
                var oggiRighe = await qo.GroupBy(e => new { e.IdCompany, e.Provider, e.Model, e.Kind })
                    .Select(g => new Mon_AiUsageDaily
                    {
                        Day = oggi,
                        IdCompany = g.Key.IdCompany,
                        Provider = g.Key.Provider,
                        Model = g.Key.Model,
                        Kind = g.Key.Kind,
                        Calls = g.Count(),
                        Errors = g.Count(x => !x.Success),
                        TokenIn = g.Sum(x => (long)(x.TokenIn ?? 0)),
                        TokenOut = g.Sum(x => (long)(x.TokenOut ?? 0))
                    }).ToListAsync();
                righe.AddRange(oggiRighe);
            }

            var retVal = new MonitoringAiUsage
            {
                Models = righe.GroupBy(r => (r.Provider, r.Model, r.Kind))
                    .Select(g => new MonitoringAiModelRow
                    {
                        Provider = g.Key.Provider,
                        Model = g.Key.Model,
                        Kind = (int)g.Key.Kind,
                        Calls = g.Sum(x => (long)x.Calls),
                        Errors = g.Sum(x => (long)x.Errors),
                        TokenIn = g.Sum(x => x.TokenIn),
                        TokenOut = g.Sum(x => x.TokenOut)
                    })
                    .OrderByDescending(m => m.TokenIn + m.TokenOut).ThenByDescending(m => m.Calls).ToList(),
                Companies = righe.GroupBy(r => r.IdCompany)
                    .Select(g => new MonitoringAiCompanyRow
                    {
                        IdCompany = g.Key,
                        Company = g.Key is int c ? f.NomeAzienda(c) : null,
                        ChatCalls = g.Where(x => x.Kind == MonAiKind.Chat).Sum(x => (long)x.Calls),
                        VisionCalls = g.Where(x => x.Kind == MonAiKind.Vision).Sum(x => (long)x.Calls),
                        Errors = g.Sum(x => (long)x.Errors),
                        TokenIn = g.Sum(x => x.TokenIn),
                        TokenOut = g.Sum(x => x.TokenOut)
                    })
                    .OrderByDescending(c => c.TokenIn + c.TokenOut).ThenByDescending(c => c.ChatCalls + c.VisionCalls).ToList()
            };
            return retVal;
        }

        private async Task<List<Mon_AccessEvent>> Login(Filtro f)
        {
            var q = _access.Query(e => e.Data >= f.From && e.Data < f.ToEx);
            if (f.Aziende != null)
            {
                var aziende = f.Aziende;
                q = q.Where(e => e.IdCompany != null && aziende.Contains(e.IdCompany.Value));
            }
            return await q.OrderByDescending(e => e.Data).Take(20000).ToListAsync();
        }

        private async Task<long> UtentiDistinti(Filtro f)
            => await Grezzi(f).Where(e => e.IdAspNetUsers != null).Select(e => e.IdAspNetUsers).Distinct().LongCountAsync();

        private async Task<Dictionary<DateTime, long>> UtentiPerGiorno(Filtro f)
        {
            var righe = await Grezzi(f).Where(e => e.IdAspNetUsers != null)
                .GroupBy(e => e.Data.Date).Select(g => new { Giorno = g.Key, N = g.Select(x => x.IdAspNetUsers).Distinct().LongCount() }).ToListAsync();
            return righe.ToDictionary(r => r.Giorno, r => r.N);
        }

        private static long AziendeAttive(List<Mon_UsageDaily> giorni, List<Mon_AccessEvent> login)
            => giorni.Where(g => g.IdCompany != null).Select(g => g.IdCompany!.Value)
                     .Union(login.Where(l => l.Type == MonAccessType.Login && l.IdCompany != null).Select(l => l.IdCompany!.Value))
                     .Distinct().LongCount();

        private IQueryable<Mon_AssistantEvent> Assistente(Filtro f)
        {
            var q = _assistant.Query(e => e.Data >= f.From && e.Data < f.ToEx && !e.Excluded);
            if (f.Aziende != null)
            {
                var aziende = f.Aziende;
                q = q.Where(e => e.IdCompany != null && aziende.Contains(e.IdCompany.Value));
            }
            return q;
        }

        private async Task<long> ComandiAssistente(Filtro f) => await Assistente(f).LongCountAsync(e => e.Understood);

        private async Task<long> ErroriApi(Filtro f)
            => await _api.Query(s => s.Hour >= f.From && s.Hour < f.ToEx).SumAsync(s => (long)s.Errors5xx);

        private async Task<List<data.Entities.Public.CompanyApplication>> ApplicativiAttivi(Filtro f)
        {
            var attivi = await _companyApplicationRepository.FindAll(a => a.Active).AsNoTracking().ToListAsync();
            attivi = attivi.Where(a => a.ApplicationType.IsActivatable() && a.ApplicationType != ApplicationType.Moke).ToList();
            if (f.Aziende != null) attivi = attivi.Where(a => f.Aziende.Contains(a.IdCompany)).ToList();
            if (f.Applicativo is int app) attivi = attivi.Where(a => (int)a.ApplicationType == app).ToList();
            return attivi;
        }

        /// <summary>una riga per azienda del filtro: utenti, eventi, login, ultima attivita', applicativi attivi e usati</summary>
        private async Task<List<MonitoringCompanyRow>> RigheAziende(Filtro f, List<Mon_UsageDaily> giorni, List<Mon_AccessEvent> login)
        {
            var ids = f.Aziende ?? f.Nomi.Keys.ToList();
            var attivi = (await ApplicativiAttivi(new Filtro { Aziende = f.Aziende })).GroupBy(a => a.IdCompany)
                         .ToDictionary(g => g.Key, g => g.Select(a => (int)a.ApplicationType).Distinct().OrderBy(a => a).ToList());

            var utenti = (await Grezzi(f).Where(e => e.IdCompany != null && e.IdAspNetUsers != null)
                            .GroupBy(e => e.IdCompany!.Value).Select(g => new { Id = g.Key, N = g.Select(x => x.IdAspNetUsers).Distinct().LongCount() }).ToListAsync())
                         .ToDictionary(x => x.Id, x => x.N);

            // ultima attivita': anche prima del periodo (ultimi 365 giorni), da aggregato, eventi di oggi e login
            var daUnAnno = DateTime.Today.AddDays(-365);
            var ultimeD = (await _daily.Query(d => d.Day >= daUnAnno && d.IdCompany != null).GroupBy(d => d.IdCompany!.Value)
                            .Select(g => new { Id = g.Key, Ultimo = g.Max(x => x.Day) }).ToListAsync()).ToDictionary(x => x.Id, x => x.Ultimo);
            var oggi = DateTime.Today;
            var ultimeOggi = (await _usage.Query(e => e.Data >= oggi && e.IdCompany != null && !e.Excluded).GroupBy(e => e.IdCompany!.Value)
                            .Select(g => new { Id = g.Key, Ultimo = g.Max(x => x.Data) }).ToListAsync()).ToDictionary(x => x.Id, x => x.Ultimo);
            var ultimiLogin = (await _access.Query(e => e.Data >= daUnAnno && e.Type == MonAccessType.Login && e.IdCompany != null).GroupBy(e => e.IdCompany!.Value)
                            .Select(g => new { Id = g.Key, Ultimo = g.Max(x => x.Data) }).ToListAsync()).ToDictionary(x => x.Id, x => x.Ultimo);
            var online = MonitorQueue.OnlineByCompany();

            return ids.Select(id =>
            {
                var date = new[] { ultimeD.TryGetValue(id, out var a) ? a : (DateTime?)null,
                                   ultimeOggi.TryGetValue(id, out var b) ? b : null,
                                   ultimiLogin.TryGetValue(id, out var c) ? c : null }.Where(d => d != null).ToList();
                DateTime? ultima = date.Count == 0 ? null : date.Max();
                var nome = f.Nomi.TryGetValue(id, out var n) ? n : ($"#{id}", null, null);
                return new MonitoringCompanyRow
                {
                    IdCompany = id,
                    Company = nome.Nome,
                    FinancialAdvisor = nome.Studio,
                    Dealer = nome.Centro,
                    Users = utenti.GetValueOrDefault(id),
                    Events = giorni.Where(g => g.IdCompany == id).Sum(g => (long)g.Events),
                    Logins = login.Count(l => l.Type == MonAccessType.Login && l.IdCompany == id),
                    LastActivity = ultima,
                    DaysInactive = ultima == null ? null : (int)(DateTime.Today - ultima.Value.Date).TotalDays,
                    ActiveApplications = attivi.GetValueOrDefault(id) ?? new List<int>(),
                    UsedApplications = giorni.Where(g => g.IdCompany == id && g.Application != null).Select(g => g.Application!.Value).Distinct().OrderBy(x => x).ToList(),
                    Online = online.GetValueOrDefault(id)
                };
            }).ToList();
        }

        private static List<MonitoringCount> PerApplicativo(List<Mon_UsageDaily> giorni)
        {
            long totale = giorni.Where(g => g.Type == MonUsageType.Page).Sum(g => (long)g.Events);
            return giorni.Where(g => g.Type == MonUsageType.Page)
                .GroupBy(g => g.Application?.ToString() ?? "0")
                .Select(g => new MonitoringCount
                {
                    Key = g.Key,
                    Value = g.Sum(x => (long)x.Events),
                    Value2 = g.Select(x => x.IdCompany).Distinct().Count(),
                    Percent = totale == 0 ? 0 : Math.Round(100.0 * g.Sum(x => x.Events) / totale, 1)
                })
                .OrderByDescending(x => x.Value).ToList();
        }

        /// <summary>conteggio per chiave, con percentuale; per l'aggregato Value = eventi e Value2 = somma degli utenti giornalieri</summary>
        private static List<MonitoringCount> Gruppi<T>(IEnumerable<T> righe, Func<T, string> chiave)
        {
            var lista = righe.ToList();
            Func<T, long> peso = x => x is Mon_UsageDaily d ? d.Events : 1;
            Func<T, long> peso2 = x => x is Mon_UsageDaily d ? d.Users : 0;
            long totale = lista.Sum(peso);
            return lista.GroupBy(chiave)
                .Select(g => new MonitoringCount
                {
                    Key = g.Key,
                    Value = g.Sum(peso),
                    Value2 = g.Sum(peso2),
                    Percent = totale == 0 ? 0 : Math.Round(100.0 * g.Sum(peso) / totale, 1)
                })
                .OrderByDescending(x => x.Value).ToList();
        }

        private static MonitoringKpi Kpi(string chiave, long valore, long precedente) => new() { Key = chiave, Value = valore, Previous = precedente };
    }

    /// <summary>giorni di conservazione (Monitoring:Retention:*), condivisi tra vista Sistema e servizio di pulizia</summary>
    public static class MonitorRetention
    {
        public static readonly (string Key, int Days)[] Defaults =
        {
            ("Usage", 90), ("Access", 365), ("Assistant", 90), ("Errors", 90), ("Api", 90), ("Jobs", 90), ("Audit", 730), ("AiCalls", 90), ("Daily", 730)
        };

        public static int Days(IConfiguration configuration, string key, int fallback)
            => int.TryParse(configuration["Monitoring:Retention:" + key], out var n) && n > 0 ? n : fallback;
    }

    public interface IMonitoringService : IServiceBase
    {
        Task<GenericResult<MonitoringTrackOutModel>> MonitoringTrack(GenericRequest<MonitoringTrackInModel> model, Boolean isSubProcess);
        Task<GenericResult<MonitoringFiltersOutModel>> MonitoringFilters(GenericRequest<MonitoringFiltersInModel> model, Boolean isSubProcess);
        Task<GenericResult<MonitoringSummaryOutModel>> MonitoringSummary(GenericRequest<MonitoringSummaryInModel> model, Boolean isSubProcess);
        Task<GenericResult<MonitoringUsageOutModel>> MonitoringUsage(GenericRequest<MonitoringUsageInModel> model, Boolean isSubProcess);
        Task<GenericResult<MonitoringAccessOutModel>> MonitoringAccess(GenericRequest<MonitoringAccessInModel> model, Boolean isSubProcess);
        Task<GenericResult<MonitoringAssistantOutModel>> MonitoringAssistant(GenericRequest<MonitoringAssistantInModel> model, Boolean isSubProcess);
        Task<GenericResult<MonitoringPerformanceOutModel>> MonitoringPerformance(GenericRequest<MonitoringPerformanceInModel> model, Boolean isSubProcess);
        Task<GenericResult<MonitoringSystemOutModel>> MonitoringSystem(GenericRequest<MonitoringSystemInModel> model, Boolean isSubProcess);
        Task<GenericResult<MonitoringAuditOutModel>> MonitoringAudit(GenericRequest<MonitoringAuditInModel> model, Boolean isSubProcess);
    }
}
