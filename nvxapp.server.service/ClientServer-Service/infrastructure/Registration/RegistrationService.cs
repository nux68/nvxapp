using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using nvxapp.server.Base;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Account;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Account.Models;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Email;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Legal;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Registration.Models;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Site;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Helpers;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;
using Serilog;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using nvxapp.server.data.Localization;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.Registration
{
    /*
     Registrazione di una nuova azienda o di un nuovo studio dallo showcase, senza login, in due tempi
     (Tipo della richiesta: TipoRegistrazione.Azienda o TipoRegistrazione.Studio, scelto nella pagina):
      1. CompanyRegister: controlla i dati, salva la richiesta (CompanyRegistrationRequest) e invia
         all'email indicata il link di conferma, valido ScadenzaOre ore. Non crea ancora niente.
      2. CompanyRegisterConfirm: dal link, crea l'azienda nel ramo DEMO (studio DEMO del centro DEMO,
         creati da PopolateDB) con la stessa creazione del menu "Aziende" (AccountService.CompanyPut):
         stessi utenti principali (gli amministratori con i nomi scelti nella pagina) e, nei rami applicativi, gli stessi applicativi attivati e
         inizializzati sulle nuove aziende. Gli utenti ricevono la password scelta alla registrazione;
         all'email arriva il riepilogo degli utenti creati con il link di accesso (senza password).
         Per lo studio: si crea nel centro DEMO con la stessa creazione del menu "Studi"
         (AccountService.FinancialAdvisorPut), con il power admin e l'admin dello studio; applicativi
         dello studio non attivati (li attiva il centro).
     Non si usa EmailConfirmed di Identity: gli utenti nascono anche dai menu, senza registrazione.
     Gli errori di compilazione dei dati tornano come messaggi (MessageType.Error), mostrati dalla pagina.
     Indirizzo del link: App:PublicUrl di appsettings (es. https://miosito.it), altrimenti l'origine
     della pagina che ha chiesto la registrazione.
    */
    public class RegistrationService : ServiceBase, IRegistrationService
    {
        // chiave del ramo in cui nascono le aziende registrate (Dealer e FinancialAdvisor)
        public const string RamoDemo = "DEMO";

        public const int ScadenzaOre = 24;
        private const int PasswordMinLength = 8;
        private const int RagioneSocialeMinLength = 3;
        private const int RagioneSocialeMaxLength = 40;
        // richieste in attesa ammesse per lo stesso indirizzo email (contro gli invii ripetuti)
        private const int RichiesteMaxPerMail = 3;
        // pagina dello showcase che riceve il link e pagina di accesso (nell'email di riepilogo)
        private const string PaginaConferma = "/confirm-email";
        private const string PaginaLogin = "/login";
        // suffissi degli utenti creati con l'azienda (CompanyPut; "_User" nei rami che creano anche il dipendente).
        // Gli amministratori possono avere i nomi scelti nella pagina: i suffissi danno quelli predefiniti
        private const string SuffissoPowerAdmin = "_PowerAdmin";
        private const string SuffissoAdmin = "_Admin";
        private const string SuffissoUser = "_User";
        // nomi scelti per gli amministratori: lettere, cifre, '_', '.' e '-'
        private const int UserNameMinLength = 3;
        private const int UserNameMaxLength = 50;
        private static readonly Regex UserNameCaratteri = new Regex("^[A-Za-z0-9_.-]+$");

        private readonly IAccountService _accountService;
        private readonly IEmailService _emailService;
        private readonly ICompanyRepository _companyRepository;
        private readonly IUserCompanyRepository _userCompanyRepository;
        private readonly IUserFinancialAdvisorRepository _userFinancialAdvisorRepository;
        private readonly IDealerRepository _dealerRepository;
        private readonly IFinancialAdvisorRepository _financialAdvisorRepository;
        private readonly ICompanyRegistrationRequestRepository _companyRegistrationRequestRepository;
        private readonly ILegalAcceptanceManager _legalAcceptanceManager;
        private readonly IBaseConfigurationRepository _baseConfigurationRepository;

        public RegistrationService(IMapper mapper,
                                   UserManager<ApplicationUser> userManager,
                                   IAspNetUsersRepository aspNetUsersRepository,
                                   IOptions<JwtParameter> jwtParameter,
                                   IHttpContextAccessor httpContextAccessor,
                                   IConfiguration configuration,

                                   IAccountService accountService,
                                   IEmailService emailService,
                                   ICompanyRepository companyRepository,
                                   IUserCompanyRepository userCompanyRepository,
                                   IUserFinancialAdvisorRepository userFinancialAdvisorRepository,
                                   IDealerRepository dealerRepository,
                                   IFinancialAdvisorRepository financialAdvisorRepository,
                                   ICompanyRegistrationRequestRepository companyRegistrationRequestRepository,
                                   ILegalAcceptanceManager legalAcceptanceManager,
                                   IBaseConfigurationRepository baseConfigurationRepository) : base(mapper, userManager, aspNetUsersRepository, jwtParameter, configuration, httpContextAccessor)
        {
            _accountService = accountService;
            _emailService = emailService;
            _companyRepository = companyRepository;
            _userCompanyRepository = userCompanyRepository;
            _userFinancialAdvisorRepository = userFinancialAdvisorRepository;
            _dealerRepository = dealerRepository;
            _financialAdvisorRepository = financialAdvisorRepository;
            _companyRegistrationRequestRepository = companyRegistrationRequestRepository;
            _legalAcceptanceManager = legalAcceptanceManager;
            _baseConfigurationRepository = baseConfigurationRepository;
        }

        public virtual async Task<GenericResult<CompanyRegisterOutModel>> CompanyRegister(GenericRequest<CompanyRegisterInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                CompanyRegisterOutModel retVal = new CompanyRegisterOutModel();

                // iscrizioni chiuse dal SuperUser (BETA53): si rifiuta qui, lato server, qualunque cosa mostri la pagina. Le richieste gia' fatte
                // prima della chiusura si possono ancora confermare dal link ricevuto
                if (await _baseConfigurationRepository.GetFreeSignupsClosedAsync())
                {
                    retVal.AddMessage(InfrastructureMessages.Get("RegistrationClosed"), MessageType.Error);
                    return retVal;
                }

                var data = model.Data ?? new CompanyRegisterInModel();
                string descrizione = StringHelper.RemoveSpecialCharacters(data.RagioneSociale?.Trim()) ?? string.Empty;
                string mail = data.Mail?.Trim() ?? string.Empty;
                string pw = data.Pw ?? string.Empty;
                TipoRegistrazione tipo = Enum.IsDefined(data.Tipo) ? data.Tipo : TipoRegistrazione.Azienda;

                // dati della richiesta
                if (descrizione.Length < RagioneSocialeMinLength || descrizione.Length > RagioneSocialeMaxLength)
                    retVal.AddMessage(InfrastructureMessages.Get("RegistrationCompanyNameLength", RagioneSocialeMinLength, RagioneSocialeMaxLength), MessageType.Error);
                if (!MailValida(mail))
                    retVal.AddMessage(InfrastructureMessages.Get("RegistrationInvalidEmail"), MessageType.Error);
                if (pw.Length < PasswordMinLength)
                    retVal.AddMessage(InfrastructureMessages.Get("PasswordTooShort", PasswordMinLength), MessageType.Error);
                // condizioni, informativa e DPA (BETA64): tutte e tre accettate, con le versioni che il server ha in vigore
                if (!data.AccettaCondizioni || !data.AccettaInformativa || !data.AccettaDpa)
                    retVal.AddMessage(InfrastructureMessages.Get("RegistrationTermsNotAccepted"), MessageType.Error);
                else if (!VersioniLegaliCorrenti(data))
                    retVal.AddMessage(InfrastructureMessages.Get("RegistrationLegalVersionChanged"), MessageType.Error);
                if (retVal.Messages.Any())
                    return retVal;

                if (!_emailService.Configured || (tipo == TipoRegistrazione.Studio ? CentroDemo() : StudioDemo()) == 0)
                {
                    Log.Warning("Registrazione non disponibile: invio email non configurato o ramo DEMO mancante.");
                    retVal.AddMessage(InfrastructureMessages.Get("RegistrationUnavailable"), MessageType.Error);
                    return retVal;
                }

                await EliminaRichiesteScadute();

                // nome gia' usato da un'azienda (o da uno studio), dagli utenti che si creerebbero o da un'altra richiesta in attesa
                string? nomeOccupato = await NomeNonDisponibile(descrizione, tipo);
                if (nomeOccupato != null)
                {
                    retVal.AddMessage(nomeOccupato, MessageType.Error);
                    return retVal;
                }
                // nomi degli amministratori: validi e non gia' usati
                string powerAdminUserName = NomeUtente(data.PowerAdminUserName, descrizione, SuffissoPowerAdmin);
                string adminUserName = NomeUtente(data.AdminUserName, descrizione, SuffissoAdmin);
                foreach (var errore in await ErroriNomiUtenti(descrizione, powerAdminUserName, adminUserName))
                    retVal.AddMessage(errore, MessageType.Error);
                if (retVal.Messages.Any())
                    return retVal;

                var stessoNome = RichiesteInAttesa().Where(x => x.Descrizione.ToUpper() == descrizione.ToUpper()).ToList();
                if (stessoNome.Any(x => !string.Equals(x.Mail, mail, StringComparison.OrdinalIgnoreCase)))
                {
                    retVal.AddMessage(InfrastructureMessages.Get("RegistrationNameNotAvailable", descrizione), MessageType.Error);
                    return retVal;
                }
                if (RichiesteInAttesa().Count(x => x.Mail.ToUpper() == mail.ToUpper()) >= RichiesteMaxPerMail + stessoNome.Count)
                {
                    retVal.AddMessage(InfrastructureMessages.Get("RegistrationTooManyPending"), MessageType.Error);
                    return retVal;
                }

                // stesso nome e stessa email: la nuova richiesta sostituisce la precedente (nuovo link, anche se cambia il tipo)
                foreach (var vecchia in stessoNome)
                    await _companyRegistrationRequestRepository.DeleteAsync(vecchia);

                string token = NuovoToken();
                var richiesta = await _companyRegistrationRequestRepository.CreateAsync(new CompanyRegistrationRequest()
                {
                    Descrizione = descrizione,
                    Mail = mail,
                    PasswordHash = _userManager.PasswordHasher.HashPassword(new ApplicationUser(), pw),
                    PowerAdminUserName = powerAdminUserName,
                    AdminUserName = adminUserName,
                    Tipo = tipo,
                    TokenHash = HashToken(token),
                    ExpiresAt = DateTime.Now.AddHours(ScadenzaOre),
                    // accettazione fatta ora, con le versioni del server (non quelle mandate dal client): alla conferma diventa l'accettazione dell'amministratore
                    AcceptedAt = DateTime.Now,
                    AcceptedIp = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString(),
                    TermsVersion = LegalDocumentCatalog.Get(LegalDocumentType.Terms).Version,
                    PrivacyVersion = LegalDocumentCatalog.Get(LegalDocumentType.Privacy).Version,
                    DpaVersion = LegalDocumentCatalog.Get(LegalDocumentType.Dpa).Version
                });

                try
                {
                    await InviaEmailConferma(mail, descrizione, tipo, LinkConferma(token));
                }
                catch (Exception e)
                {
                    Log.Error(e, "Registrazione: invio dell'email di conferma a {mail} non riuscito.", mail);
                    await _companyRegistrationRequestRepository.DeleteAsync(richiesta);
                    retVal.AddMessage(InfrastructureMessages.Get("RegistrationConfirmEmailSendFailed"), MessageType.Error);
                    return retVal;
                }

                retVal.Mail = mail;
                retVal.ScadenzaOre = ScadenzaOre;

                await Task.Delay(DelayAsyncMethod);
                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<CompanyRegisterConfirmOutModel>> CompanyRegisterConfirm(GenericRequest<CompanyRegisterConfirmInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                CompanyRegisterConfirmOutModel retVal = new CompanyRegisterConfirmOutModel();

                string token = model.Data?.Token?.Trim() ?? string.Empty;
                var richiesta = string.IsNullOrEmpty(token) ? null : _companyRegistrationRequestRepository.FindByTokenHash(HashToken(token));
                if (richiesta == null)
                {
                    retVal.AddMessage(InfrastructureMessages.Get("RegistrationConfirmLinkInvalid"), MessageType.Error);
                    return retVal;
                }

                // gia' confermata (es. link aperto due volte): si mostrano gli utenti creati
                if (richiesta.ConfirmedAt != null && richiesta.IdCompany != null)
                {
                    await RiempiAzienda(retVal, richiesta.IdCompany.Value);
                    return retVal;
                }
                if (richiesta.ConfirmedAt != null && richiesta.IdFinancialAdvisor != null)
                {
                    await RiempiStudio(retVal, richiesta.IdFinancialAdvisor.Value);
                    return retVal;
                }

                if (richiesta.ExpiresAt < DateTime.Now)
                {
                    await _companyRegistrationRequestRepository.DeleteAsync(richiesta);
                    retVal.AddMessage(InfrastructureMessages.Get("RegistrationConfirmLinkExpired", ScadenzaOre), MessageType.Error);
                    return retVal;
                }

                // il nome dell'azienda (o dello studio) o quelli degli amministratori possono essere stati presi nel frattempo
                // (es. azienda, studio o utente creati dal menu)
                bool studio = richiesta.Tipo == TipoRegistrazione.Studio;
                string? nomeOccupato = await NomeNonDisponibile(richiesta.Descrizione, richiesta.Tipo);
                int idPadre = studio ? CentroDemo() : StudioDemo();
                if (nomeOccupato != null || idPadre == 0)
                {
                    retVal.AddMessage(nomeOccupato ?? InfrastructureMessages.Get("RegistrationUnavailable"), MessageType.Error);
                    return retVal;
                }
                string powerAdminUserName = NomeUtente(richiesta.PowerAdminUserName, richiesta.Descrizione, SuffissoPowerAdmin);
                string adminUserName = NomeUtente(richiesta.AdminUserName, richiesta.Descrizione, SuffissoAdmin);
                var erroriNomi = await ErroriNomiUtenti(richiesta.Descrizione, powerAdminUserName, adminUserName);
                if (erroriNomi.Any())
                {
                    foreach (var errore in erroriNomi)
                        retVal.AddMessage(errore, MessageType.Error);
                    return retVal;
                }

                // creazione come dal menu "Aziende" dello studio DEMO o dal menu "Studi" del centro DEMO.
                // Gli utenti nascono con una password provvisoria, sostituita subito da quella scelta.
                List<string> idUtenti;
                if (studio)
                {
                    int idStudio = await CreaStudio(richiesta, idPadre, powerAdminUserName, adminUserName);
                    if (idStudio == 0)
                    {
                        retVal.AddMessage(InfrastructureMessages.Get("RegistrationFailed"), MessageType.Error);
                        return retVal;
                    }
                    richiesta.IdFinancialAdvisor = idStudio;
                    idUtenti = _userFinancialAdvisorRepository.FindAll(x => x.IdFinancialAdvisor == idStudio).Select(x => x.IdAspNetUsers).ToList();
                }
                else
                {
                    int idAzienda = await CreaAzienda(richiesta, idPadre, powerAdminUserName, adminUserName);
                    if (idAzienda == 0)
                    {
                        retVal.AddMessage(InfrastructureMessages.Get("RegistrationFailed"), MessageType.Error);
                        return retVal;
                    }
                    richiesta.IdCompany = idAzienda;
                    idUtenti = _userCompanyRepository.FindAll(x => x.IdCompany == idAzienda).Select(x => x.IdAspNetUsers).ToList();
                }

                // password scelta alla registrazione per tutti gli utenti creati
                var amministratori = new List<string>();
                foreach (var idAspNetUsers in idUtenti)
                {
                    var user = await _userManager.FindByIdAsync(idAspNetUsers);
                    if (user == null)
                        continue;
                    user.PasswordHash = richiesta.PasswordHash;
                    await _userManager.UpdateSecurityStampAsync(user);
                    if ((await _userManager.GetRolesAsync(user)).Contains(studio ? "FinancialAdvisorPowerAdmin" : "CompanyPowerAdmin"))
                        amministratori.Add(idAspNetUsers);
                }
                await SalvaAccettazioniAsync(richiesta, studio, amministratori);

                // richiesta confermata: la password cifrata non serve piu'
                richiesta.ConfirmedAt = DateTime.Now;
                richiesta.PasswordHash = string.Empty;
                await _companyRegistrationRequestRepository.UpdateAsync(richiesta);

                if (studio)
                    await RiempiStudio(retVal, richiesta.IdFinancialAdvisor!.Value);
                else
                    await RiempiAzienda(retVal, richiesta.IdCompany!.Value);

                // riepilogo delle utenze per email (solo alla prima conferma): se non parte,
                // l'azienda o lo studio resta creato e gli utenti si vedono comunque nella pagina
                try
                {
                    await InviaEmailRiepilogo(richiesta.Mail, retVal.Descrizione, richiesta.Tipo, retVal.Users);
                }
                catch (Exception e)
                {
                    Log.Warning(e, "Registrazione: invio del riepilogo delle utenze a {mail} non riuscito.", richiesta.Mail);
                }

                await Task.Delay(DelayAsyncMethod);
                return retVal;
            }, isSubProcess);
        }

        // le versioni mostrate dal client sono quelle in vigore sul server (BETA64): il client non decide mai la versione che si salva
        private static bool VersioniLegaliCorrenti(CompanyRegisterInModel data)
            => string.Equals(data.VersioneCondizioni, LegalDocumentCatalog.Get(LegalDocumentType.Terms).Version, StringComparison.Ordinal)
               && string.Equals(data.VersioneInformativa, LegalDocumentCatalog.Get(LegalDocumentType.Privacy).Version, StringComparison.Ordinal)
               && string.Equals(data.VersioneDpa, LegalDocumentCatalog.Get(LegalDocumentType.Dpa).Version, StringComparison.Ordinal);

        // accettazione fatta alla richiesta -> accettazione dell'amministratore creato (BETA64): chi, quando, quali versioni. Se non si riesce a salvare
        // (o la richiesta e' precedente a questa funzione) la registrazione resta valida e l'amministratore accettera' al primo accesso (LegalAcceptanceManager)
        private async Task SalvaAccettazioniAsync(CompanyRegistrationRequest richiesta, bool studio, List<string> amministratori)
        {
            if (richiesta.AcceptedAt == null || richiesta.TermsVersion == null || richiesta.PrivacyVersion == null || richiesta.DpaVersion == null)
                return;
            try
            {
                await _legalAcceptanceManager.RecordAsync(amministratori, studio ? null : richiesta.IdCompany, richiesta.AcceptedAt.Value, richiesta.AcceptedIp,
                                                          richiesta.TermsVersion, richiesta.PrivacyVersion, richiesta.DpaVersion);
            }
            catch (Exception e)
            {
                Log.Warning(e, "Registrazione: accettazione dei documenti legali della richiesta {Id} non salvata.", richiesta.Id);
            }
        }

        // azienda nello studio DEMO, come dal menu "Aziende" (0 = non creata)
        private async Task<int> CreaAzienda(CompanyRegistrationRequest richiesta, int idFinancialAdvisor, string powerAdminUserName, string adminUserName)
        {
            var reqPut = new GenericRequest<CompanyPutInModel>();
            reqPut.Data = new CompanyPutInModel();
            reqPut.Data.CompanyEdit = new CompanyEditModel()
            {
                IdCompany = 0,
                Descrizione = richiesta.Descrizione,
                Mail = richiesta.Mail,
                Pw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)),
                PowerAdminUserName = powerAdminUserName,
                AdminUserName = adminUserName
            };

            ((_accountService as ServiceBase)!).tokenProperty = new TokenProperty()
            {
                FinancialAdvisor = idFinancialAdvisor.ToString(),
                Dealer = (_financialAdvisorRepository.FindById(idFinancialAdvisor)?.IdDealer ?? 0).ToString()
            };
            var resPut = await _accountService.CompanyPut(reqPut, true);

            if (!resPut.Success || resPut.Data == null)
                return 0;
            return resPut.Data.CompanyEdit.IdCompany;
        }

        // studio nel centro DEMO, come dal menu "Studi" (0 = non creato)
        private async Task<int> CreaStudio(CompanyRegistrationRequest richiesta, int idDealer, string powerAdminUserName, string adminUserName)
        {
            var reqPut = new GenericRequest<FinancialAdvisorPutInModel>();
            reqPut.Data = new FinancialAdvisorPutInModel();
            reqPut.Data.FinancialAdvisorEdit = new FinancialAdvisorEditModel()
            {
                IdFinancialAdvisor = 0,
                Descrizione = richiesta.Descrizione,
                Mail = richiesta.Mail,
                Pw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)),
                PowerAdminUserName = powerAdminUserName,
                AdminUserName = adminUserName,
                Applications = null
            };

            ((_accountService as ServiceBase)!).tokenProperty = new TokenProperty()
            {
                Dealer = idDealer.ToString()
            };
            var resPut = await _accountService.FinancialAdvisorPut(reqPut, true);

            if (!resPut.Success || resPut.Data == null)
                return 0;
            int idStudio = resPut.Data.FinancialAdvisorEdit.IdFinancialAdvisor;
            // lo studio nasce anche se gli utenti non si creano: senza utenti la registrazione non e' riuscita
            return idStudio != 0 && _userFinancialAdvisorRepository.FindAll(x => x.IdFinancialAdvisor == idStudio).Any() ? idStudio : 0;
        }

        // verifica dei nomi degli amministratori mentre si compila la pagina (vuoti = quelli predefiniti)
        public virtual async Task<GenericResult<CompanyRegisterUserNamesCheckOutModel>> CompanyRegisterUserNamesCheck(GenericRequest<CompanyRegisterUserNamesCheckInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                CompanyRegisterUserNamesCheckOutModel retVal = new CompanyRegisterUserNamesCheckOutModel();

                var data = model.Data ?? new CompanyRegisterUserNamesCheckInModel();
                string descrizione = StringHelper.RemoveSpecialCharacters(data.RagioneSociale?.Trim()) ?? string.Empty;
                string powerAdminUserName = NomeUtente(data.PowerAdminUserName, descrizione, SuffissoPowerAdmin);
                string adminUserName = NomeUtente(data.AdminUserName, descrizione, SuffissoAdmin);

                retVal.PowerAdminUserNameError = await NomeUtenteNonDisponibile(powerAdminUserName, descrizione) ?? string.Empty;
                retVal.AdminUserNameError = await NomeUtenteNonDisponibile(adminUserName, descrizione) ?? string.Empty;
                if (retVal.AdminUserNameError.Length == 0 && string.Equals(powerAdminUserName, adminUserName, StringComparison.OrdinalIgnoreCase))
                    retVal.AdminUserNameError = InfrastructureMessages.Get("RegistrationUserNamesEqual");

                await Task.Delay(DelayAsyncMethod);
                return retVal;
            }, isSubProcess);
        }

        // studio creato e suoi utenti, prima il PowerAdmin che gestisce lo studio
        private async Task RiempiStudio(CompanyRegisterConfirmOutModel retVal, int idFinancialAdvisor)
        {
            retVal.Tipo = TipoRegistrazione.Studio;
            retVal.IdFinancialAdvisor = idFinancialAdvisor;
            retVal.Descrizione = _financialAdvisorRepository.FindById(idFinancialAdvisor)?.Descrizione ?? string.Empty;
            await RiempiUtenti(retVal, _userFinancialAdvisorRepository.FindAll(x => x.IdFinancialAdvisor == idFinancialAdvisor).Select(x => x.IdAspNetUsers).ToList(),
                               new[] { "FinancialAdvisorPowerAdmin", "FinancialAdvisorAdmin" });
        }

        // azienda creata e suoi utenti, prima il PowerAdmin che gestisce l'azienda
        private async Task RiempiAzienda(CompanyRegisterConfirmOutModel retVal, int idCompany)
        {
            retVal.Tipo = TipoRegistrazione.Azienda;
            retVal.IdCompany = idCompany;
            retVal.Descrizione = _companyRepository.FindById(idCompany)?.Descrizione ?? string.Empty;
            await RiempiUtenti(retVal, _userCompanyRepository.FindAll(x => x.IdCompany == idCompany).Select(x => x.IdAspNetUsers).ToList(),
                               new[] { "CompanyPowerAdmin", "CompanyAdmin", "User" });
        }

        // utenti creati con i ruoli, nell'ordine dei ruoli indicati
        private async Task RiempiUtenti(CompanyRegisterConfirmOutModel retVal, List<string> idUtenti, string[] ordineRuoli)
        {
            foreach (var idAspNetUsers in idUtenti)
            {
                var user = await _userManager.FindByIdAsync(idAspNetUsers);
                if (user?.UserName == null)
                    continue;
                retVal.Users.Add(new CompanyRegisterUserModel()
                {
                    UserName = user.UserName,
                    Roles = new List<string>(await _userManager.GetRolesAsync(user))
                });
            }
            retVal.Users = retVal.Users.OrderBy(u => u.Roles.Select(r => Array.IndexOf(ordineRuoli, r)).Where(i => i >= 0).DefaultIfEmpty(ordineRuoli.Length).Min()).ToList();
        }

        // messaggio se il nome e' gia' di un'azienda (o di uno studio, se si registra uno studio)
        // o degli utenti che si creerebbero, altrimenti null
        private async Task<string?> NomeNonDisponibile(string descrizione, TipoRegistrazione tipo)
        {
            string descrizioneNorm = descrizione.ToUpper();
            if (tipo == TipoRegistrazione.Studio)
                return _financialAdvisorRepository.FindAll(x => x.Descrizione != null && x.Descrizione.ToUpper() == descrizioneNorm).Any()
                    ? InfrastructureMessages.Get("RegistrationStudioAlreadyExists", descrizione)
                    : null;

            if (_companyRepository.FindAll(x => x.Descrizione != null && x.Descrizione.ToUpper() == descrizioneNorm).Any())
                return InfrastructureMessages.Get("RegistrationCompanyAlreadyExists", descrizione);

            // utente dipendente (nei rami che lo creano): ha sempre il nome predefinito
            if (await _userManager.FindByNameAsync(descrizione + SuffissoUser) != null)
                return InfrastructureMessages.Get("RegistrationNameNotAvailable", descrizione);

            return null;
        }

        // nome scelto per un amministratore, o quello predefinito se non indicato
        private static string NomeUtente(string? scelto, string descrizione, string suffisso)
            => string.IsNullOrWhiteSpace(scelto) ? descrizione + suffisso : scelto.Trim();

        // errori sui nomi degli amministratori (nessuno = si possono creare)
        private async Task<List<string>> ErroriNomiUtenti(string descrizione, string powerAdminUserName, string adminUserName)
        {
            var errori = new List<string>();
            foreach (var userName in new[] { powerAdminUserName, adminUserName })
            {
                string? errore = await NomeUtenteNonDisponibile(userName, descrizione);
                if (errore != null)
                    errori.Add(errore);
            }
            if (!errori.Any() && string.Equals(powerAdminUserName, adminUserName, StringComparison.OrdinalIgnoreCase))
                errori.Add(InfrastructureMessages.Get("RegistrationUserNamesEqual"));
            return errori;
        }

        // messaggio se il nome di un amministratore non e' valido, e' gia' di un utente, e' quello del
        // dipendente dell'azienda o e' riservato da un'altra richiesta in attesa; altrimenti null.
        // Le richieste con la stessa ragione sociale non contano: vengono sostituite o bloccano gia' il nome
        private async Task<string?> NomeUtenteNonDisponibile(string userName, string descrizione)
        {
            if (userName.Length < UserNameMinLength || userName.Length > UserNameMaxLength || !UserNameCaratteri.IsMatch(userName))
                return InfrastructureMessages.Get("RegistrationUserNameInvalid", userName, UserNameMinLength, UserNameMaxLength);

            if (string.Equals(userName, descrizione + SuffissoUser, StringComparison.OrdinalIgnoreCase)
                || await _userManager.FindByNameAsync(userName) != null)
                return InfrastructureMessages.Get("RegistrationUserNameTaken", userName);

            string descrizioneNorm = descrizione.ToUpper();
            bool riservato = RichiesteInAttesa()
                .Where(x => x.Descrizione.ToUpper() != descrizioneNorm)
                .Any(x => new[]
                {
                    NomeUtente(x.PowerAdminUserName, x.Descrizione, SuffissoPowerAdmin),
                    NomeUtente(x.AdminUserName, x.Descrizione, SuffissoAdmin),
                    x.Descrizione + SuffissoUser
                }.Contains(userName, StringComparer.OrdinalIgnoreCase));
            return riservato ? InfrastructureMessages.Get("RegistrationUserNameTaken", userName) : null;
        }

        private List<CompanyRegistrationRequest> RichiesteInAttesa()
            => _companyRegistrationRequestRepository.FindAll(x => x.ConfirmedAt == null && x.ExpiresAt >= DateTime.Now).ToList();

        private async Task EliminaRichiesteScadute()
        {
            foreach (var scaduta in _companyRegistrationRequestRepository.FindAll(x => x.ConfirmedAt == null && x.ExpiresAt < DateTime.Now).ToList())
                await _companyRegistrationRequestRepository.DeleteAsync(scaduta);
        }

        private async Task InviaEmailConferma(string mail, string descrizione, TipoRegistrazione tipo, string link)
        {
            string intro = tipo == TipoRegistrazione.Studio ? "RegistrationConfirmEmailIntroStudio" : "RegistrationConfirmEmailIntro";
            string sito = SiteName.Value;
            string linkHtml = WebUtility.HtmlEncode(link);
            string subject = InfrastructureMessages.Get("RegistrationConfirmEmailSubject", sito, descrizione);
            string html = $@"<div style=""font-family:Arial,Helvetica,sans-serif;font-size:15px;color:#222;max-width:560px"">
  <h2 style=""margin:0 0 16px 0"">{WebUtility.HtmlEncode(sito)}</h2>
  <p>{Html(intro, $"<b>{WebUtility.HtmlEncode(descrizione)}</b>")}</p>
  <p>{Html("RegistrationConfirmEmailOpenLink", ScadenzaOre)}</p>
  <p style=""margin:24px 0""><a href=""{linkHtml}"" style=""background:#ff7a00;color:#fff;padding:12px 22px;border-radius:22px;text-decoration:none;font-weight:bold"">{Html("RegistrationConfirmEmailButton")}</a></p>
  <p style=""color:#666;font-size:13px"">{Html("EmailButtonFallback")}<br>{linkHtml}</p>
  <p style=""color:#666;font-size:13px"">{Html("RegistrationConfirmEmailIgnore")}</p>
</div>";
            string text = $"{sito}\n\n{InfrastructureMessages.Get(intro, descrizione)}\n" +
                          $"{InfrastructureMessages.Get("RegistrationConfirmEmailOpenLink", ScadenzaOre)}\n{link}\n\n" +
                          InfrastructureMessages.Get("RegistrationConfirmEmailIgnore");
            await _emailService.SendAsync(mail, subject, html, text);
        }

        // azienda o studio attivato: utenti creati con i ruoli e link di accesso (la password e' quella
        // scelta alla registrazione e non si invia)
        private async Task InviaEmailRiepilogo(string mail, string descrizione, TipoRegistrazione tipo, List<CompanyRegisterUserModel> users)
        {
            string suffisso = tipo == TipoRegistrazione.Studio ? "Studio" : string.Empty;
            string sito = SiteName.Value;
            string linkLogin = BaseUrl() + PaginaLogin;
            string linkHtml = WebUtility.HtmlEncode(linkLogin);
            string righeHtml = string.Join("", users.Select(u =>
                $@"<tr><td style=""padding:8px 12px;border-bottom:1px solid #eee;font-weight:bold"">{WebUtility.HtmlEncode(u.UserName)}</td>" +
                $@"<td style=""padding:8px 12px;border-bottom:1px solid #eee;color:#666"">{WebUtility.HtmlEncode(string.Join(", ", u.Roles))}</td></tr>"));
            string righeTesto = string.Join("\n", users.Select(u => $"  - {u.UserName} ({string.Join(", ", u.Roles)})"));

            string subject = InfrastructureMessages.Get("RegistrationSummaryEmailSubject" + suffisso, sito, descrizione);
            string html = $@"<div style=""font-family:Arial,Helvetica,sans-serif;font-size:15px;color:#222;max-width:560px"">
  <h2 style=""margin:0 0 16px 0"">{WebUtility.HtmlEncode(sito)}</h2>
  <p>{Html("RegistrationSummaryEmailIntro" + suffisso, $"<b>{WebUtility.HtmlEncode(descrizione)}</b>")}</p>
  <table style=""border-collapse:collapse;margin:16px 0"">{righeHtml}</table>
  <p>{Html("RegistrationSummaryEmailPassword")}</p>
  <p style=""margin:24px 0""><a href=""{linkHtml}"" style=""background:#ff7a00;color:#fff;padding:12px 22px;border-radius:22px;text-decoration:none;font-weight:bold"">{Html("RegistrationSummaryEmailButton")}</a></p>
  <p style=""color:#666;font-size:13px"">{Html("RegistrationSummaryEmailKeep")}</p>
</div>";
            string text = $"{sito}\n\n{InfrastructureMessages.Get("RegistrationSummaryEmailIntro" + suffisso, descrizione)}\n{righeTesto}\n\n" +
                          $"{InfrastructureMessages.Get("RegistrationSummaryEmailPassword")}\n{InfrastructureMessages.Get("RegistrationSummaryEmailLoginFrom", linkLogin)}";
            await _emailService.SendAsync(mail, subject, html, text);
        }

        // testo della chiave per l'HTML delle email: si codifica il testo, i parametri arrivano gia' pronti per l'HTML
        private static string Html(string key, params object?[] htmlArgs)
            => string.Format(System.Globalization.CultureInfo.CurrentCulture, WebUtility.HtmlEncode(InfrastructureMessages.Get(key)), htmlArgs);

        // indirizzo della pagina di conferma
        private string LinkConferma(string token)
            => BaseUrl() + PaginaConferma + "?token=" + Uri.EscapeDataString(token);

        // indirizzo del sito: App:PublicUrl, altrimenti l'origine della pagina chiamante (SiteUrl)
        private string BaseUrl() => SiteUrl.Base(_configuration, _httpContextAccessor);

        // token del link (solo nell'email) e suo hash (nel database)
        private static string NuovoToken()
            => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static string HashToken(string token)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        // centro DEMO (0 se manca): ci nascono gli studi registrati
        private int CentroDemo()
            => _dealerRepository.FindAll(x => x.Descrizione == RamoDemo).FirstOrDefault()?.Id ?? 0;

        // studio DEMO del centro DEMO (0 se manca): ci nascono le aziende registrate
        private int StudioDemo()
        {
            int idDealer = CentroDemo();
            if (idDealer == 0)
                return 0;
            return _financialAdvisorRepository.FindAll(x => x.IdDealer == idDealer && x.Descrizione == RamoDemo).FirstOrDefault()?.Id ?? 0;
        }

        private static bool MailValida(string mail)
        {
            if (string.IsNullOrWhiteSpace(mail) || mail.Length > 256)
                return false;
            try
            {
                var address = new System.Net.Mail.MailAddress(mail);
                return address.Address == mail && mail.Contains('.');
            }
            catch
            {
                return false;
            }
        }
    }

    public interface IRegistrationService : IServiceBase
    {
        Task<GenericResult<CompanyRegisterOutModel>> CompanyRegister(GenericRequest<CompanyRegisterInModel> model, Boolean isSubProcess);
        Task<GenericResult<CompanyRegisterConfirmOutModel>> CompanyRegisterConfirm(GenericRequest<CompanyRegisterConfirmInModel> model, Boolean isSubProcess);
        Task<GenericResult<CompanyRegisterUserNamesCheckOutModel>> CompanyRegisterUserNamesCheck(GenericRequest<CompanyRegisterUserNamesCheckInModel> model, Boolean isSubProcess);
    }
}
