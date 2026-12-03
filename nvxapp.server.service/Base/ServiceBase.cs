using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Infrastructure.Tenancy;
using nvxapp.server.data.Localization;
using nvxapp.server.data.Interfaces;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Helpers;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;
using Serilog;
using Serilog.Events;
using System.Security.Claims;

namespace nvxapp.server.Base
{

    public class ServiceBase : IServiceBase 
    {
        protected readonly IMapper _mapper;
        protected readonly UserManager<ApplicationUser> _userManager;
        protected readonly IAspNetUsersRepository _aspNetUsersRepository;
        protected readonly JwtParameter _jwtParameter;
        protected readonly IHttpContextAccessor _httpContextAccessor;
        protected readonly IConfiguration _configuration;
        // Serve per forzare le proprietà contenute nel token http
        // i modo da poterle salvare ed usare quando il contesto http non è disponibile
        // es.hangfire
        public TokenProperty? tokenProperty { get; set; } = null;

        // Task.Delay(0) termina subito: con valori > 0 ogni chiamata (anche annidata) attendeva ~15 ms (risoluzione del timer di Windows)
        public const int DelayAsyncMethod = 0;



        public ServiceBase(
                          IMapper mapper,
                          UserManager<ApplicationUser> userManager,
                          IAspNetUsersRepository aspNetUsersRepository,
                          IOptions<JwtParameter> jwtParameter,
                          IConfiguration configuration,
                          IHttpContextAccessor httpContextAccessor
                          )
        {
            _mapper = mapper;
            _userManager = userManager;
            _aspNetUsersRepository = aspNetUsersRepository;
            _jwtParameter = jwtParameter.Value;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
        }

        protected async Task<GenericResult<T>> ExecuteAction<T, P1>(P1? p1, Func<Task<T>> function, Boolean isSubProcess = false)
        {
            var callGUID = Guid.NewGuid();

            SetUpRepo();

            try
            {

                await Initialize();

                // la serializzazione si fa solo se il livello di log e' attivo: con le chiamate annidate
                // e i risultati grandi (es. cartellino) costerebbe parecchio anche senza scrivere nulla.
                // LogSanitizer maschera password, PIN, token e altri valori riservati (mai la richiesta intera nel log)
                if (Log.IsEnabled(LogEventLevel.Information))
                    Log.Information("Call: {a1}, GUID: {a2}, param: {a3}", function.Method.Name, callGUID, LogSanitizer.Serialize(p1));


                // execute method
                var data = await function();


                if (Log.IsEnabled(LogEventLevel.Verbose))
                    Log.Verbose("END Call: {a1}, GUID: {a2}, result: {a3}", function.Method.Name, callGUID,
                    LogSanitizer.Serialize(data));


                if (isSubProcess == false)
                {
                    if (data != null && data is iGenericResult4Server)
                    {
                        getAllMessages((iGenericResult4Server)data);
                    }
                }

                // il token rinnovato serve solo al client: un sotto processo non lo genera (lettura utente + firma JWT)
                if (isSubProcess)
                    return new GenericResult<T>(data, null);

                return await OkResponse(data);

            }
            catch (Exception e)
            {
                // rollback transaction
                this.TransactionRollback();

                var _class = this.GetType().Name;
                //var _err = _class + " - " + e.ToErrorString() + " - " + e.StackTrace;
                var _err = _class + " - " + e.ToErrorString();

                // errore previsto (UserMessageException): il messaggio, gia' nella lingua dell'utente, arriva al client com'e'.
                // errore tecnico: al client un messaggio generico con il codice della chiamata, il dettaglio solo nel log
                bool isUserMessage = e.IsUserMessage();
                if (isUserMessage)
                    Log.Warning("END Call(ExecuteAction USER MESSAGE): {a1}, GUID: {a2}, result: {a3}", function.Method.Name, callGUID, LogSanitizer.MaskText(_err));
                else
                {
                    Log.Error(e, "END Call(ExecuteAction ERR): {a1}, GUID: {a2}, result: {a3}", function.Method.Name, callGUID, LogSanitizer.MaskText(_err));
                    // monitoraggio (M5): errore tecnico raggruppato per firma; la chiamata HTTP conta come errore
                    // anche se risponde 200 con il messaggio generico. Un sotto processo lo registra il chiamante.
                    if (!isSubProcess)
                        RegistraErrore(_class, function.Method.Name, e, callGUID);
                }

                /* 
                   se è un sotto processo
                   ritorno l'Exception cosi il chiamante la potrà gestire a piacimento
                */
                if (isSubProcess)
                    throw;

                return ErrorResponse<T>(isUserMessage
                    ? e.Message
                    : InfrastructureMessages.Get("UnexpectedError", callGUID.ToString("N")[..8]));
            }

        }

        /// <summary>chiave di HttpContext.Items: la chiamata e' finita con un errore tecnico (letta dal middleware del monitoraggio)</summary>
        public const string MonitorTechnicalErrorKey = "nvx.monitor.error";

        private void RegistraErrore(string classe, string metodo, Exception e, Guid callGUID)
        {
            try
            {
                var http = _httpContextAccessor.HttpContext;
                if (http != null)
                    http.Items[MonitorTechnicalErrorKey] = true;

                // metodo: il nome della lambda di ExecuteAction e' "<Login>b__0": si tiene solo "Login"
                var nome = metodo.StartsWith('<') && metodo.IndexOf('>') > 1 ? metodo[1..metodo.IndexOf('>')] : metodo;
                var adesso = DateTime.Now;
                var interna = e;
                while (interna.InnerException != null) interna = interna.InnerException;
                MonitorQueue.Error(new data.Entities.Public.Mon_ErrorGroup
                {
                    Source = data.Entities.Public.MonErrorSource.Server,
                    Signature = MonitorQueue.Cut($"{classe}.{nome}|{interna.GetType().Name}", 300)!,
                    Message = MonitorQueue.Cut(LogSanitizer.MaskText(interna.Message), 1000),
                    Page = MonitorQueue.Cut(http?.Request.Path.Value, 150),
                    FirstSeen = adesso,
                    LastSeen = adesso,
                    Count = 1,
                    LastGuid = callGUID.ToString("N"),
                    LastIdCompany = int.TryParse(CurrentCompany, out var c) ? c : null
                });
            }
            catch
            {
                // il monitoraggio non deve mai cambiare l'esito della chiamata
            }
        }

        protected async Task Initialize()
        {
            //var authUser = Request.ToUserAuth();

            //if (authUser == null || authUser.IsNotAuthorized())
            //    throw new Exception(HttpErrors.NotAuthorized.ToErrorString());

            //// get the data user and the loggedInUser role
            //LoggedInUser = await UserManager.GetLoggeInUser(authUser);

            // niente Task.Delay: su Windows anche Delay(1) attende ~15 ms, a ogni chiamata (anche annidata)
            await Task.CompletedTask;

        }

        protected async Task<GenericResult<T>> OkResponse<T>(T data)
        {
            string? token = null;



            // la credenziale offline del dispositivo (ANALISI_INFRASTRUCTURE_OFFLINE.md) non deve mai fruttare un token di login completo
            bool daCredenzialeOffline = _httpContextAccessor.HttpContext?.User?.HasClaim(c => c.Type == nvxapp.server.service.ClientServer_Service.Infrastructure.Offline.OfflineDeviceClaims.DeviceId) == true;
            if (!string.IsNullOrEmpty(CurrentUserId) && !daCredenzialeOffline)
            {
                var applicationUser = await _userManager.FindByIdAsync(this.CurrentUserId);
                if (applicationUser != null)
                {
                    var currentTenat = this.CurrentTenat;
                    var currentDealer = this.CurrentDealer;
                    var financialAdvisor = this.CurrentFinancialAdvisor;
                    var company = this.CurrentCompany;
                    var userIdFirstConnection = this.UserIdFirstConnection;

                    token = UtilToken.GenerateJwtToken(
                                                           _jwtParameter.Key,
                                                           _jwtParameter.Issuer,
                                                           _jwtParameter.Audience,
                                                           _jwtParameter.ExpireMinutes,
                                                           new TokenProperty()
                                                           {
                                                               Dealer = currentDealer,
                                                               FinancialAdvisor = financialAdvisor,
                                                               Company = company,
                                                               Tenant = currentTenat,
                                                               UserId = applicationUser.Id,
                                                               UserIdFirstConnection = userIdFirstConnection
                                                           }
                                                       );
                }
            }

            // return the model
            return new GenericResult<T>(data, token);
        }

        protected GenericResult<T> ErrorResponse<T>(string error)
        {

            // il messaggio va al client com'e': nel log e sulla console solo mascherato
            var logError = LogSanitizer.MaskText(error);
            Console.WriteLine(logError);
            Log.Error("{Error}", logError);

            return new GenericResult<T>(default(T), error, MessageType.Exception, null);
        }

        protected void TransactionRollback()
        {
            // _databaseTransaction?.Rollback();
        }

        private void getAllMessages(iGenericResult4Server data)
        {

            if (data != null)
            {
                List<Message> AllMessages = new List<Message>();

                var properties = data?.GetType().GetProperties();
                if (properties != null)
                {
                    foreach (var property in properties)
                    {
                        var value = property.GetValue(data);
                        if (value is iGenericResult4Server)
                        {
                            getAllMessagesRecursive((iGenericResult4Server)value, AllMessages);
                        }
                    }
                }
                data!.AddMessages(AllMessages);

            }

        }

        private void getAllMessagesRecursive(iGenericResult4Server data, List<Message> AllMessages)
        {
            if (data != null)
            {
                var properties = data?.GetType().GetProperties();
                if (properties != null)
                {
                    foreach (var property in properties)
                    {
                        var value = property.GetValue(data);
                        if (value is iGenericResult4Server)
                        {
                            getAllMessagesRecursive((iGenericResult4Server)value, AllMessages);
                        }
                    }
                }

                AllMessages.AddRange(data!.GetMessages());

            }
        }

        private void SetUpRepo()
        {
            //scandice i repo
            List<object> repo_base = nvxReflection.GetObjectsOfType<ICurrentUser>(this);
            foreach (var item2 in repo_base)
            {
                ((ICurrentUser)item2).CurrentUserId = this.CurrentUserId;
            }

            // lo schema non si assegna qui: i contesti degli applicativi lo risolvono da soli
            // (claim "company" della richiesta o TenantScope) e lo applicano con il search_path

        }

        protected Boolean UseSignalR
        {
            get
            {
                Boolean useSignalR = false;
                string? sUseSignalR = _configuration["SignalR:UseSignalR"];
                bool.TryParse(sUseSignalR, out useSignalR);

                return useSignalR;
            }
        }


        protected string UserIdFirstConnection
        {
            get
            {
                if (EffectiveToken != null)
                    return EffectiveToken.UserIdFirstConnection;
                return _httpContextAccessor.HttpContext?.User?.FindFirst("useridfirstconnection")?.Value ?? "";
            }
        }

        protected string CurrentUserId
        {
            get
            {
                if (EffectiveToken != null)
                    return EffectiveToken.UserId;
                return _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";
            }
        }

        protected string CurrentTenat
        {
            get
            {
                if (EffectiveToken != null)
                    return EffectiveToken.Tenant;
                return _httpContextAccessor.HttpContext?.User?.FindFirst("tenant")?.Value ?? "";
            }
        }

        protected string CurrentDealer
        {
            get
            {
                if (EffectiveToken != null)
                    return EffectiveToken.Dealer;
                return _httpContextAccessor.HttpContext?.User?.FindFirst("dealer")?.Value ?? "";
            }
        }

        protected string CurrentFinancialAdvisor
        {
            get
            {
                if (EffectiveToken != null)
                    return EffectiveToken.FinancialAdvisor;
                return _httpContextAccessor.HttpContext?.User?.FindFirst("financialadvisor")?.Value ?? "";
            }
        }

        protected string CurrentCompany
        {
            get
            {
                if (EffectiveToken != null)
                    return EffectiveToken.Company;
                return _httpContextAccessor.HttpContext?.User?.FindFirst("company")?.Value ?? "";
            }
        }

        // AsyncLocal: fluisce automaticamente in tutti i Task.Run/await dello stesso contesto asincrono.
        // Permette di propagare il token a TUTTI i servizi annidati senza impostarlo su ognuno.
        private static readonly AsyncLocal<TokenProperty?> _asyncLocalToken = new AsyncLocal<TokenProperty?>();
        public static void SetBackgroundToken(TokenProperty? token) => _asyncLocalToken.Value = token;
        /// <summary>Azienda del token di background in corso (stringa vuota se non c'e'): per i servizi che non sono ServiceBase.</summary>
        public static string BackgroundCompany => _asyncLocalToken.Value?.Company ?? string.Empty;
        private TokenProperty? EffectiveToken => tokenProperty ?? _asyncLocalToken.Value;

        // IServiceScopeFactory statico (singleton): inizializzato una volta in Program.cs.
        // Sicuro come campo statico perché IServiceScopeFactory vive per tutta la durata dell'app.
        private static IServiceScopeFactory? _staticScopeFactory;
        public static void InitScopeFactory(IServiceScopeFactory factory) => _staticScopeFactory = factory;

        /// <summary>
        /// Avvia un task in background con un nuovo scope DI e il contesto utente corrente propagato
        /// automaticamente a TUTTI i servizi chiamati, a qualsiasi profondità.
        /// Usare sempre questo metodo al posto di _ = Task.Run(...).
        /// </summary>
        protected void RunInBackground(Func<IServiceScope, Task> work)
        {
            var capturedToken = new TokenProperty
            {
                UserId                = CurrentUserId,
                UserIdFirstConnection = UserIdFirstConnection,
                Tenant                = CurrentTenat,
                Dealer                = CurrentDealer,
                FinancialAdvisor      = CurrentFinancialAdvisor,
                Company               = CurrentCompany,
            };

            _ = Task.Run(async () =>
            {
                SetBackgroundToken(capturedToken);
                // azienda del job: i contesti degli applicativi creati nello scope lavorano sui suoi schemi
                using var tenantScope = TenantScope.Use(int.TryParse(capturedToken.Company, out var idCompany) ? idCompany : null);
                using var scope = _staticScopeFactory!.CreateScope();
                try
                {
                    await work(scope);
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "RunInBackground unhandled exception.");
                }
            });
        }

    }


}
