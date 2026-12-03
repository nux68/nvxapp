using nvxapp.server.service.ClientServer_Service.Infrastructure.CompanyMenuRestriction.Models;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using nvxapp.server.Base;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Infrastructure.Tenancy;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Account.Extension;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Account.Models;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Common;
using nvxapp.server.service.ClientServer_Service.Infrastructure.CompanyApplication;
using nvxapp.server.service.ClientServer_Service.Infrastructure.FinancialAdvisorApplication;
using nvxapp.server.service.ClientServer_Service.Infrastructure.FinancialAdvisorApplication.Models;
using nvxapp.server.service.ClientServer_Service.Infrastructure.CompanyApplication.Models;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Initializer.CompanyInit;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Initializer.User;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Legal;
using nvxapp.server.service.ClientServer_Service.Infrastructure.License;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Payments;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Helpers;
using nvxapp.server.service.HubAI;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;
using System.Data;
using System.Linq;
using static nvxapp.server.data.Entities.AspNetUsersDataUtil;
using nvxapp.server.data.Localization;
using Serilog;
using Microsoft.EntityFrameworkCore;


namespace nvxapp.server.service.ClientServer_Service.Infrastructure.Account
{
    public class AccountService : ServiceBase, IAccountService
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IAspNetUserRolesRepository _aspNetUserRolesRepository;
        private readonly IAspNetRolesRepository _aspNetRolesRepository;

        private readonly IDealerRepository _dealerRepository;
        private readonly IUserDealerRepository _userDealerRepository;

        private readonly IFinancialAdvisorRepository _financialAdvisorRepository;
        private readonly IUserFinancialAdvisorRepository _userFinancialAdvisorRepository;

        private readonly ICompanyRepository _companyRepository;
        private readonly IUserCompanyRepository _userCompanyRepository;

        private readonly IHubContext<SignalRHub> _hubContext;
        private readonly IUserInitializerRegistry _userInitializerRegistry;
        private readonly ICommonDipendenteUtility _commonDipendenteUtility;
        private readonly ICompanyInitializerRegistry _companyInitializerRegistry;
        private readonly ICompanyApplicationRepository _companyApplicationRepository;
        private readonly ICompanyMenuRestrictionRepository _companyMenuRestrictionRepository;
        private readonly ICompanyApplicationService _companyApplicationService;
        private readonly IFinancialAdvisorApplicationService _financialAdvisorApplicationService;
        private readonly IFinancialAdvisorApplicationRepository _financialAdvisorApplicationRepository;
        private readonly IEnumerable<IUserCompanyListExtension> _userCompanyListExtensions;
        private readonly ILicenseGuard _licenseGuard;
        private readonly IPaymentSettlementManager _paymentSettlementManager;
        private readonly IApplicationActivationAuthorizer _authorizer;
        private readonly IOfflineDeviceRepository _offlineDeviceRepository;
        private readonly ILegalAcceptanceManager _legalAcceptanceManager;


        public AccountService(IMapper mapper,
                              UserManager<ApplicationUser> userManager,
                              IAspNetUsersRepository aspNetUsersRepository,
                              IOptions<JwtParameter> jwtParameter,
                              IHttpContextAccessor httpContextAccessor,
                              IConfiguration configuration,

                              IAspNetUserRolesRepository aspNetUserRolesRepository,
                              IAspNetRolesRepository aspNetRolesRepository,

                              IDealerRepository dealerRepository,
                              IUserDealerRepository userDealerRepository,

                              IFinancialAdvisorRepository financialAdvisorRepository,
                              IUserFinancialAdvisorRepository userFinancialAdvisorRepository,

                              IUserInitializerRegistry userInitializerRegistry,
                              ICompanyInitializerRegistry companyInitializerRegistry,
                              ICompanyRepository companyRepository,
                              IUserCompanyRepository userCompanyRepository,
                              IHubContext<SignalRHub> hubContext,
                              ICompanyApplicationRepository companyApplicationRepository,
                              ICompanyMenuRestrictionRepository companyMenuRestrictionRepository,
                              ICompanyApplicationService companyApplicationService,
                              IEnumerable<IUserCompanyListExtension> userCompanyListExtensions,
                              IFinancialAdvisorApplicationService financialAdvisorApplicationService,
                              IFinancialAdvisorApplicationRepository financialAdvisorApplicationRepository,
                              ILicenseGuard licenseGuard,
                              IPaymentSettlementManager paymentSettlementManager,
                              IApplicationActivationAuthorizer authorizer,
                              ICommonDipendenteUtility commonDipendenteUtility,
                              IOfflineDeviceRepository offlineDeviceRepository,
                              ILegalAcceptanceManager legalAcceptanceManager,

                              SignInManager<ApplicationUser> signInManager
                              ) : base(mapper, userManager, aspNetUsersRepository, jwtParameter, configuration, httpContextAccessor)
        {
            _signInManager = signInManager;
            _aspNetUserRolesRepository = aspNetUserRolesRepository;
            _aspNetRolesRepository = aspNetRolesRepository;

            _dealerRepository = dealerRepository;
            _userDealerRepository = userDealerRepository;
            _financialAdvisorRepository = financialAdvisorRepository;
            _userFinancialAdvisorRepository = userFinancialAdvisorRepository;
            _companyRepository = companyRepository;
            _userCompanyRepository = userCompanyRepository;
            
            _userInitializerRegistry = userInitializerRegistry;
            _commonDipendenteUtility = commonDipendenteUtility;
            _companyInitializerRegistry = companyInitializerRegistry;
            _companyApplicationRepository = companyApplicationRepository;
            _companyMenuRestrictionRepository = companyMenuRestrictionRepository;
            _companyApplicationService = companyApplicationService;
            _userCompanyListExtensions = userCompanyListExtensions;
            _financialAdvisorApplicationService = financialAdvisorApplicationService;
            _financialAdvisorApplicationRepository = financialAdvisorApplicationRepository;
            _licenseGuard = licenseGuard;
            _paymentSettlementManager = paymentSettlementManager;
            _authorizer = authorizer;
            _hubContext = hubContext;
            _offlineDeviceRepository = offlineDeviceRepository;
            _legalAcceptanceManager = legalAcceptanceManager;
        }


        public virtual async Task<GenericResult<LoginOutModel>> Login(GenericRequest<LoginInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                LoginOutModel retVal = new LoginOutModel();


                if (model.Data.UserName != null)
                {
                    var applicationUser = await _userManager.FindByNameAsync(model.Data.UserName);


                    if (applicationUser != null)
                    {
                        var result = await _signInManager.CheckPasswordSignInAsync(applicationUser, model.Data.Password ?? string.Empty, false);
                        if (!result.Succeeded)
                        {
                            retVal.AddMessage(InfrastructureMessages.Get("LoginWrongPassword"), MessageType.Error);
                            RegistraAccesso(MonAccessType.LoginFailed, applicationUser.Id, applicationUser.Id, applicationUser.UserName, "password");

                            //throw new Exception("Password errata");
                        }
                        else
                        {
                            retVal.Id = applicationUser.Id;
                            retVal.Token = UtilToken.GenerateJwtToken(
                                                                          _jwtParameter.Key,
                                                                          _jwtParameter.Issuer,
                                                                          _jwtParameter.Audience,
                                                                          _jwtParameter.ExpireMinutes,
                                                                          new TokenProperty()
                                                                          {
                                                                              UserIdFirstConnection = applicationUser.Id,
                                                                              UserId = applicationUser.Id
                                                                          }
                                                                      );
                            RegistraAccesso(MonAccessType.Login, applicationUser.Id, applicationUser.Id, applicationUser.UserName, null);
                        }
                    }
                    else
                    {
                        //throw new Exception("Nome utente non trovato");
                        retVal.AddMessage(InfrastructureMessages.Get("LoginUserNotFound"), MessageType.Error);
                        RegistraAccesso(MonAccessType.LoginFailed, null, null, model.Data.UserName, "user");
                    }
                }
                else
                {
                    //throw new Exception("Nome utente non valito");
                    retVal.AddMessage(InfrastructureMessages.Get("LoginUserNameInvalid"), MessageType.Error);
                }


                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        // username / email gia' usati da un altro utente (controllo prima di un inserimento)
        public virtual async Task<GenericResult<UserCheckOutModel>> UserCheck(GenericRequest<UserCheckInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                UserCheckOutModel retVal = new UserCheckOutModel();

                string? escludi = string.IsNullOrEmpty(model.Data.IdAspNetUsers) ? null : model.Data.IdAspNetUsers;

                if (!string.IsNullOrWhiteSpace(model.Data.UserName))
                {
                    var userName = _userManager.NormalizeName(model.Data.UserName.Trim());
                    retVal.UserNameExists = _userManager.Users.Any(x => x.NormalizedUserName == userName && x.Id != escludi);
                }

                if (!string.IsNullOrWhiteSpace(model.Data.Mail))
                {
                    var mail = _userManager.NormalizeEmail(model.Data.Mail.Trim());
                    retVal.MailExists = _userManager.Users.Any(x => x.NormalizedEmail == mail && x.Id != escludi);
                }

                await Task.Delay(DelayAsyncMethod);
                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<UserRolesOutModel>> UserRoles(GenericRequest<UserRolesInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                UserRolesOutModel retVal = new UserRolesOutModel();


                if (!string.IsNullOrEmpty(this.CurrentUserId))
                {
                    string userId = string.IsNullOrEmpty(model.Data.IdAspNetUsers) ? this.CurrentUserId : model.Data.IdAspNetUsers;

                    var applicationUser = await _userManager.FindByIdAsync(userId);

                    if (applicationUser != null)
                    {




                        var roles = await _userManager.GetRolesAsync(applicationUser);
                        if (roles != null && roles.Any())
                        {
                            var aspNetRoles = _aspNetRolesRepository.FindAll(x => x.Name != null && roles.Contains(x.Name)).ToList();

                            retVal.Roles = _mapper.Map<List<AspNetRolesModel>>(aspNetRoles);
                        }

                    }
                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        /*
         Chi puo' ottenere il token di un altro utente con UserLoad (impersonificazione): regola "solo chi sta sotto"
         (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_MCP.md, punto MCP-A7b). Il controllo e' sul server: i pulsanti
         "Impersona" del client non bastano, perche' l'API si puo' chiamare direttamente.

         Si valuta l'utente che ha fatto il LOGIN (UserIdFirstConnection), non quello impersonato in quel momento:
         cosi' valgono anche le catene (SuperUser -> centro -> studio -> azienda -> utente) e il "torna indietro",
         che ricarica un utente gia' attraversato (sempre se stesso o qualcuno sotto di lui).

         L'utente richiesto e' ammesso se:
            - e' l'utente del login stesso (primo UserLoad dopo il login, ritorno dall'impersonificazione), oppure
            - ha un ruolo PIU' BASSO di quello dell'utente del login (ordine di RoleCode: User < CompanyAdmin <
              CompanyPowerAdmin < FinancialAdvisorAdmin < ... < SuperUser; a pari ruolo no) E sta nel suo ramo:
                * SuperUser, PowerAdmin, Admin: qualunque utente
                * utente di un centro : utenti del centro, dei suoi studi e delle loro aziende
                * utente di uno studio: utenti dello studio e delle sue aziende
                * utente di un'azienda: utenti dell'azienda
              I collegamenti disabilitati dell'utente del login non contano.
        */
        private async Task<bool> PuoLavorareCome(string idUtente)
        {
            string login = this.UserIdFirstConnection;
            if (string.IsNullOrEmpty(login))
                login = this.CurrentUserId;
            if (string.IsNullOrEmpty(login))
                return false;
            if (idUtente == login)
                return true;

            var utenteLogin = await _userManager.FindByIdAsync(login);
            var utente = await _userManager.FindByIdAsync(idUtente);
            if (utenteLogin == null || utente == null)
                return false;

            int livelloLogin = LivelloRuolo(await _userManager.GetRolesAsync(utenteLogin));
            int livello = LivelloRuolo(await _userManager.GetRolesAsync(utente));
            if (livello >= livelloLogin)
                return false;

            if (livelloLogin >= (int)RoleCode.Admin)
                return true;

            // ramo dell'utente del login: i suoi centri, gli studi (suoi e dei suoi centri), le aziende (sue e dei suoi studi)
            var centri = await _userDealerRepository.FindAll(x => x.IdAspNetUsers == login && !x.Disabled).Select(x => x.IdDealer).ToListAsync();
            var studi = await _userFinancialAdvisorRepository.FindAll(x => x.IdAspNetUsers == login && !x.Disabled).Select(x => x.IdFinancialAdvisor).ToListAsync();
            if (centri.Count > 0)
                studi.AddRange(await _financialAdvisorRepository.FindAll(x => centri.Contains(x.IdDealer)).Select(x => x.Id).ToListAsync());
            var aziende = await _userCompanyRepository.FindAll(x => x.IdAspNetUsers == login && !x.Disabled).Select(x => x.IdCompany).ToListAsync();
            if (studi.Count > 0)
                aziende.AddRange(await _companyRepository.FindAll(x => studi.Contains(x.IdFinancialAdvisor)).Select(x => x.Id).ToListAsync());

            if (centri.Count > 0 && await _userDealerRepository.FindAll(x => x.IdAspNetUsers == idUtente && centri.Contains(x.IdDealer)).AnyAsync())
                return true;
            if (studi.Count > 0 && await _userFinancialAdvisorRepository.FindAll(x => x.IdAspNetUsers == idUtente && studi.Contains(x.IdFinancialAdvisor)).AnyAsync())
                return true;
            if (aziende.Count > 0 && await _userCompanyRepository.FindAll(x => x.IdAspNetUsers == idUtente && aziende.Contains(x.IdCompany)).AnyAsync())
                return true;
            return false;
        }

        // ruolo piu' alto tra quelli dell'utente, nell'ordine di RoleCode; -1 = nessun ruolo conosciuto
        private static int LivelloRuolo(IEnumerable<string> ruoli)
        {
            int livello = -1;
            foreach (var ruolo in ruoli)
                if (Enum.TryParse<RoleCode>(ruolo, out var codice) && (int)codice > livello)
                    livello = (int)codice;
            return livello;
        }

        // ---------------------------------------------------------------------------
        // Impersonificazione tramite strumenti MCP (ANALISI_INFRASTRUCTURE_MCP.md, fase 6): stessa regola di UserLoad
        // ("solo chi sta sotto", PuoLavorareCome), ma senza emettere un token dell'applicazione: McpToolService cambia
        // l'utente di lavoro del token personale.
        // ---------------------------------------------------------------------------

        /// <summary>vero se l'utente del login ha un ruolo sopra User: puo' avere qualcuno sotto di se' da impersonare</summary>
        /// <summary>vero se l'utente della richiesta non e' quello del login: si sta impersonando qualcuno</summary>
        public virtual bool StaImpersonando() =>
            !string.IsNullOrEmpty(this.UserIdFirstConnection) && !string.IsNullOrEmpty(this.CurrentUserId)
            && this.UserIdFirstConnection != this.CurrentUserId;

        public virtual async Task<bool> PuoImpersonareQualcuno()
        {
            string login = string.IsNullOrEmpty(this.UserIdFirstConnection) ? this.CurrentUserId : this.UserIdFirstConnection;
            if (string.IsNullOrEmpty(login))
                return false;
            var utenteLogin = await _userManager.FindByIdAsync(login);
            return utenteLogin != null && LivelloRuolo(await _userManager.GetRolesAsync(utenteLogin)) > (int)RoleCode.User;
        }

        /// <summary>
        /// Utenti che l'utente del login puo' impersonare (regola di PuoLavorareCome), filtrati per nome utente.
        /// SuperUser, PowerAdmin e Admin possono impersonare chiunque: per loro la ricerca e' obbligatoria (almeno 2 caratteri).
        /// </summary>
        public virtual async Task<List<ImpersonationTarget>> UtentiImpersonabili(string? search, int max)
        {
            var risultato = new List<ImpersonationTarget>();
            string login = string.IsNullOrEmpty(this.UserIdFirstConnection) ? this.CurrentUserId : this.UserIdFirstConnection;
            var utenteLogin = string.IsNullOrEmpty(login) ? null : await _userManager.FindByIdAsync(login);
            if (utenteLogin == null)
                return risultato;
            int livelloLogin = LivelloRuolo(await _userManager.GetRolesAsync(utenteLogin));
            if (livelloLogin <= (int)RoleCode.User)
                return risultato;

            string testo = (search ?? string.Empty).Trim().ToUpperInvariant();
            var query = _aspNetUsersRepository.FindAll(x => x.Id != login);
            if (livelloLogin >= (int)RoleCode.Admin)
            {
                if (testo.Length < 2)
                    throw new UserMessageException(InfrastructureMessages.Get("McpWorkAsSearchRequired"));
            }
            else
            {
                // ramo dell'utente del login, come in PuoLavorareCome
                var centri = await _userDealerRepository.FindAll(x => x.IdAspNetUsers == login && !x.Disabled).Select(x => x.IdDealer).ToListAsync();
                var studi = await _userFinancialAdvisorRepository.FindAll(x => x.IdAspNetUsers == login && !x.Disabled).Select(x => x.IdFinancialAdvisor).ToListAsync();
                if (centri.Count > 0)
                    studi.AddRange(await _financialAdvisorRepository.FindAll(x => centri.Contains(x.IdDealer)).Select(x => x.Id).ToListAsync());
                var aziende = await _userCompanyRepository.FindAll(x => x.IdAspNetUsers == login && !x.Disabled).Select(x => x.IdCompany).ToListAsync();
                if (studi.Count > 0)
                    aziende.AddRange(await _companyRepository.FindAll(x => studi.Contains(x.IdFinancialAdvisor)).Select(x => x.Id).ToListAsync());

                var ids = new HashSet<string>();
                if (centri.Count > 0)
                    ids.UnionWith(await _userDealerRepository.FindAll(x => centri.Contains(x.IdDealer)).Select(x => x.IdAspNetUsers).ToListAsync());
                if (studi.Count > 0)
                    ids.UnionWith(await _userFinancialAdvisorRepository.FindAll(x => studi.Contains(x.IdFinancialAdvisor)).Select(x => x.IdAspNetUsers).ToListAsync());
                if (aziende.Count > 0)
                    ids.UnionWith(await _userCompanyRepository.FindAll(x => aziende.Contains(x.IdCompany) && !x.Disabled).Select(x => x.IdAspNetUsers).ToListAsync());
                var lista = ids.Where(x => !string.IsNullOrEmpty(x)).ToList();
                query = query.Where(x => lista.Contains(x.Id));
            }
            if (testo.Length > 0)
                query = query.Where(x => x.NormalizedUserName != null && x.NormalizedUserName.Contains(testo));

            // i ruoli si leggono utente per utente: si guarda un numero limitato di candidati
            var candidati = await query.OrderBy(x => x.UserName).Select(x => x.Id).Take(Math.Max(max, 1) * 4).ToListAsync();
            foreach (var id in candidati)
            {
                if (risultato.Count >= max)
                    break;
                var utente = await _userManager.FindByIdAsync(id);
                if (utente == null)
                    continue;
                var ruoli = await _userManager.GetRolesAsync(utente);
                int livello = LivelloRuolo(ruoli);
                if (livello < 0 || livello >= livelloLogin)
                    continue;
                risultato.Add(await IdentitaDi(utente, ruoli));
            }
            return risultato;
        }

        /// <summary>
        /// Identita' di lavoro (utente, centro, studio, azienda) dell'utente indicato per id o per nome utente, se l'utente
        /// del login puo' lavorare come lui; null = utente inesistente o non ammesso
        /// </summary>
        public virtual async Task<ImpersonationTarget?> IdentitaPerLavorareCome(string idONomeUtente)
        {
            string chiave = (idONomeUtente ?? string.Empty).Trim();
            if (chiave.Length == 0)
                return null;
            var utente = await _userManager.FindByIdAsync(chiave) ?? await _userManager.FindByNameAsync(chiave);
            if (utente == null || !await PuoLavorareCome(utente.Id))
            {
                if (utente != null)
                    Log.Warning("MCP lavora come rifiutato: l'utente {Login} non puo' lavorare come {Target}", this.UserIdFirstConnection, utente.Id);
                return null;
            }
            return await IdentitaDi(utente, await _userManager.GetRolesAsync(utente));
        }

        // centro, studio e azienda dell'utente: la stessa regola con cui UserLoad compila il token dell'applicazione
        /// <summary>
        /// Comando della chat "impersona <dipendente>": utenti dell'azienda corrente che l'utente del login puo' impersonare
        /// (regola di PuoLavorareCome), cercati per cognome e nome dell'anagrafica o per nome utente.
        /// Prima i nominativi uguali al testo, altrimenti quelli che contengono tutte le parole del testo.
        /// </summary>
        public virtual async Task<List<DipendenteImpersonabile>> DipendentiImpersonabili(string? testo, int max)
        {
            var risultato = new List<DipendenteImpersonabile>();
            string cerca = NormalizzaNominativo(testo);
            if (cerca.Length == 0 || !int.TryParse(this.CurrentCompany, out var idCompany) || idCompany <= 0)
                return risultato;

            string login = string.IsNullOrEmpty(this.UserIdFirstConnection) ? this.CurrentUserId : this.UserIdFirstConnection;
            var collegati = await _userCompanyRepository.FindAll(x => x.IdCompany == idCompany && !x.Disabled && x.IdAspNetUsers != login)
                                                        .Select(x => x.IdAspNetUsers).Distinct().ToListAsync();
            if (collegati.Count == 0)
                return risultato;

            var nomi = (await _commonDipendenteUtility.DipendentiConUtenteAsync(idCompany))
                           .GroupBy(x => x.IdAspNetUsers).ToDictionary(g => g.Key, g => g.First());
            var utenti = await _aspNetUsersRepository.FindAll(x => collegati.Contains(x.Id)).Select(x => new { x.Id, x.UserName }).ToListAsync();

            var candidati = utenti.Select(u =>
            {
                nomi.TryGetValue(u.Id, out var n);
                string nominativo = $"{n.Cognome} {n.Nome}".Trim();
                if (nominativo.Length == 0)
                    nominativo = u.UserName ?? string.Empty;
                var varianti = new[] { $"{n.Cognome} {n.Nome}", $"{n.Nome} {n.Cognome}", u.UserName ?? string.Empty }
                                   .Select(NormalizzaNominativo).Where(x => x.Length > 0).ToList();
                return (u.Id, u.UserName, Nominativo: nominativo, Varianti: varianti);
            }).ToList();

            var trovati = candidati.Where(c => c.Varianti.Contains(cerca)).ToList();
            if (trovati.Count == 0)
            {
                var parole = cerca.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                trovati = candidati.Where(c => parole.All(p => c.Varianti.Any(v => v.Contains(p)))).ToList();
            }

            foreach (var c in trovati.OrderBy(x => x.Nominativo, StringComparer.OrdinalIgnoreCase))
            {
                if (risultato.Count >= max)
                    break;
                if (!await PuoLavorareCome(c.Id))
                    continue;
                risultato.Add(new DipendenteImpersonabile { Id = c.Id, UserName = c.UserName ?? string.Empty, Nominativo = c.Nominativo });
            }
            return risultato;
        }

        // minuscolo, senza accenti e con spazi singoli: "De' Paperoni  Paperon" -> "de' paperoni paperon"
        private static string NormalizzaNominativo(string? testo)
        {
            var s = (testo ?? string.Empty).Trim().ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder();
            foreach (var ch in s)
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            return string.Join(' ', sb.ToString().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries));
        }

        private async Task<ImpersonationTarget> IdentitaDi(ApplicationUser utente, IList<string> ruoli)
        {
            var identita = new ImpersonationTarget
            {
                Id = utente.Id,
                UserName = utente.UserName ?? string.Empty,
                Role = ruoli.Count > 0 ? ruoli[0] : string.Empty
            };

            switch (identita.Role)
            {
                case "DealerPowerAdmin":
                case "DealerAdmin":
                    identita.IdDealer = await _userDealerRepository.FindAll(x => x.IdAspNetUsers == utente.Id).Select(x => (int?)x.IdDealer).FirstOrDefaultAsync();
                    break;

                case "FinancialAdvisorPowerAdmin":
                case "FinancialAdvisorAdmin":
                    identita.IdFinancialAdvisor = await _userFinancialAdvisorRepository.FindAll(x => x.IdAspNetUsers == utente.Id).Select(x => (int?)x.IdFinancialAdvisor).FirstOrDefaultAsync();
                    if (identita.IdFinancialAdvisor != null)
                        identita.IdDealer = await _financialAdvisorRepository.FindAll(x => x.Id == identita.IdFinancialAdvisor).Select(x => (int?)x.IdDealer).FirstOrDefaultAsync();
                    break;

                case "CompanyPowerAdmin":
                case "CompanyAdmin":
                case "User":
                    identita.IdCompany = await _userCompanyRepository.FindAll(x => x.IdAspNetUsers == utente.Id).Select(x => (int?)x.IdCompany).FirstOrDefaultAsync();
                    if (identita.IdCompany != null)
                    {
                        var azienda = await _companyRepository.FindAll(x => x.Id == identita.IdCompany).Select(x => new { x.Descrizione, x.IdFinancialAdvisor }).FirstOrDefaultAsync();
                        if (azienda != null)
                        {
                            identita.Company = azienda.Descrizione ?? string.Empty;
                            identita.IdFinancialAdvisor = azienda.IdFinancialAdvisor;
                            identita.IdDealer = await _financialAdvisorRepository.FindAll(x => x.Id == azienda.IdFinancialAdvisor).Select(x => (int?)x.IdDealer).FirstOrDefaultAsync();
                        }
                    }
                    break;
            }
            return identita;
        }

        // monitoraggio degli accessi (ANALISI_INFRASTRUCTURE_MONITORAGGIO.md, M1): in coda, mai bloccante
        private void RegistraAccesso(MonAccessType tipo, string? idUser, string? idLogin, string? userName, string? motivo)
        {
            var e = MonitorQueue.AccessFrom(_httpContextAccessor.HttpContext, tipo);
            e.IdAspNetUsers = idUser;
            e.IdAspNetUsersLogin = idLogin;
            e.UserName = MonitorQueue.Cut(userName, 256);
            e.Reason = motivo;
            MonitorQueue.Access(e);
        }

        private void RegistraLavoraCome(MonAccessType tipo, ApplicationUser utente, string idLogin, string company)
        {
            int? idCompany = int.TryParse(company, out var c) ? c : null;
            var e = MonitorQueue.AccessFrom(_httpContextAccessor.HttpContext, tipo);
            e.IdAspNetUsers = utente.Id;
            e.IdAspNetUsersLogin = idLogin;
            e.UserName = MonitorQueue.Cut(utente.UserName, 256);
            e.IdCompany = idCompany;
            MonitorQueue.Access(e);
            MonitorQueue.Audit(new Mon_AuditEvent
            {
                Data = e.Data,
                IdAspNetUsersLogin = idLogin,
                IdAspNetUsers = utente.Id,
                UserName = e.UserName,
                IdCompany = idCompany,
                Operation = tipo == MonAccessType.ImpersonateStart ? "impersonate.start" : "impersonate.end",
                ObjectType = "user",
                ObjectId = utente.Id
            });
        }

        public virtual async Task<GenericResult<UserLoadOutModel>> UserLoad(GenericRequest<UserLoadInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                UserLoadOutModel retVal = new UserLoadOutModel();

                if (!string.IsNullOrEmpty(model.Data.Id))
                {
                    // il token restituito e' quello dell'utente richiesto (impersonificazione): solo se stesso o chi sta sotto
                    if (!await PuoLavorareCome(model.Data.Id))
                    {
                        Log.Warning("UserLoad rifiutato: l'utente {Login} non puo' lavorare come {Target}", this.UserIdFirstConnection, model.Data.Id);
                        throw new UserMessageException(InfrastructureMessages.Get("ImpersonateNotAllowed"));
                    }

                    var applicationUser = await _userManager.FindByIdAsync(model.Data.Id);

                    if (applicationUser != null)
                    {
                        string dealer = "";
                        string financialAdvisor = "";
                        string company = "";
                        string userIdFirstConnection = this.UserIdFirstConnection;

                        if (UseSignalR)
                            await _hubContext.Clients.All.SendAsync("ReceiveMessage", applicationUser.UserName + " è entrato");

                        var roles = await _userManager.GetRolesAsync(applicationUser);
                        if (roles != null && roles.Any())
                        {

                            switch (roles[0])
                            {
                                case "DealerPowerAdmin":
                                case "DealerAdmin":
                                    var userDealer = _userDealerRepository.FindAll(x => x.IdAspNetUsers == applicationUser.Id).FirstOrDefault();
                                    if (userDealer != null)
                                        dealer = userDealer.IdDealer.ToString();
                                    break;

                                case "FinancialAdvisorPowerAdmin":
                                case "FinancialAdvisorAdmin":
                                    var userFinancial = _userFinancialAdvisorRepository.FindAll(x => x.IdAspNetUsers == applicationUser.Id).FirstOrDefault();
                                    if (userFinancial != null)
                                    {
                                        financialAdvisor = userFinancial.IdFinancialAdvisor.ToString();

                                        var financial = _financialAdvisorRepository.FindAll(x => x.Id == userFinancial.IdFinancialAdvisor).FirstOrDefault();
                                        if (financial != null)
                                            dealer = financial.IdDealer.ToString();
                                    }
                                    break;

                                case "CompanyPowerAdmin":
                                case "CompanyAdmin":
                                case "User":
                                    var userCompany = _userCompanyRepository.FindAll(x => x.IdAspNetUsers == applicationUser.Id).FirstOrDefault();
                                    if (userCompany != null)
                                    {
                                        company = userCompany.IdCompany.ToString();
                                        var comp = _companyRepository.FindAll(x => x.Id == userCompany.IdCompany).FirstOrDefault();
                                        if (comp != null)
                                        {
                                            financialAdvisor = comp.IdFinancialAdvisor.ToString();
                                            var financial = _financialAdvisorRepository.FindAll(x => x.Id == comp.IdFinancialAdvisor).FirstOrDefault();
                                            if (financial != null)
                                                dealer = financial.IdDealer.ToString();
                                        }
                                    }

                                    break;

                            }


                            retVal.Token = UtilToken.GenerateJwtToken(
                                                                        _jwtParameter.Key,
                                                                        _jwtParameter.Issuer,
                                                                        _jwtParameter.Audience,
                                                                        _jwtParameter.ExpireMinutes,
                                                                        new TokenProperty()
                                                                        {
                                                                            Dealer = dealer,
                                                                            FinancialAdvisor = financialAdvisor,
                                                                            Company = company,
                                                                            UserId = applicationUser.Id,
                                                                            UserIdFirstConnection = userIdFirstConnection
                                                                        }
                                                                    );

                            // monitoraggio: inizio e fine di "lavora come" (accessi e operazioni delicate)
                            if (!string.Equals(applicationUser.Id, userIdFirstConnection, StringComparison.Ordinal))
                                RegistraLavoraCome(MonAccessType.ImpersonateStart, applicationUser, userIdFirstConnection, company);
                            else if (!string.IsNullOrEmpty(this.CurrentUserId) && !string.Equals(this.CurrentUserId, userIdFirstConnection, StringComparison.Ordinal))
                                RegistraLavoraCome(MonAccessType.ImpersonateEnd, applicationUser, userIdFirstConnection, company);

                            retVal.UserData.Id = model.Data.Id;
                            retVal.UserData.UserName = applicationUser.UserName;

                            // utente di tipo User: Cognome e Nome dell'anagrafica dipendente (la toolbar li mostra al posto dello username);
                            // non disponibili o errore di lettura: resta lo username, l'accesso non si blocca
                            if (roles.Contains("User") && int.TryParse(company, out var idCompanyUser))
                            {
                                try
                                {
                                    var cognomeNome = await _commonDipendenteUtility.CognomeNomeAsync(idCompanyUser, applicationUser.Id);
                                    retVal.UserData.Cognome = cognomeNome?.Cognome;
                                    retVal.UserData.Nome = cognomeNome?.Nome;
                                }
                                catch (Exception ex)
                                {
                                    Log.Warning(ex, "UserLoad: Cognome e Nome dell'utente {UserId} non letti", applicationUser.Id);
                                }
                            }

                            // applicativi abilitati dello studio dell'utente (funzioni lato studio, es. area studio del documentale)
                            // con il sistema licenze acceso restano solo quelli coperti da licenza (ANALISI_INFRASTRUCTURE_LICENZE.md §15.6)
                            if (int.TryParse(financialAdvisor, out var idFinancialAdvisorActive))
                            {
                                var applicativiStudio = new List<ApplicationType>();
                                foreach (var app in _financialAdvisorApplicationRepository.ActiveApplications(idFinancialAdvisorActive))
                                    if (await _licenseGuard.StudioIsLicensedAsync(idFinancialAdvisorActive, app))
                                        applicativiStudio.Add(app);
                                retVal.UserData.FinancialAdvisorApplications = applicativiStudio;
                            }

                            // applicativi attivi dell'azienda dell'utente (il client mostra solo quelli)
                            if (int.TryParse(company, out var idCompanyActive))
                            {
                                // attivi e coperti da licenza (propria, dello studio o cumulativa; tutti con il sistema licenze spento)
                                var applicativi = new List<ApplicationType>();
                                foreach (var app in _companyApplicationRepository.ActiveApplications(idCompanyActive))
                                    if (await _licenseGuard.IsLicensedAsync(idCompanyActive, app))
                                        applicativi.Add(app);
                                retVal.UserData.ActiveApplications = applicativi;

                                // voci di menu nascoste ai ruoli dell'azienda (il client le toglie da menu e navigazione)
                                retVal.UserData.MenuRestrictions = _companyMenuRestrictionRepository.Restrictions(idCompanyActive)
                                    .Select(x => new CompanyMenuRestrictionModel { Url = x.Url, Role = x.Role })
                                    .ToList();
                            }

                            // licenze: dell'azienda per i suoi utenti, dello studio per gli utenti dello studio
                            retVal.UserData.License = await UserLicenseAsync(
                                int.TryParse(company, out var idCompanyLic) ? idCompanyLic : null,
                                company.Length == 0 && int.TryParse(financialAdvisor, out var idStudioLic) ? idStudioLic : null);


                            // documenti legali da accettare (BETA64, BETA65): solo con il proprio login, non quando si lavora come un altro utente
                            if (string.Equals(applicationUser.Id, userIdFirstConnection, StringComparison.Ordinal))
                                retVal.UserData.LegalPending = await _legalAcceptanceManager.PendingAsync(applicationUser.Id, roles);

                            var aspNetRoles = _aspNetRolesRepository.FindAll(x => x.Name != null && roles.Contains(x.Name)).ToList();

                            retVal.UserData.Roles = _mapper.Map<List<AspNetRolesModel>>(aspNetRoles);
                        }
                    }
                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<DealerListOutModel>> DealerList(GenericRequest<DealerListInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                DealerListOutModel retVal = new DealerListOutModel();


                ApplicationRole? applicationRole = _aspNetRolesRepository.FindAll(x => x.Code == RoleCode.DealerPowerAdmin).FirstOrDefault();
                if (applicationRole != null)
                {
                    if (applicationRole.Name != null)
                    {
                        var usrRole = await _userManager.GetUsersInRoleAsync(applicationRole.Name);
                        if (usrRole != null)
                        {
                            var usrId = usrRole.Select(x => x.Id).ToList();
                            var userDealer = _userDealerRepository.FindAll(x => usrId.Contains(x.IdAspNetUsers) && x.MainUser == true).ToList();

                            foreach (var item in userDealer)
                            {
                                var _dealer = _dealerRepository.FindById(item.IdDealer);
                                if (_dealer != null)
                                {
                                    retVal.DealerList.Add(new DealerListModel()
                                    {
                                        IdAspNetUsers = item.IdAspNetUsers,
                                        IdDealer = item.IdDealer,
                                        Descrizione = _dealer?.Descrizione ?? "",
                                        MainUser = item.MainUser,
                                        Disabled = item.Disabled
                                    });
                                }

                            }
                        }
                    }
                }



                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<DealerGetOutModel>> DealerGet(GenericRequest<DealerGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                DealerGetOutModel retVal = new DealerGetOutModel();



                var dealer = await _dealerRepository.FindByIdAsync(model.Data.Id);
                if (dealer != null)
                {
                    if (dealer.Descrizione == "PSL")
                    {
                        int i = 0;

                        i = 10 / i;
                    }


                    var (propria, generale) = await _paymentSettlementManager.PercentualiAsync(dealer.Id);
                    retVal.DealerEdit = new DealerEditModel()
                    {
                        Descrizione = dealer.Descrizione,
                        IdDealer = dealer.Id,
                        Disabled = _userDealerRepository.FindAll(x => x.IdDealer == dealer.Id && x.MainUser).Any(x => x.Disabled),
                        PercentualePiattaforma = propria,
                        PercentualeGenerale = generale,
                        CanEditPercentuale = await _authorizer.IsSuperUserAsync()
                    };
                }
                else
                {
                    retVal.DealerEdit = new DealerEditModel()
                    {
                        Descrizione = "",
                        IdDealer = 0,
                        PercentualeGenerale = (await _paymentSettlementManager.PercentualiAsync(0)).Generale,
                        CanEditPercentuale = await _authorizer.IsSuperUserAsync()
                    };
                }



                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<DealerPutOutModel>> DealerPut(GenericRequest<DealerPutInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                DealerPutOutModel retVal = new DealerPutOutModel();



                Dealer? dealer = await _dealerRepository.FindByIdAsync(model.Data.DealerEdit.IdDealer);
                if (dealer != null)
                {
                    dealer.Descrizione = model.Data.DealerEdit.Descrizione;

                    await _dealerRepository.UpdateAsync(dealer);


                    // disabilitato: vale per gli utenti principali (quelli mostrati nella lista)
                    if (model.Data.DealerEdit.Disabled != null)
                    {
                        foreach (var row in _userDealerRepository.FindAll(x => x.IdDealer == dealer.Id && x.MainUser).ToList())
                        {
                            row.Disabled = model.Data.DealerEdit.Disabled.Value;
                            await _userDealerRepository.UpdateAsync(row);
                        }
                    }
                }
                else
                {
                    dealer = new Dealer()
                    {
                        Descrizione = StringHelper.RemoveSpecialCharacters(model.Data.DealerEdit.Descrizione)
                    };

                    dealer = await _dealerRepository.UpsertAsync(dealer);

                    string password = model.Data.DealerEdit.Pw != null ? model.Data.DealerEdit.Pw : "1234";


                    //DealerPowerAdmin
                    var user = new ApplicationUser
                    {
                        Id = Guid.NewGuid().ToString(),
                        UserName = dealer.Descrizione + "_PowerAdmin",
                        Email = model.Data.DealerEdit.Mail
                    };

                    var result = await _userManager.CreateAsync(user, password);
                    if (result.Succeeded)
                    {
                        result = await _userManager.AddToRoleAsync(user, "DealerPowerAdmin");

                        await _userDealerRepository.UpsertAsync(new UserDealer()
                        {
                            IdAspNetUsers = user.Id,
                            IdDealer = dealer.Id,
                            MainUser = true
                        });
                    }

                    //DealerAdmin
                    user = new ApplicationUser
                    {
                        Id = Guid.NewGuid().ToString(),
                        UserName = dealer.Descrizione + "_Admin",
                        Email = model.Data.DealerEdit.Mail
                    };

                    result = await _userManager.CreateAsync(user, password);
                    if (result.Succeeded)
                    {
                        result = await _userManager.AddToRoleAsync(user, "DealerAdmin");

                        await _userDealerRepository.UpsertAsync(new UserDealer()
                        {
                            IdAspNetUsers = user.Id,
                            IdDealer = dealer.Id,
                            MainUser = true
                        });
                    }


                }

                // trattenuta della piattaforma del centro (ANALISI_INFRASTRUCTURE_PAGAMENTI_CENTRI.md): solo il SuperUser; vuota = quella generale
                if (await _authorizer.IsSuperUserAsync())
                    await _paymentSettlementManager.SalvaPercentualeAsync(dealer.Id, model.Data.DealerEdit.PercentualePiattaforma);



                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }


        public virtual async Task<GenericResult<FinancialAdvisorListOutModel>> FinancialAdvisorList(GenericRequest<FinancialAdvisorListInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                FinancialAdvisorListOutModel retVal = new FinancialAdvisorListOutModel();


                ApplicationRole? applicationRole = _aspNetRolesRepository.FindAll(x => x.Code == RoleCode.FinancialAdvisorPowerAdmin).FirstOrDefault();
                if (applicationRole != null)
                {
                    if (applicationRole.Name != null)
                    {
                        var usrRole = await _userManager.GetUsersInRoleAsync(applicationRole.Name);
                        if (usrRole != null)
                        {
                            int IdDealer;
                            int.TryParse(this.CurrentDealer, out IdDealer);

                            var financialAdvisorIdList = _financialAdvisorRepository.FindAll(x => x.IdDealer == IdDealer).Select(x => x.Id).ToList();


                            var usrId = usrRole.Select(x => x.Id).ToList();
                            var userFinancialAdvisor = _userFinancialAdvisorRepository.FindAll(x => usrId.Contains(x.IdAspNetUsers) && x.MainUser == true && financialAdvisorIdList.Contains(x.IdFinancialAdvisor))
                                                                                      .ToList();

                            foreach (var item in userFinancialAdvisor)
                            {
                                var _financialAdvisor = _financialAdvisorRepository.FindById(item.IdFinancialAdvisor);

                                retVal.FinancialAdvisorList.Add(new FinancialAdvisorListModel()
                                {
                                    IdAspNetUsers = item.IdAspNetUsers,
                                    IdFinancialAdvisor = item.IdFinancialAdvisor,
                                    Descrizione = _financialAdvisor?.Descrizione,
                                    MainUser = item.MainUser,
                                    Disabled = item.Disabled
                                });
                            }
                        }
                    }
                }



                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<FinancialAdvisorGetOutModel>> FinancialAdvisorGet(GenericRequest<FinancialAdvisorGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {

                FinancialAdvisorGetOutModel retVal = new FinancialAdvisorGetOutModel();

                var financialAdvisor = await _financialAdvisorRepository.FindByIdAsync(model.Data.Id);
                if (financialAdvisor != null)
                {
                    retVal.FinancialAdvisorEdit = new FinancialAdvisorEditModel()
                    {
                        Descrizione = financialAdvisor.Descrizione,
                        IdFinancialAdvisor = financialAdvisor.Id,
                        Disabled = _userFinancialAdvisorRepository.FindAll(x => x.IdFinancialAdvisor == financialAdvisor.Id && x.MainUser).Any(x => x.Disabled),
                        Applications = _financialAdvisorApplicationService.Applications(financialAdvisor.Id),
                        ApplicationsReadOnly = !await _financialAdvisorApplicationService.CanManageAsync(financialAdvisor.Id)
                    };
                }
                else
                {
                    retVal.FinancialAdvisorEdit = new FinancialAdvisorEditModel()
                    {
                        Descrizione = "",
                        IdFinancialAdvisor = 0,
                        Applications = _financialAdvisorApplicationService.Applications(0),
                        ApplicationsReadOnly = true
                    };
                }


                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<FinancialAdvisorPutOutModel>> FinancialAdvisorPut(GenericRequest<FinancialAdvisorPutInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                FinancialAdvisorPutOutModel retVal = new FinancialAdvisorPutOutModel();


                FinancialAdvisor? financialAdvisor = await _financialAdvisorRepository.FindByIdAsync(model.Data.FinancialAdvisorEdit.IdFinancialAdvisor);
                if (financialAdvisor != null)
                {
                    financialAdvisor.Descrizione = model.Data.FinancialAdvisorEdit.Descrizione;

                    await _financialAdvisorRepository.UpdateAsync(financialAdvisor);


                    // disabilitato: vale per gli utenti principali (quelli mostrati nella lista)
                    if (model.Data.FinancialAdvisorEdit.Disabled != null)
                    {
                        foreach (var row in _userFinancialAdvisorRepository.FindAll(x => x.IdFinancialAdvisor == financialAdvisor.Id && x.MainUser).ToList())
                        {
                            row.Disabled = model.Data.FinancialAdvisorEdit.Disabled.Value;
                            await _userFinancialAdvisorRepository.UpdateAsync(row);
                        }
                    }
                }
                else
                {
                    ////

                    int IdDealer;
                    int.TryParse(this.CurrentDealer, out IdDealer);

                    financialAdvisor = new FinancialAdvisor()
                    {
                        IdDealer = IdDealer,
                        Descrizione = StringHelper.RemoveSpecialCharacters(model.Data.FinancialAdvisorEdit.Descrizione)
                    };

                    financialAdvisor = await _financialAdvisorRepository.UpsertAsync(financialAdvisor);

                    string password = model.Data.FinancialAdvisorEdit.Pw != null ? model.Data.FinancialAdvisorEdit.Pw : "1234";


                    //DealerPowerAdmin
                    var user = new ApplicationUser
                    {
                        Id = Guid.NewGuid().ToString(),
                        UserName = string.IsNullOrWhiteSpace(model.Data.FinancialAdvisorEdit.PowerAdminUserName) ? financialAdvisor.Descrizione + "_PowerAdmin" : model.Data.FinancialAdvisorEdit.PowerAdminUserName.Trim(), //FinancialAdvisorPowerAdmin
                        Email = model.Data.FinancialAdvisorEdit.Mail
                    };

                    var result = await _userManager.CreateAsync(user, password);
                    if (result.Succeeded)
                    {
                        result = await _userManager.AddToRoleAsync(user, "FinancialAdvisorPowerAdmin");

                        await _userFinancialAdvisorRepository.UpsertAsync(new UserFinancialAdvisor()
                        {
                            IdAspNetUsers = user.Id,
                            IdFinancialAdvisor = financialAdvisor.Id,
                            MainUser = true
                        });
                    }

                    //DealerAdmin
                    user = new ApplicationUser
                    {
                        Id = Guid.NewGuid().ToString(),
                        UserName = string.IsNullOrWhiteSpace(model.Data.FinancialAdvisorEdit.AdminUserName) ? financialAdvisor.Descrizione + "_Admin" : model.Data.FinancialAdvisorEdit.AdminUserName.Trim(), //FinancialAdvisorAdmin
                        Email = model.Data.FinancialAdvisorEdit.Mail
                    };

                    result = await _userManager.CreateAsync(user, password);
                    if (result.Succeeded)
                    {
                        result = await _userManager.AddToRoleAsync(user, "FinancialAdvisorAdmin");

                        await _userFinancialAdvisorRepository.UpsertAsync(new UserFinancialAdvisor()
                        {
                            IdAspNetUsers = user.Id,
                            IdFinancialAdvisor = financialAdvisor.Id,
                            MainUser = true
                        });
                    }
                    ////
                }

                // applicativi abilitati dello studio: cambia lo stato solo il SuperUser o il DealerPowerAdmin del centro
                // (FinancialAdvisorApplicationPut lo verifica; stesso stato = nessun controllo)
                if (financialAdvisor != null && model.Data.FinancialAdvisorEdit.Applications != null)
                {
                    foreach (var application in model.Data.FinancialAdvisorEdit.Applications)
                    {
                        var reqApp = new GenericRequest<FinancialAdvisorApplicationPutInModel>();
                        reqApp.Data = new FinancialAdvisorApplicationPutInModel()
                        {
                            IdFinancialAdvisor = financialAdvisor.Id,
                            ApplicationType = application.ApplicationType,
                            Active = application.Active
                        };
                        await _financialAdvisorApplicationService.FinancialAdvisorApplicationPut(reqApp, true);
                    }
                }

                // id dello studio salvato (serve a chi lo crea, es. la registrazione dallo showcase)
                if (financialAdvisor != null)
                    retVal.FinancialAdvisorEdit.IdFinancialAdvisor = financialAdvisor.Id;




                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }



        public virtual async Task<GenericResult<CompanyListOutModel>> CompanyList(GenericRequest<CompanyListInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                CompanyListOutModel retVal = new CompanyListOutModel();


                ApplicationRole? applicationRole = _aspNetRolesRepository.FindAll(x => x.Code == RoleCode.CompanyPowerAdmin).FirstOrDefault();
                if (applicationRole != null)
                {
                    if (applicationRole.Name != null)
                    {
                        var usrRole = await _userManager.GetUsersInRoleAsync(applicationRole.Name);
                        if (usrRole != null)
                        {
                            int IdFinancialAdvisor;
                            int.TryParse(this.CurrentFinancialAdvisor, out IdFinancialAdvisor);

                            var companyIdList = _companyRepository.FindAll(x => x.IdFinancialAdvisor == IdFinancialAdvisor).Select(x => x.Id).ToList();


                            var usrId = usrRole.Select(x => x.Id).ToList();
                            var userCompany = _userCompanyRepository.FindAll(x => usrId.Contains(x.IdAspNetUsers) && x.MainUser == true && companyIdList.Contains(x.IdCompany)).ToList();

                            foreach (var item in userCompany)
                            {
                                var _company = _companyRepository.FindById(item.IdCompany);

                                retVal.CompanyList.Add(new CompanyModel()
                                {
                                    IdAspNetUsers = item.IdAspNetUsers,
                                    IdCompany = item.IdCompany,
                                    Descrizione = _company?.Descrizione,
                                    Disabled = item.Disabled
                                });
                            }
                        }
                    }
                }



                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<CompanyGetOutModel>> CompanyGet(GenericRequest<CompanyGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {

                CompanyGetOutModel retVal = new CompanyGetOutModel();

                var company = await _companyRepository.FindByIdAsync(model.Data.Id);
                if (company != null)
                {
                    // Inizializzazione lazy delle strutture dati per l'azienda
                    // (Infrastructure + GestionePresenze + eventuali futuri moduli).
                    // Ogni ICompanyInitializer verifica autonomamente se ci sono dati da creare.
                    // La cache in-memory del registry evita riesecuzioni inutili.
                    await _companyInitializerRegistry.InitializeAllAsync(company);

                    retVal.CompanyEdit = new CompanyEditModel()
                    {
                        Descrizione = company.Descrizione,
                        IdCompany = company.Id,
                        Disabled = _userCompanyRepository.FindAll(x => x.IdCompany == company.Id && x.MainUser).Any(x => x.Disabled),
                        // applicativi con licenza e diritto di cambiarli (ANALISI_INFRASTRUCTURE_LICENZE.md §15.6)
                        Applications = await _companyApplicationService.ApplicationsWithRightsAsync(company.Id)
                    };
                    retVal.CompanyEdit.ApplicationsReadOnly = !retVal.CompanyEdit.Applications.Any(x => x.CanChange);
                }
                else
                {
                    retVal.CompanyEdit = new CompanyEditModel()
                    {
                        Descrizione = "",
                        IdCompany = 0,
                        // azienda nuova: licenza = copertura dello studio verso le sue aziende
                        Applications = await _companyApplicationService.ApplicationsWithRightsAsync(0, int.TryParse(this.CurrentFinancialAdvisor, out var idStudioNuova) ? idStudioNuova : 0)
                    };
                    retVal.CompanyEdit.ApplicationsReadOnly = !retVal.CompanyEdit.Applications.Any(x => x.CanChange);
                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<CompanyPutOutModel>> CompanyPut(GenericRequest<CompanyPutInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                CompanyPutOutModel retVal = new CompanyPutOutModel();


                Company? company = await _companyRepository.FindByIdAsync(model.Data.CompanyEdit.IdCompany);
                bool nuovaAzienda = company == null;
                if (company != null)
                {
                    company.Descrizione = model.Data.CompanyEdit.Descrizione;

                    await _companyRepository.UpdateAsync(company);


                    // disabilitato: vale per gli utenti principali (quelli mostrati nella lista)
                    if (model.Data.CompanyEdit.Disabled != null)
                    {
                        foreach (var row in _userCompanyRepository.FindAll(x => x.IdCompany == company.Id && x.MainUser).ToList())
                        {
                            row.Disabled = model.Data.CompanyEdit.Disabled.Value;
                            await _userCompanyRepository.UpdateAsync(row);
                        }
                    }
                }
                else
                {
                    /////////////////////

                    int IdFinancialAdvisor;
                    int.TryParse(this.CurrentFinancialAdvisor, out IdFinancialAdvisor);

                    company = new Company()
                    {
                        Descrizione = StringHelper.RemoveSpecialCharacters(model.Data.CompanyEdit.Descrizione),
                        IdFinancialAdvisor = IdFinancialAdvisor,
                    };

                    company = await _companyRepository.UpsertAsync(company);

                    // nessun applicativo attivo: si attivano con CompanyApplicationPut

                    string password = model.Data.CompanyEdit.Pw != null ? model.Data.CompanyEdit.Pw : "1234";


                    //DealerPowerAdmin
                    var user = new ApplicationUser
                    {
                        Id = Guid.NewGuid().ToString(),
                        UserName = string.IsNullOrWhiteSpace(model.Data.CompanyEdit.PowerAdminUserName) ? company.Descrizione + "_PowerAdmin" : model.Data.CompanyEdit.PowerAdminUserName.Trim(), //CompanyPowerAdmin
                        Email = model.Data.CompanyEdit.Mail
                    };

                    var result = await _userManager.CreateAsync(user, password);
                    if (result.Succeeded)
                    {
                        result = await _userManager.AddToRoleAsync(user, "CompanyPowerAdmin");

                        await _userCompanyRepository.UpsertAsync(new UserCompany()
                        {
                            IdAspNetUsers = user.Id,
                            IdCompany = company.Id,
                            MainUser = true
                        });
                    }

                    //DealerAdmin
                    user = new ApplicationUser
                    {
                        Id = Guid.NewGuid().ToString(),
                        UserName = string.IsNullOrWhiteSpace(model.Data.CompanyEdit.AdminUserName) ? company.Descrizione + "_Admin" : model.Data.CompanyEdit.AdminUserName.Trim(), //CompanyAdmin
                        Email = model.Data.CompanyEdit.Mail
                    };

                    result = await _userManager.CreateAsync(user, password);
                    if (result.Succeeded)
                    {
                        result = await _userManager.AddToRoleAsync(user, "CompanyAdmin");

                        await _userCompanyRepository.UpsertAsync(new UserCompany()
                        {
                            IdAspNetUsers = user.Id,
                            IdCompany = company.Id,
                            MainUser = true
                        });
                    }

                    // nessun dipendente (User): si inseriscono dalla lista utenti (wizard o importazione da file)
                    /////////////////////
                }

                // applicativi dell'azienda:
                //  - spuntato: attivato se serve e schema verificato a ogni salvataggio (creato se manca)
                //  - tolto: solo disattivato, lo schema e i dati restano
                // - chi puo' cambiare lo stato lo decide CompanyApplicationService.CanChangeAsync (licenza, ANALISI_INFRASTRUCTURE_LICENZE.md §15.6):
                //   gli applicativi che l'utente non puo' cambiare restano come sono, senza bloccare il salvataggio dell'azienda
                if (company != null && model.Data.CompanyEdit.Applications != null)
                {
                    var statoAttuale = _companyApplicationService.Applications(company.Id);
                    foreach (var application in model.Data.CompanyEdit.Applications)
                    {
                        bool attivoOra = statoAttuale.FirstOrDefault(x => x.ApplicationType == application.ApplicationType)?.Active ?? false;
                        if (application.Active != attivoOra && !await _companyApplicationService.CanChangeAsync(company.Id, application.ApplicationType))
                            continue;

                        var reqApp = new GenericRequest<CompanyApplicationPutInModel>();
                        reqApp.Data = new CompanyApplicationPutInModel()
                        {
                            IdCompany = company.Id,
                            ApplicationType = application.ApplicationType,
                            Active = application.Active
                        };
                        await _companyApplicationService.CompanyApplicationPut(reqApp, true);
                    }
                }

                // nuova azienda: si attivano gli applicativi che il ramo prevede per le nuove aziende
                // (salvo quelli indicati esplicitamente nella richiesta), si inizializza l'azienda
                // con gli ICompanyInitializer e i suoi utenti con gli IUserInitializer
                if (nuovaAzienda && company != null)
                {
                    // gli applicativi che l'utente puo' cambiare li ha gia' decisi con le spunte (SuperUser, DealerPowerAdmin e, con la
                    // licenza, lo studio: CompanyApplicationService.CanChangeAsync, ANALISI_INFRASTRUCTURE_LICENZE.md [branch Infrastructure] §15.6);
                    // gli altri previsti dal ramo si attivano comunque, senza controllo del ruolo
                    var richiesti = new List<ApplicationType>();
                    foreach (var application in model.Data.CompanyEdit.Applications ?? new List<CompanyApplicationModel>())
                        if (await _companyApplicationService.CanChangeAsync(company.Id, application.ApplicationType))
                            richiesti.Add(application.ApplicationType);
                    foreach (var application in _companyInitializerRegistry.ApplicationsForNewCompany().Where(a => !richiesti.Contains(a)))
                        await _companyApplicationService.ActivateForNewCompanyAsync(company.Id, application);

                    await _companyInitializerRegistry.InitializeAllAsync(company);

                    // utenti dell'azienda (PowerAdmin e Admin) inizializzati con gli IUserInitializer
                    // degli applicativi ora attivi (es. anagrafica e rapporto di lavoro della gestione presenze)
                    var userCompanies = _userCompanyRepository.FindAll(x => x.IdCompany == company.Id).ToList();
                    foreach (var userCompany in userCompanies)
                        await _userInitializerRegistry.InitializeAllAsync(userCompany);
                }

                if (company != null)
                {
                    var req_2 = new GenericRequest<CompanyGetInModel>();
                    req_2.Data = new CompanyGetInModel() { Id = company.Id };

                    var res_2 = await CompanyGet(req_2, true);
                    if (res_2.Success && res_2.Data != null)
                        retVal.CompanyEdit = res_2.Data.CompanyEdit;
                }


                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }



        public virtual async Task<GenericResult<UserCompanyListOutModel>> UserCompanyList(GenericRequest<UserCompanyListInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                UserCompanyListOutModel retVal = new UserCompanyListOutModel();


                int IdCompany;
                int.TryParse(this.CurrentCompany, out IdCompany);

                List<UserCompany> userCompany_List = _userCompanyRepository.FindAll(x => x.IdCompany == IdCompany).ToList();
                List<string> IdAspNetUsers_List = userCompany_List.Select(x => x.IdAspNetUsers).ToList();

                List<ApplicationUser> ApplicationUser_List = _aspNetUsersRepository.FindAll(x => IdAspNetUsers_List.Contains(x.Id)).ToList();

                List<IdentityUserRole<string>> IdentityUserRole_list = _aspNetUserRolesRepository.FindAll(x => IdAspNetUsers_List.Contains(x.UserId)).ToList();

                List<ApplicationRole> ApplicationRoleList = _aspNetRolesRepository.FindAll(x => true).ToList();

                foreach (var item in userCompany_List)
                {
                    var cur_user = ApplicationUser_List.Where(x => x.Id == item.IdAspNetUsers).FirstOrDefault();
                    var roles_of_user = IdentityUserRole_list.Where(x => x.UserId == item.IdAspNetUsers).ToList();

                    var  cur_role_of_user_id =  roles_of_user.Select(cr=> cr.RoleId).ToList();
                    var  cur_role_of_user_name = ApplicationRoleList.Where( x=> cur_role_of_user_id.Contains(x.Id) ).Select(x=> x.Name).ToList();


                    Boolean FilteredRolesAbil = true;
                    if(model.Data.FilteredRoles.Any())
                    {
                          if (!cur_role_of_user_name.Any(r => r != null && model.Data.FilteredRoles.Contains(r)))
                              FilteredRolesAbil = false;
                    }

                    if (roles_of_user.Any()  && cur_user != null && FilteredRolesAbil)
                    {
                        retVal.UserCompanyList.Add(new UserCompanyModel()
                        {
                            IdAspNetUsers = item.IdAspNetUsers,
                            IdUserCompany = item.Id,
                            Descrizione = cur_user?.UserName,
                            MainUser = item.MainUser,
                            Disabled = item.Disabled,
                            Roles = new List<string>((await _userManager.GetRolesAsync(cur_user!)).OrderBy(r => r))
                        });
                    }

                }

                // dati aggiuntivi: dell'anagrafica comune (Common, sempre: Cognome e Nome) e degli applicativi attivi per l'azienda
                var activeApplications = _companyApplicationRepository.ActiveApplications(IdCompany);
                foreach (var extension in _userCompanyListExtensions.Where(x => x.Application == ApplicationType.Common || activeApplications.Contains(x.Application)))
                    await extension.ExtendAsync(IdCompany, retVal.UserCompanyList);

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<UserCompanyGetOutModel>> UserCompanyGet(GenericRequest<UserCompanyGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                UserCompanyGetOutModel retVal = new UserCompanyGetOutModel();



                var userCompany = await _userCompanyRepository.FindByIdAsync(model.Data.Id);
                if (userCompany != null)
                {
                    // Inizializzazione lazy delle strutture dati per l'utente
                    // (Infrastructure + GestionePresenze + eventuali futuri moduli).
                    // Ogni IUserInitializer verifica autonomamente se ci sono dati da creare.
                    // La cache in-memory del registry evita riesecuzioni inutili.
                    await _userInitializerRegistry.InitializeAllAsync(userCompany);

                    ApplicationUser? applicationUser = await _userManager.FindByIdAsync(userCompany.IdAspNetUsers);
                    IdentityUserRole<string>? identityUserRole = _aspNetUserRolesRepository.FindAll(x => x.UserId == userCompany.IdAspNetUsers).FirstOrDefault();

                    if (applicationUser != null && identityUserRole != null)
                    {
                        retVal.UserCompanyEdit = new UserCompanyEditModel()
                        {
                            Descrizione = applicationUser.UserName,
                            IdUserCompany = userCompany.Id,
                            IdAspNetUsers = userCompany.IdAspNetUsers,
                            Mail = applicationUser.Email,
                            MainUser = false,
                            Disabled = userCompany.Disabled,
                            RoleId = identityUserRole.RoleId,
                            Roles = new List<string>(await _userManager.GetRolesAsync(applicationUser))
                        };
                    }
                }
                else
                {
                    retVal.UserCompanyEdit = new UserCompanyEditModel()
                    {
                        Descrizione = "",
                        //IdAspNetUsers = string.Empty
                        IdUserCompany = 0
                    };
                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        // cambia l'email dell'utente se ne arriva una diversa (vuota/null = nessuna modifica)
        protected async Task AggiornaMail(ApplicationUser applicationUser, string? mail)
        {
            string nuova = mail?.Trim() ?? string.Empty;
            if (nuova.Length == 0 || string.Equals(nuova, applicationUser.Email, StringComparison.OrdinalIgnoreCase))
                return;

            var result = await _userManager.SetEmailAsync(applicationUser, nuova);
            if (!result.Succeeded)
                throw new UserMessageException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        public virtual async Task<GenericResult<UserCompanyPutOutModel>> UserCompanyPut(GenericRequest<UserCompanyPutInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                UserCompanyPutOutModel retVal = new UserCompanyPutOutModel();

                UserCompany? userCompany = await _userCompanyRepository.FindByIdAsync(model.Data.UserCompanyEdit.IdUserCompany);
                if (userCompany != null)
                {
                    //userCompany.Descrizione = model.Data.UserCompanyEdit.Descrizione;

                    if (model.Data.UserCompanyEdit.Disabled != null)
                    {
                        // riabilitare un utente conta come aggiungerlo: limite utenti della licenza (ANALISI_INFRASTRUCTURE_LICENZE.md §5.1)
                        if (userCompany.Disabled && !model.Data.UserCompanyEdit.Disabled.Value)
                            await VerificaLimiteUtentiAzienda(userCompany.IdCompany);
                        userCompany.Disabled = model.Data.UserCompanyEdit.Disabled.Value;
                        // utente disattivato: le sue credenziali offline (lavoro senza rete) si revocano (ANALISI_INFRASTRUCTURE_OFFLINE.md)
                        if (userCompany.Disabled)
                            await _offlineDeviceRepository.RevocaDiUtenteAsync(userCompany.IdAspNetUsers, userCompany.IdCompany, DateTime.Now);
                    }

                    await _userCompanyRepository.UpdateAsync(userCompany);


                    var applicationUser = await _userManager.FindByIdAsync(userCompany.IdAspNetUsers);
                    if(applicationUser!=null)
                    {
                        // email: vuota/null = non modificare (es. salvataggi da altri flussi che non conoscono il campo)
                        await AggiornaMail(applicationUser, model.Data.UserCompanyEdit.Mail);

                        var ruoliAttuali = await _userManager.GetRolesAsync(applicationUser);

                        // Trova i ruoli da aggiungere e rimuovere
                        var ruoliDaAggiungere = model.Data.UserCompanyEdit.Roles.Where(ruolo => !ruoliAttuali.Contains(ruolo)).ToList();
                        var ruoliDaRimuovere = ruoliAttuali.Where(ruolo => !model.Data.UserCompanyEdit.Roles.Contains(ruolo)).ToList();

                        // Esegui gli aggiornamenti necessari
                        if (ruoliDaAggiungere != null)
                        {
                            if (ruoliDaAggiungere.Count > 0)
                                await _userManager.AddToRolesAsync(applicationUser, ruoliDaAggiungere);
                        }
                        if (ruoliDaRimuovere != null)
                        {
                            if (ruoliDaRimuovere.Count > 0)
                                await _userManager.RemoveFromRolesAsync(applicationUser, ruoliDaRimuovere);
                        }
                    }
                }
                else
                {
                    ////
                    int IdCompany;
                    int.TryParse(this.CurrentCompany, out IdCompany);

                    // limite utenti della licenza (ANALISI_INFRASTRUCTURE_LICENZE.md §5.1)
                    await VerificaLimiteUtentiAzienda(IdCompany);

                    // account di un dipendente esistente (INF-SVC.8): anagrafica dell'azienda e senza utente
                    int? idDip_Anagrafica = model.Data.UserCompanyEdit.IdDip_Anagrafica is int idDip && idDip > 0 ? idDip : null;
                    if (idDip_Anagrafica != null && !await _commonDipendenteUtility.Dip_AnagraficaAgganciabileAsync(IdCompany, idDip_Anagrafica.Value))
                        throw new UserMessageException(InfrastructureMessages.Get("UserCompanyEmployeeNotLinkable"));

                    //DealerPowerAdmin
                    string password = model.Data.UserCompanyEdit.Pw != null ? model.Data.UserCompanyEdit.Pw : "1234";

                    var user = new ApplicationUser
                    {
                        Id = Guid.NewGuid().ToString(),
                        UserName = model.Data.UserCompanyEdit.Descrizione,
                        Email = model.Data.UserCompanyEdit.Mail
                    };

                    var result = await _userManager.CreateAsync(user, password);
                    if (result.Succeeded)
                    {
                        result = await _userManager.AddToRolesAsync(user, model.Data.UserCompanyEdit.Roles);

                         var comUser = await _userCompanyRepository.UpsertAsync(new UserCompany()
                                        {
                                            IdAspNetUsers = user.Id,
                                            IdCompany = IdCompany,
                                            MainUser = false
                                        });
                          if(comUser!=null)
                          {
                               model.Data.UserCompanyEdit.IdUserCompany = comUser.Id;
                          }

                        // l'anagrafica esistente si collega prima degli inizializzatori (UserCompanyGet qui sotto):
                        // l'inizializzatore comune la trova e non ne crea una nuova
                        if (idDip_Anagrafica != null && !await _commonDipendenteUtility.AgganciaDip_AnagraficaAsync(IdCompany, idDip_Anagrafica.Value, user.Id))
                            Serilog.Log.Warning("[UserCompanyPut] Anagrafica {IdDip} non agganciata all'utente {UserId} (collegata nel frattempo?)", idDip_Anagrafica, user.Id);
                    }

                }

                
              var req_2 = new GenericRequest<UserCompanyGetInModel>();
              req_2.Data =  new UserCompanyGetInModel() { Id= model.Data.UserCompanyEdit.IdUserCompany };

              var res_2 = await  UserCompanyGet(req_2,true);
              if(res_2.Success && res_2.Data != null)
                 retVal.UserCompanyEdit = res_2.Data.UserCompanyEdit;


                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }


        public virtual async Task<GenericResult<UserListOutModel>> UserList(GenericRequest<UserListInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                UserListOutModel retVal = new UserListOutModel();


                List<string> applicationRole = _aspNetRolesRepository.FindAll(x => x.Code == RoleCode.Admin ||
                                                                                   x.Code == RoleCode.PowerAdmin)
                                                                     .Select(x => x.Id).ToList();

                List<IdentityUserRole<string>> IdentityUserRole_list = _aspNetUserRolesRepository.FindAll(x => applicationRole.Contains(x.RoleId)).ToList();

                List<string> IdAspNetUsers_List = IdentityUserRole_list.Select(x => x.UserId).ToList();

                List<ApplicationUser> ApplicationUser_List = _aspNetUsersRepository.FindAll(x => IdAspNetUsers_List.Contains(x.Id)).ToList();

                foreach (var item in IdentityUserRole_list)
                {
                    var cur_user = ApplicationUser_List.Where(x => x.Id == item.UserId).FirstOrDefault();
                    if (cur_user != null)
                    {
                        retVal.UserList.Add(new UserListModel()
                        {
                            IdAspNetUsers = item.UserId,
                            Descrizione = cur_user?.UserName,
                            RoleId = item.RoleId
                        });
                    }
                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<UserGetOutModel>> UserGet(GenericRequest<UserGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                UserGetOutModel retVal = new UserGetOutModel();


                ApplicationUser? applicationUser = await _userManager.FindByIdAsync(model.Data.Id);
                if (applicationUser != null)
                {
                    var identityUserRole = _aspNetUserRolesRepository.FindAll(x => x.UserId == applicationUser.Id).FirstOrDefault();

                    retVal.UserEdit = new UserEditModel()
                    {
                        Descrizione = applicationUser.UserName,
                        IdAspNetUsers = applicationUser.Id,
                        Mail = applicationUser.Email,
                        RoleId = identityUserRole != null ? identityUserRole.RoleId : string.Empty
                    };
                }
                else
                {
                    retVal.UserEdit = new UserEditModel()
                    {
                        Descrizione = "",
                        IdAspNetUsers = string.Empty,
                        RoleId = string.Empty,
                    };
                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<UserPutOutModel>> UserPut(GenericRequest<UserPutInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                UserPutOutModel retVal = new UserPutOutModel();

                ApplicationUser? applicationUser = await _userManager.FindByIdAsync(model.Data.UserEdit.IdAspNetUsers);
                if (applicationUser != null)
                {
                    //userCompany.Descrizione = model.Data.UserCompanyEdit.Descrizione;

                    await _userManager.UpdateAsync(applicationUser);
                }
                else
                {
                    var roleName = _aspNetRolesRepository.FindAll(x => x.Id == model.Data.UserEdit.RoleId)
                                                         .Select(x => x.Name).FirstOrDefault();
                    if (roleName == null)
                        roleName = "User";


                    //DealerPowerAdmin
                    string password = model.Data.UserEdit.Pw != null ? model.Data.UserEdit.Pw : "1234";

                    var user = new ApplicationUser
                    {
                        Id = Guid.NewGuid().ToString(),
                        UserName = model.Data.UserEdit.Descrizione,
                        Email = model.Data.UserEdit.Mail
                    };

                    var result = await _userManager.CreateAsync(user, password);
                    if (result.Succeeded)
                    {
                        result = await _userManager.AddToRoleAsync(user, roleName);

                    }

                }




                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }


        public virtual async Task<GenericResult<UserDealerListOutModel>> UserDealerList(GenericRequest<UserDealerListInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                UserDealerListOutModel retVal = new UserDealerListOutModel();


                int IdDealer;
                int.TryParse(this.CurrentDealer, out IdDealer);

                List<UserDealer> userDealer_List = _userDealerRepository.FindAll(x => x.IdDealer == IdDealer).ToList();
                List<string> IdAspNetUsers_List = userDealer_List.Select(x => x.IdAspNetUsers).ToList();

                List<ApplicationUser> ApplicationUser_List = _aspNetUsersRepository.FindAll(x => IdAspNetUsers_List.Contains(x.Id)).ToList();

                List<IdentityUserRole<string>> IdentityUserRole_list = _aspNetUserRolesRepository.FindAll(x => IdAspNetUsers_List.Contains(x.UserId)).ToList();

                foreach (var item in userDealer_List)
                {
                    var cur_user = ApplicationUser_List.Where(x => x.Id == item.IdAspNetUsers).FirstOrDefault();
                    var cur_role = IdentityUserRole_list.Where(x => x.UserId == item.IdAspNetUsers).FirstOrDefault();

                    if (cur_role != null)
                    {
                        retVal.UserDealerList.Add(new UserDealerModel()
                        {
                            IdAspNetUsers = item.IdAspNetUsers,
                            IdUserDealer = item.Id,
                            Descrizione = cur_user?.UserName,
                            MainUser = item.MainUser,
                            Disabled = item.Disabled,
                            RoleId = cur_role.RoleId
                        });
                    }

                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<UserDealerGetOutModel>> UserDealerGet(GenericRequest<UserDealerGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                UserDealerGetOutModel retVal = new UserDealerGetOutModel();



                var userDealer = await _userDealerRepository.FindByIdAsync(model.Data.Id);
                if (userDealer != null)
                {
                    ApplicationUser? applicationUser = await _userManager.FindByIdAsync(userDealer.IdAspNetUsers);
                    IdentityUserRole<string>? identityUserRole = _aspNetUserRolesRepository.FindAll(x => x.UserId == userDealer.IdAspNetUsers).FirstOrDefault();

                    if (applicationUser != null && identityUserRole != null)
                    {
                        retVal.UserDealerEdit = new UserDealerEditModel()
                        {
                            Descrizione = applicationUser.UserName,
                            IdUserDealer = userDealer.Id,
                            Mail = applicationUser.Email,
                            MainUser = false,
                            Disabled = userDealer.Disabled,
                            RoleId = identityUserRole.RoleId
                        };
                    }
                }
                else
                {
                    retVal.UserDealerEdit = new UserDealerEditModel()
                    {
                        Descrizione = "",
                        //IdAspNetUsers = string.Empty
                        IdUserDealer = 0
                    };
                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<UserDealerPutOutModel>> UserDealerPut(GenericRequest<UserDealerPutInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                UserDealerPutOutModel retVal = new UserDealerPutOutModel();

                UserDealer? userDealer = await _userDealerRepository.FindByIdAsync(model.Data.UserDealerEdit.IdUserDealer);
                if (userDealer != null)
                {


                    if (model.Data.UserDealerEdit.Disabled != null)
                        userDealer.Disabled = model.Data.UserDealerEdit.Disabled.Value;

                    await _userDealerRepository.UpdateAsync(userDealer);
                }
                else
                {
                    ////
                    int IdDealer;
                    int.TryParse(this.CurrentDealer, out IdDealer);



                    //DealerPowerAdmin
                    string password = model.Data.UserDealerEdit.Pw != null ? model.Data.UserDealerEdit.Pw : "1234";

                    var user = new ApplicationUser
                    {
                        Id = Guid.NewGuid().ToString(),
                        UserName = model.Data.UserDealerEdit.Descrizione,
                        Email = model.Data.UserDealerEdit.Mail
                    };

                    var result = await _userManager.CreateAsync(user, password);
                    if (result.Succeeded)
                    {
                        var roleName = _aspNetRolesRepository.FindAll(x => x.Id == model.Data.UserDealerEdit.RoleId)
                                                       .Select(x => x.Name).FirstOrDefault();

                        if (string.IsNullOrEmpty(roleName))
                            roleName = "DealerAdmin";

                        result = await _userManager.AddToRoleAsync(user, roleName);

                        await _userDealerRepository.UpsertAsync(new UserDealer()
                        {
                            IdAspNetUsers = user.Id,
                            IdDealer = IdDealer,
                            MainUser = false
                        });
                    }

                }




                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }


        public virtual async Task<GenericResult<UserFinancialAdvisorListOutModel>> UserFinancialAdvisorList(GenericRequest<UserFinancialAdvisorListInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                UserFinancialAdvisorListOutModel retVal = new UserFinancialAdvisorListOutModel();


                int IdFinancialAdvisor;
                int.TryParse(this.CurrentFinancialAdvisor, out IdFinancialAdvisor);

                List<UserFinancialAdvisor> userFinancialAdvisor_List = _userFinancialAdvisorRepository.FindAll(x => x.IdFinancialAdvisor == IdFinancialAdvisor).ToList();
                List<string> IdAspNetUsers_List = userFinancialAdvisor_List.Select(x => x.IdAspNetUsers).ToList();

                List<ApplicationUser> ApplicationUser_List = _aspNetUsersRepository.FindAll(x => IdAspNetUsers_List.Contains(x.Id)).ToList();

                List<IdentityUserRole<string>> IdentityUserRole_list = _aspNetUserRolesRepository.FindAll(x => IdAspNetUsers_List.Contains(x.UserId)).ToList();

                foreach (var item in userFinancialAdvisor_List)
                {
                    var cur_user = ApplicationUser_List.Where(x => x.Id == item.IdAspNetUsers).FirstOrDefault();
                    var cur_role = IdentityUserRole_list.Where(x => x.UserId == item.IdAspNetUsers).FirstOrDefault();

                    if (cur_role != null)
                    {
                        retVal.UserFinancialAdvisorList.Add(new UserFinancialAdvisorModel()
                        {
                            IdAspNetUsers = item.IdAspNetUsers,
                            IdUserFinancialAdvisor = item.Id,
                            Descrizione = cur_user?.UserName,
                            MainUser = item.MainUser,
                            Disabled = item.Disabled,
                            RoleId = cur_role.RoleId
                        });
                    }

                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<UserFinancialAdvisorGetOutModel>> UserFinancialAdvisorGet(GenericRequest<UserFinancialAdvisorGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                UserFinancialAdvisorGetOutModel retVal = new UserFinancialAdvisorGetOutModel();



                var userFinancialAdvisor = await _userFinancialAdvisorRepository.FindByIdAsync(model.Data.Id);
                if (userFinancialAdvisor != null)
                {
                    ApplicationUser? applicationUser = await _userManager.FindByIdAsync(userFinancialAdvisor.IdAspNetUsers);
                    IdentityUserRole<string>? identityUserRole = _aspNetUserRolesRepository.FindAll(x => x.UserId == userFinancialAdvisor.IdAspNetUsers).FirstOrDefault();

                    if (applicationUser != null && identityUserRole != null)
                    {
                        retVal.UserFinancialAdvisorEdit = new UserFinancialAdvisorEditModel()
                        {
                            Descrizione = applicationUser.UserName,
                            IdUserFinancialAdvisor = userFinancialAdvisor.Id,
                            Mail = applicationUser.Email,
                            MainUser = false,
                            Disabled = userFinancialAdvisor.Disabled,
                            RoleId = identityUserRole.RoleId
                        };
                    }
                }
                else
                {
                    retVal.UserFinancialAdvisorEdit = new UserFinancialAdvisorEditModel()
                    {
                        Descrizione = "",
                        //IdAspNetUsers = string.Empty
                        IdUserFinancialAdvisor = 0
                    };
                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<UserFinancialAdvisorPutOutModel>> UserFinancialAdvisorPut(GenericRequest<UserFinancialAdvisorPutInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                UserFinancialAdvisorPutOutModel retVal = new UserFinancialAdvisorPutOutModel();

                UserFinancialAdvisor? userFinancialAdvisor = await _userFinancialAdvisorRepository.FindByIdAsync(model.Data.UserFinancialAdvisorEdit.IdUserFinancialAdvisor);
                if (userFinancialAdvisor != null)
                {


                    if (model.Data.UserFinancialAdvisorEdit.Disabled != null)
                    {
                        if (userFinancialAdvisor.Disabled && !model.Data.UserFinancialAdvisorEdit.Disabled.Value)
                            await VerificaLimiteUtentiStudio(userFinancialAdvisor.IdFinancialAdvisor);
                        userFinancialAdvisor.Disabled = model.Data.UserFinancialAdvisorEdit.Disabled.Value;
                    }

                    await _userFinancialAdvisorRepository.UpdateAsync(userFinancialAdvisor);
                }
                else
                {
                    ////
                    int IdFinancialAdvisor;
                    int.TryParse(this.CurrentFinancialAdvisor, out IdFinancialAdvisor);

                    // limite utenti della licenza (ANALISI_INFRASTRUCTURE_LICENZE.md §5.1)
                    await VerificaLimiteUtentiStudio(IdFinancialAdvisor);

                    //FinancialAdvisorPowerAdmin
                    string password = model.Data.UserFinancialAdvisorEdit.Pw != null ? model.Data.UserFinancialAdvisorEdit.Pw : "1234";

                    var user = new ApplicationUser
                    {
                        Id = Guid.NewGuid().ToString(),
                        UserName = model.Data.UserFinancialAdvisorEdit.Descrizione,
                        Email = model.Data.UserFinancialAdvisorEdit.Mail
                    };

                    var result = await _userManager.CreateAsync(user, password);
                    if (result.Succeeded)
                    {
                        var roleName = _aspNetRolesRepository.FindAll(x => x.Id == model.Data.UserFinancialAdvisorEdit.RoleId)
                                                       .Select(x => x.Name).FirstOrDefault();
                        if (string.IsNullOrEmpty(roleName))
                            roleName = "FinancialAdvisorAdmin";

                        result = await _userManager.AddToRoleAsync(user, roleName);

                        await _userFinancialAdvisorRepository.UpsertAsync(new UserFinancialAdvisor()
                        {
                            IdAspNetUsers = user.Id,
                            IdFinancialAdvisor = IdFinancialAdvisor,
                            MainUser = false
                        });
                    }

                }




                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }

        // stato delle licenze per il client (ANALISI_INFRASTRUCTURE_LICENZE.md §8.1.1, §8.1.2); il server ricontrolla sempre con ILicenseGuard
        private async Task<UserLicenseModel> UserLicenseAsync(int? idCompany, int? idFinancialAdvisor)
        {
            var retVal = new UserLicenseModel { Enabled = await _licenseGuard.EnabledAsync() };
            if (idCompany == null && idFinancialAdvisor == null)
                return retVal;

            foreach (var ambito in LicenseGuard.Funzioni)
            {
                var c = idCompany != null
                        ? await _licenseGuard.CoverageAsync(idCompany.Value, ambito)
                        : await _licenseGuard.StudioCoverageAsync(idFinancialAdvisor!.Value, ambito);
                retVal.Function.Add(new UserLicenseFunctionModel
                {
                    Application = (ApplicationType)(int)ambito,
                    Livello = (int?)c.Livello,
                    Forzata = c.Forzata,
                    Stato = (int)c.Stato,
                    MaxUtenti = c.MaxUtenti,
                    MaxClienti = c.MaxClienti,
                    MaxSpazioMB = c.MaxSpazioMB,
                    DataScadenza = c.DataScadenza
                });
            }

            if (idCompany != null)
            {
                retVal.ActiveUsers = await _licenseGuard.ActiveUsersAsync(idCompany.Value);
                retVal.UserLimit = await _licenseGuard.CompanyUserLimitAsync(idCompany.Value);
                retVal.CanAddUser = await _licenseGuard.CanAddUserAsync(idCompany.Value);
                // clienti contati solo se c'e' un limite (licenza CRM con un massimo)
                retVal.ClientLimit = await _licenseGuard.ClientLimitAsync(idCompany.Value);
                retVal.CanAddClient = retVal.ClientLimit == null || await _licenseGuard.CanAddClientAsync(idCompany.Value);
            }
            else
            {
                retVal.ActiveUsers = await _licenseGuard.StudioActiveUsersAsync(idFinancialAdvisor!.Value);
                retVal.UserLimit = await _licenseGuard.StudioUserLimitAsync(idFinancialAdvisor.Value);
                retVal.CanAddUser = await _licenseGuard.StudioCanAddUserAsync(idFinancialAdvisor.Value);
            }
            return retVal;
        }

        // limite utenti della licenza (ANALISI_INFRASTRUCTURE_LICENZE.md §5.1): gli utenti gia' attivi restano, si bloccano solo i nuovi
        private async Task VerificaLimiteUtentiAzienda(int idCompany)
        {
            if (idCompany > 0 && !await _licenseGuard.CanAddUserAsync(idCompany))
                throw new UserMessageException(InfrastructureMessages.Get("LicenseUserLimitReached", await _licenseGuard.CompanyUserLimitAsync(idCompany)));
        }

        private async Task VerificaLimiteUtentiStudio(int idFinancialAdvisor)
        {
            if (idFinancialAdvisor > 0 && !await _licenseGuard.StudioCanAddUserAsync(idFinancialAdvisor))
                throw new UserMessageException(InfrastructureMessages.Get("LicenseUserLimitReached", await _licenseGuard.StudioUserLimitAsync(idFinancialAdvisor)));
        }
    }

    /// <summary>dipendente dell'azienda che si puo' impersonare con il comando della chat</summary>
    public class DipendenteImpersonabile
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        /// <summary>cognome e nome dell'anagrafica (o il nome utente se mancano)</summary>
        public string Nominativo { get; set; } = string.Empty;
    }

    /// <summary>utente che si puo' impersonare tramite gli strumenti MCP, con centro, studio e azienda della sua identita' di lavoro</summary>
    public class ImpersonationTarget
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public int? IdDealer { get; set; }
        public int? IdFinancialAdvisor { get; set; }
        public int? IdCompany { get; set; }
        /// <summary>descrizione dell'azienda, se l'utente e' di un'azienda</summary>
        public string Company { get; set; } = string.Empty;
    }

    public interface IAccountService : IServiceBase
    {
        // impersonificazione tramite strumenti MCP (fase 6 dell'analisi MCP)
        public Task<bool> PuoImpersonareQualcuno();
        // comando della chat "torna ad admin"
        public bool StaImpersonando();
        public Task<List<ImpersonationTarget>> UtentiImpersonabili(string? search, int max);
        // comando della chat "impersona <dipendente>"
        public Task<List<DipendenteImpersonabile>> DipendentiImpersonabili(string? testo, int max);
        public Task<ImpersonationTarget?> IdentitaPerLavorareCome(string idONomeUtente);

        public Task<GenericResult<LoginOutModel>> Login(GenericRequest<LoginInModel> model, Boolean isSubProcess);
        public Task<GenericResult<UserRolesOutModel>> UserRoles(GenericRequest<UserRolesInModel> model, Boolean isSubProcess);
        public Task<GenericResult<UserCheckOutModel>> UserCheck(GenericRequest<UserCheckInModel> model, Boolean isSubProcess);
        public Task<GenericResult<UserLoadOutModel>> UserLoad(GenericRequest<UserLoadInModel> model, Boolean isSubProcess);

        public Task<GenericResult<DealerListOutModel>> DealerList(GenericRequest<DealerListInModel> inModel, Boolean isSubProcess);
        public Task<GenericResult<DealerGetOutModel>> DealerGet(GenericRequest<DealerGetInModel> inModel, Boolean isSubProcess);
        public Task<GenericResult<DealerPutOutModel>> DealerPut(GenericRequest<DealerPutInModel> inModel, Boolean isSubProcess);


        public Task<GenericResult<FinancialAdvisorListOutModel>> FinancialAdvisorList(GenericRequest<FinancialAdvisorListInModel> inModel, Boolean isSubProcess);
        public Task<GenericResult<FinancialAdvisorGetOutModel>> FinancialAdvisorGet(GenericRequest<FinancialAdvisorGetInModel> inModel, Boolean isSubProcess);
        public Task<GenericResult<FinancialAdvisorPutOutModel>> FinancialAdvisorPut(GenericRequest<FinancialAdvisorPutInModel> inModel, Boolean isSubProcess);


        public Task<GenericResult<CompanyListOutModel>> CompanyList(GenericRequest<CompanyListInModel> inModel, Boolean isSubProcess);
        public Task<GenericResult<CompanyGetOutModel>> CompanyGet(GenericRequest<CompanyGetInModel> inModel, Boolean isSubProcess);
        public Task<GenericResult<CompanyPutOutModel>> CompanyPut(GenericRequest<CompanyPutInModel> inModel, Boolean isSubProcess);


        public Task<GenericResult<UserCompanyListOutModel>> UserCompanyList(GenericRequest<UserCompanyListInModel> inModel, Boolean isSubProcess);
        public Task<GenericResult<UserCompanyGetOutModel>> UserCompanyGet(GenericRequest<UserCompanyGetInModel> inModel, Boolean isSubProcess);
        public Task<GenericResult<UserCompanyPutOutModel>> UserCompanyPut(GenericRequest<UserCompanyPutInModel> inModel, Boolean isSubProcess);

        public Task<GenericResult<UserListOutModel>> UserList(GenericRequest<UserListInModel> model, Boolean isSubProcess);
        public Task<GenericResult<UserGetOutModel>> UserGet(GenericRequest<UserGetInModel> inModel, Boolean isSubProcess);
        public Task<GenericResult<UserPutOutModel>> UserPut(GenericRequest<UserPutInModel> inModel, Boolean isSubProcess);

        public Task<GenericResult<UserDealerListOutModel>> UserDealerList(GenericRequest<UserDealerListInModel> inModel, Boolean isSubProcess);
        public Task<GenericResult<UserDealerGetOutModel>> UserDealerGet(GenericRequest<UserDealerGetInModel> inModel, Boolean isSubProcess);
        public Task<GenericResult<UserDealerPutOutModel>> UserDealerPut(GenericRequest<UserDealerPutInModel> inModel, Boolean isSubProcess);

        public Task<GenericResult<UserFinancialAdvisorListOutModel>> UserFinancialAdvisorList(GenericRequest<UserFinancialAdvisorListInModel> inModel, Boolean isSubProcess);
        public Task<GenericResult<UserFinancialAdvisorGetOutModel>> UserFinancialAdvisorGet(GenericRequest<UserFinancialAdvisorGetInModel> inModel, Boolean isSubProcess);
        public Task<GenericResult<UserFinancialAdvisorPutOutModel>> UserFinancialAdvisorPut(GenericRequest<UserFinancialAdvisorPutInModel> inModel, Boolean isSubProcess);

    }


}