using nvxapp.server.data.Localization;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using nvxapp.server.Base;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Entities.Tenant;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.data.Repositories.Tenant.GestionePresenze;
using nvxapp.server.service.ClientServer_Service.GestionePresenze._utility;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Az_CfgService;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Az_CfgService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.ContatoriService;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.ContatoriService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Az_SediRepartoService;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Az_SediRepartoService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_GiustificativiService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_RichiestaService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_TimbraturaService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.TimeSheet_EngineService;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.TimeSheet_EngineService.Models;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Account;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Account.Models;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Notification;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;
using Serilog;
using nvxapp.server.data.Repositories.Tenant.Common;

/*  chi chiama cosa

USER     
	certellino
		GetAll4User
	richiesta
		GetAll4User
		
ADMIN		
	certellino
		GetAll4User
	richiesta
		GetAll4Admin
		
POWERADMIN			
	certellino
		GetAll4User
	richiesta
		GetAll4Admin	 

 */



using nvxapp.server.service.ClientServer_Service.GestionePresenze.TurniService;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.SmartWorkingService;

namespace nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_RichiestaService
{

    public class Dip_GG_RichiestaService : ServiceBase, IDip_GG_RichiestaService
    {
        private readonly IAccountService _accountService;
        private readonly IAz_CfgService _az_CfgService;
        private readonly IAz_SediRepartoService _az_SediRepartoService;


        private readonly IGestionePresenzeUserUtility _gestionePresenzeUserUtility;
        private readonly IDip_GG_RichiestaCommonRepository _dip_GG_RichiestaRepository;
        private readonly IDip_GG_TimbraturaRepository _dip_GG_TimbraturaRepository;
        private readonly IDip_GG_GiustificativiRepository _dip_GG_GiustificativiRepository;
        private readonly IDip_GG_NotaSpesaRepository _dip_GG_NotaSpesaRepository;
        private readonly IDip_GG_NotaSpesa_AllegatoRepository _dip_GG_NotaSpesa_AllegatoRepository;
        private readonly IPar_TipoSpesaRepository _par_TipoSpesaRepository;
        private readonly IDip_RapportoAutovettureCommonRepository _dip_RapportoAutovettureRepository;

        private readonly IPar_GiustificativiRepository _par_GiustificativiRepository;
        private readonly IContatoriService _contatoriService;

        private readonly IDip_AnagraficaRepository _dip_AnagraficaRepository;
        private readonly IDip_RapportoLavoroRepository _dip_RapportoLavoroRepository;
        private readonly IAz_SediRepartoUserRepository _az_SediRepartoUserRepository;
        private readonly ITimeSheet_EngineService_OnlyCalculate _timeSheet_EngineService;
        private readonly IGestionePresenzeOreTeoriche _gestionePresenzeOreTeoriche;
        private readonly IRichiestaNotifier _richiestaNotifier;
        private readonly IDip_TurnoScambioHandler _turnoScambioHandler;
        private readonly ILavoroAgileUtility _lavoroAgileUtility;
        private readonly INotificationSender _notificationSender;

        public Dip_GG_RichiestaService(IMapper mapper,
                                  UserManager<ApplicationUser> userManager,
                                  IAspNetUsersRepository aspNetUsersRepository,
                                  IOptions<JwtParameter> jwtParameter,
                                  IHttpContextAccessor httpContextAccessor,
                                  IConfiguration configuration,

                                  IAz_CfgService az_CfgService,
                                  IAccountService accountService,
                                  IAz_SediRepartoService az_SediRepartoService,
                                  IAz_SediRepartoUserRepository az_SediRepartoUserRepository,
                                  IDip_AnagraficaRepository dip_AnagraficaRepository,
                                  IDip_RapportoLavoroRepository dip_RapportoLavoroRepository,
                                  IGestionePresenzeUserUtility gestionePresenzeUserUtility,
                                  IDip_GG_RichiestaCommonRepository dip_GG_RichiestaRepository,
                                  IDip_GG_TimbraturaRepository dip_GG_TimbraturaRepository,
                                  IDip_GG_NotaSpesaRepository dip_GG_NotaSpesaRepository,
                                  IDip_GG_NotaSpesa_AllegatoRepository dip_GG_NotaSpesa_AllegatoRepository,
                                  IPar_TipoSpesaRepository par_TipoSpesaRepository,
                                  IDip_RapportoAutovettureCommonRepository dip_RapportoAutovettureRepository,
                                  ITimeSheet_EngineService_OnlyCalculate timeSheet_EngineService,
                                  IDip_GG_GiustificativiRepository dip_GG_GiustificativiRepository,
                                  IPar_GiustificativiRepository par_GiustificativiRepository,
                                  IContatoriService contatoriService,
                                  IGestionePresenzeOreTeoriche gestionePresenzeOreTeoriche,
                                  IRichiestaNotifier richiestaNotifier,
                                  IDip_TurnoScambioHandler turnoScambioHandler,
                                  ILavoroAgileUtility lavoroAgileUtility,
                                  INotificationSender notificationSender) : base(mapper, userManager, aspNetUsersRepository, jwtParameter, configuration, httpContextAccessor)
        {
            _accountService = accountService;
            _az_CfgService = az_CfgService;
            _az_SediRepartoService = az_SediRepartoService;
            _gestionePresenzeUserUtility = gestionePresenzeUserUtility;
            _dip_GG_RichiestaRepository = dip_GG_RichiestaRepository;
            _dip_GG_TimbraturaRepository = dip_GG_TimbraturaRepository;
            _dip_GG_GiustificativiRepository = dip_GG_GiustificativiRepository;
            _dip_GG_NotaSpesaRepository = dip_GG_NotaSpesaRepository;
            _dip_GG_NotaSpesa_AllegatoRepository = dip_GG_NotaSpesa_AllegatoRepository;
            _par_TipoSpesaRepository = par_TipoSpesaRepository;
            _dip_RapportoAutovettureRepository = dip_RapportoAutovettureRepository;
            _dip_AnagraficaRepository = dip_AnagraficaRepository;
            _dip_RapportoLavoroRepository = dip_RapportoLavoroRepository;
            _az_SediRepartoUserRepository = az_SediRepartoUserRepository;
            _timeSheet_EngineService = timeSheet_EngineService;
            _par_GiustificativiRepository = par_GiustificativiRepository;
            _contatoriService = contatoriService;
            _gestionePresenzeOreTeoriche = gestionePresenzeOreTeoriche;
            _richiestaNotifier = richiestaNotifier;
            _turnoScambioHandler = turnoScambioHandler;
            _lavoroAgileUtility = lavoroAgileUtility;
            _notificationSender = notificationSender;

        }

        /// <summary>
        /// Ritorna la lista di Dip_GG_Richiesta NON filtrata secondo i criteri di approvazione, utile per una view utente e HR che deve vedere tutto
        /// </summary>
        /// <param name="model"></param>
        /// <param name="isSubProcess"></param>
        /// <returns></returns>
        public virtual async Task<GenericResult<Dip_GG_Richiesta_GetAll4User_OutModel>> GetAll4User(GenericRequest<Dip_GG_Richiesta_GetAll4User_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new Dip_GG_Richiesta_GetAll4User_OutModel();

                string userId = string.IsNullOrEmpty(model.Data.IdAspNetUsers) ? this.CurrentUserId : model.Data.IdAspNetUsers;

                User_DATA_COMB_DipAna_DipRapp user_DATA_COMB_DipAna_DipRapp = await _gestionePresenzeUserUtility.Get_DipAna_DipRapp(userId, true);

                if (user_DATA_COMB_DipAna_DipRapp != null && user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro != null)
                {
                    var idDip_RapportoLavoro = new List<int>();
                    idDip_RapportoLavoro.Add(user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id);

                    List<Dip_GG_Richiesta> richiesta = await Get_Dip_GG_Richiesta(idDip_RapportoLavoro, model.Data.Year, model.Data.Month, vistaApprovatore: userId != this.CurrentUserId);


                    retVal.Dip_GG_Richiesta = _mapper.Map<List<Dip_GG_RichiestaModel>>(richiesta);
                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        /// <summary>
        /// Ritorna la lista di Dip_GG_Richiesta FILTRATA secondo i criteri di approvazione, utile per una view di amministratore con approvazione gerarchica
        /// </summary>
        /// <param name="model"></param>
        /// <param name="isSubProcess"></param>
        /// <returns></returns>
        public virtual async Task<GenericResult<Dip_GG_Richiesta_GetAll4Admin_OutModel>> GetAll4Admin(GenericRequest<Dip_GG_Richiesta_GetAll4Admin_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new Dip_GG_Richiesta_GetAll4Admin_OutModel();

                var req = new GenericRequest<UserCompanyListInModel>();
                var res = await _accountService.UserCompanyList(req, true);
                if (res.Success && res.Data != null)
                {
                    var UserCompanyList = res.Data.UserCompanyList;
                    List<string?> idAspNetUsers = UserCompanyList.Select(x => x.IdAspNetUsers).ToList();
                    List<int> idDip_Anagrafica = _dip_AnagraficaRepository.FindAll(x => idAspNetUsers.Contains(x.IdAspNetUsers)).Select(x => x.Id).ToList();
                    List<int> idDip_RapportoLavoro = _dip_RapportoLavoroRepository.FindAll(x => idDip_Anagrafica.Contains(x.IdDip_Anagrafica)).Select(x => x.Id).ToList();

                    List<Dip_GG_Richiesta> richiesta = await Get_Dip_GG_Richiesta(idDip_RapportoLavoro, model.Data.Year, model.Data.Month, vistaApprovatore: true);

                    // filtro sulla fase corrente (revoca se presente, altrimenti richiesta); l'ordine resta quello di Get_Dip_GG_Richiesta
                    if (model.Data.Filtro == Dip_GG_Richiesta_Filtro.DaApprovare)
                        richiesta = richiesta.Where(x => InApprovazione(x)).ToList();
                    else if (model.Data.Filtro == Dip_GG_Richiesta_Filtro.Approvate)
                        // approvate: anche con l'annullamento respinto o ritirato (restano approvate), non con l'annullamento approvato
                        richiesta = richiesta.Where(x => nvxapp.server.service.ClientServer_Service.Infrastructure.Request.RichiestaRegole.StatoComune(x) == nvxapp.server.service.ClientServer_Service.Infrastructure.Request.RequestState.Approvata).ToList();

                    retVal.Dip_GG_Richiesta = _mapper.Map<List<Dip_GG_RichiestaModel>>(richiesta);
                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }

        // stati di una fase (richiesta o revoca) gia' approvata
        private static readonly List<StatoRichiesta> StatiApprovati = new List<StatoRichiesta>
        {
            StatoRichiesta.Approvata, StatoRichiesta.Diretta
        };

        // fase corrente (revoca se presente, altrimenti richiesta) ancora da decidere
        private static bool InApprovazione(Dip_GG_Richiesta richiesta)
            => StatiInApprovazione.Contains(richiesta.RevocaStato ?? richiesta.RichiestaStato);

        // stati di una fase (richiesta o revoca) ancora da decidere
        private static readonly List<StatoRichiesta> StatiInApprovazione = new List<StatoRichiesta>
        {
            StatoRichiesta.Immessa, StatoRichiesta.ApprovazioneInCorso, StatoRichiesta.ParzialmenteApprovata
        };

        /// <summary>
        /// Contatori del menu "Richieste":
        ///  - InAttesa: richieste dell'utente con la fase corrente (revoca se presente, altrimenti richiesta) ancora da decidere
        ///  - DaApprovare (solo con Admin): richieste dell'azienda che l'utente puo' approvare adesso. Con un solo
        ///    approvatore (SigleAdmin) quelle immesse; con l'approvazione multilivello solo quelle in cui l'utente e'
        ///    tra gli approvatori e non ha ancora dato la sua approvazione (in gerarchia: dopo l'approvatore precedente)
        /// </summary>
        public virtual async Task<GenericResult<Dip_GG_Richiesta_Count_OutModel>> RichiestaCount(GenericRequest<Dip_GG_Richiesta_Count_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new Dip_GG_Richiesta_Count_OutModel();

                User_DATA_COMB_DipAna_DipRapp user_DATA_COMB_DipAna_DipRapp = await _gestionePresenzeUserUtility.Get_DipAna_DipRapp(this.CurrentUserId, true);
                if (user_DATA_COMB_DipAna_DipRapp != null && user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro != null)
                {
                    int idDip_RapportoLavoro = user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id;
                    retVal.InAttesa = QueryInApprovazione(new List<int> { idDip_RapportoLavoro })
                                          .AsEnumerable()
                                          .Count(x => StatiInApprovazione.Contains(x.RevocaStato ?? x.RichiestaStato));
                }

                if (model.Data.Admin)
                {
                    var resAz_Cfg = await _az_CfgService.Az_CfgGet(new GenericRequest<Az_Cfg_Get_InModel>(), true);
                    var res = await _accountService.UserCompanyList(new GenericRequest<UserCompanyListInModel>(), true);
                    if (resAz_Cfg.Success && resAz_Cfg.Data != null && resAz_Cfg.Data.Az_Cfg != null && res.Success && res.Data != null)
                    {
                        var approvazioneTipo = resAz_Cfg.Data.Az_Cfg.ApprovazioneTipo;

                        List<string?> idAspNetUsers = res.Data.UserCompanyList.Select(x => x.IdAspNetUsers).ToList();
                        List<int> idDip_Anagrafica = _dip_AnagraficaRepository.FindAll(x => idAspNetUsers.Contains(x.IdAspNetUsers)).Select(x => x.Id).ToList();
                        List<int> idDip_RapportoLavoro = _dip_RapportoLavoroRepository.FindAll(x => idDip_Anagrafica.Contains(x.IdDip_Anagrafica)).Select(x => x.Id).ToList();

                        foreach (var item in QueryInApprovazione(idDip_RapportoLavoro).ToList())
                        {
                            StatoRichiesta stato = item.RevocaStato ?? item.RichiestaStato;

                            if (approvazioneTipo == TipoApprovazione.SigleAdmin)
                            {
                                if (stato == StatoRichiesta.Immessa)
                                    retVal.DaApprovare++;
                                continue;
                            }

                            if (!StatiInApprovazione.Contains(stato))
                                continue;

                            var lista = Approvatori(item.RevocaStato != null ? item.RevocaApprovazioneData : item.RichiestaApprovazioneData);
                            int idxReq = lista.FindIndex(x => x.IdAspNetUsers == this.CurrentUserId);
                            if (idxReq < 0 || lista[idxReq].RichiestaStato != StatoRichiesta.Immessa)
                                continue;

                            if (approvazioneTipo == TipoApprovazione.AllAdminHierarchy && idxReq > 0 && lista[idxReq - 1].RichiestaStato != StatoRichiesta.Approvata)
                                continue;

                            retVal.DaApprovare++;
                        }
                    }
                }

                return retVal;
            }, isSubProcess);
        }

        // richieste dei rapporti di lavoro con la richiesta o la revoca ancora da decidere
        private IQueryable<Dip_GG_Richiesta> QueryInApprovazione(List<int> idDip_RapportoLavoro)
        {
            return _dip_GG_RichiestaRepository.FindAll(x => x.IdDip_RapportoLavoro != null && idDip_RapportoLavoro.Contains(x.IdDip_RapportoLavoro.Value) &&
                                                            (StatiInApprovazione.Contains(x.RichiestaStato) ||
                                                             (x.RevocaStato != null && StatiInApprovazione.Contains(x.RevocaStato.Value))));
        }

        private static List<Dip_GG_Richiesta_Stato_Cronology> Approvatori(string? json)
        {
            return !string.IsNullOrEmpty(json)
                ? JsonConvert.DeserializeObject<List<Dip_GG_Richiesta_Stato_Cronology>>(json) ?? new List<Dip_GG_Richiesta_Stato_Cronology>()
                : new List<Dip_GG_Richiesta_Stato_Cronology>();
        }

        // avvisa (SignalR) chi vede le richieste: il dipendente, gli approvatori e gli amministratori dell'azienda
        private async Task NotifyRichieste(List<int> idDip_GG_Richiesta)
        {
            try
            {
                var richieste = _dip_GG_RichiestaRepository.FindAll(x => idDip_GG_Richiesta.Contains(x.Id)).ToList();
                if (richieste.Count == 0)
                    return;

                var recipients = new List<string>();

                var idDip_RapportoLavoro = richieste.Select(x => x.IdDip_RapportoLavoro).Distinct().ToList();
                var idDip_Anagrafica = _dip_RapportoLavoroRepository.FindAll(x => idDip_RapportoLavoro.Contains(x.Id)).Select(x => x.IdDip_Anagrafica).ToList();
                recipients.AddRange(_dip_AnagraficaRepository.FindAll(x => idDip_Anagrafica.Contains(x.Id)).Select(x => x.IdAspNetUsers).ToList());

                foreach (var item in richieste)
                {
                    recipients.AddRange(Approvatori(item.RichiestaApprovazioneData).Select(x => x.IdAspNetUsers));
                    recipients.AddRange(Approvatori(item.RevocaApprovazioneData).Select(x => x.IdAspNetUsers));
                }

                var reqAdmin = new GenericRequest<UserCompanyListInModel>();
                reqAdmin.Data.FilteredRoles = new List<string> { "CompanyAdmin", "CompanyPowerAdmin" };
                var resAdmin = await _accountService.UserCompanyList(reqAdmin, true);
                if (resAdmin.Success && resAdmin.Data != null)
                    recipients.AddRange(resAdmin.Data.UserCompanyList.Select(x => x.IdAspNetUsers ?? string.Empty));

                await _richiestaNotifier.RichiestaNotifierAsync(recipients, new RichiestaNotifierData { IdDip_GG_Richiesta = idDip_GG_Richiesta });
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Richieste {IdDip_GG_Richiesta}: notifica non inviata", idDip_GG_Richiesta);
            }
        }

        public virtual async Task<GenericResult<Dip_GG_Richiesta_Send_OutModel>> Send(GenericRequest<Dip_GG_Richiesta_Send_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new Dip_GG_Richiesta_Send_OutModel();

                string userId = string.IsNullOrEmpty(model.Data.IdAspNetUsers) ? this.CurrentUserId : model.Data.IdAspNetUsers;

                User_DATA_COMB_DipAna_DipRapp user_DATA_COMB_DipAna_DipRapp = await _gestionePresenzeUserUtility.Get_DipAna_DipRapp(userId, true);

                if (user_DATA_COMB_DipAna_DipRapp != null && user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro != null)
                {
                    Dip_GG_Richiesta dip_GG_Richiesta = _mapper.Map<Dip_GG_Richiesta>(model.Data.Dip_GG_Richiesta);
                    dip_GG_Richiesta.IdDip_RapportoLavoro = user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id;

                    dip_GG_Richiesta.RichiestaStato = model.Data.FromHR ? StatoRichiesta.Approvata : StatoRichiesta.Immessa;

                    // nota spese: le spese (con gli allegati) arrivano nel corpo della richiesta; si controllano
                    // e il periodo della richiesta va dalla prima all'ultima spesa
                    Dip_GG_Richiesta_Body_NotaSpesa? notaSpesa = null;
                    if (dip_GG_Richiesta.RichiestaTipo == TipoRichiesta.NotaSpesa)
                    {
                        try { notaSpesa = string.IsNullOrEmpty(dip_GG_Richiesta.Dati) ? null : JsonConvert.DeserializeObject<Dip_GG_Richiesta_Body_NotaSpesa>(dip_GG_Richiesta.Dati); }
                        catch { notaSpesa = null; }

                        int.TryParse(this.CurrentCompany, out int idCompanyNota);
                        var aziendaNota = await _gestionePresenzeUserUtility.Get_AzAna_AzSedi_AzReparto_Az_Cfg(idCompanyNota, true);
                        var tipiSpesa = _par_TipoSpesaRepository.FindAll(x => x.IdAz_Anagrafica == (aziendaNota.az_Anagrafica != null ? aziendaNota.az_Anagrafica.Id : 0))
                                                                .Select(x => x.Id).ToList();

                        var erroreNota = CalcolaRimborsiKm(notaSpesa, aziendaNota.az_Anagrafica != null ? aziendaNota.az_Anagrafica.Id : 0, dip_GG_Richiesta.IdDip_RapportoLavoro.Value)
                                         ?? Dip_GG_NotaSpesaService.Dip_GG_NotaSpesaService.ValidaNotaSpesa(notaSpesa, tipiSpesa);
                        if (erroreNota == null && notaSpesa!.Spese!.Any(s => s.Id != null || (s.Allegati ?? new()).Any(a => a.Id != null)))
                            erroreNota = AttendanceTrackingMessages.Get("NewExpenseReportWithSavedItems");
                        if (erroreNota != null)
                        {
                            retVal.Messages.Add(new Message(erroreNota, MessageType.Exception));
                            return retVal;
                        }

                        dip_GG_Richiesta.Data = notaSpesa!.Spese!.Min(x => x.Data).Date;
                        dip_GG_Richiesta.DataA = notaSpesa.Spese!.Max(x => x.Data).Date;
                    }

                    // dal client non si movimentano i giorni fuori dal rapporto di lavoro (le chiamate interne del motore sono gia' nel rapporto)
                    if (!isSubProcess)
                    {
                        var fuoriRapporto = _gestionePresenzeUserUtility.VerificaGiorniNelRapporto(dip_GG_Richiesta.IdDip_RapportoLavoro.Value, dip_GG_Richiesta.Data, dip_GG_Richiesta.DataA < dip_GG_Richiesta.Data ? dip_GG_Richiesta.Data : dip_GG_Richiesta.DataA);
                        if (fuoriRapporto != null)
                        {
                            retVal.Messages.Add(new Message(fuoriRapporto, MessageType.Exception));
                            return retVal;
                        }

                        // richiesta di timbratura del dipendente: solo su un'attivita' consentita (l'HR puo' usarne anche altre)
                        if (dip_GG_Richiesta.RichiestaTipo == TipoRichiesta.Timbratura && !model.Data.FromHR && dip_GG_Richiesta.Dati != null)
                        {
                            var body = JsonConvert.DeserializeObject<Dip_GG_Richiesta_Body_Timbratura>(dip_GG_Richiesta.Dati);
                            if (body != null && body.IdAz_SubCommessaAttivita > 0)
                            {
                                var nonConsentita = await _gestionePresenzeUserUtility.VerificaAttivitaConsentita(dip_GG_Richiesta.IdDip_RapportoLavoro.Value, body.IdAz_SubCommessaAttivita);
                                if (nonConsentita != null)
                                {
                                    retVal.Messages.Add(new Message(nonConsentita, MessageType.Exception));
                                    return retVal;
                                }
                            }
                        }
                    }

                    var RichiestaApprovazioneData = new List<Dip_GG_Richiesta_Stato_Cronology>();

                    var reqSediRep = new GenericRequest<Az_SediReparto_Get4User_InModel>();
                    reqSediRep.Data.IdAspNetUsers = userId;
                    var resSediRep = await _az_SediRepartoService.Get4User(reqSediRep, true);
                    if (resSediRep.Success && resSediRep.Data != null)
                    {
                        List<int> az_SediReparto = resSediRep.Data.Az_SediReparto.Select(x => x.Id).ToList();

                        var sediRepartoUser = _az_SediRepartoUserRepository.FindAll(x => az_SediReparto.Contains(x.IdAz_SediReparto) && x.EnabledToAdmin && x.EnabledToApproval)
                                                                           .GroupBy(x => x.IdAspNetUsers)
                                                                           .Select(g => new
                                                                           {
                                                                               IdAspNetUsers = g.Key,
                                                                               ApprovalZOrder = g.Min(x => x.ApprovalZOrder) // oppure Max, Average, First, ecc.
                                                                           })
                                                                           .OrderBy(x => x.ApprovalZOrder)
                                                                           .ToList();

                        if (sediRepartoUser.Count > 0)
                        {
                            foreach (var item in sediRepartoUser)
                            {
                                //TODO ELIMINARE serve x debug
                                var applicationUser = await _userManager.FindByIdAsync(item.IdAspNetUsers);
                                if (applicationUser != null)
                                {
                                    StatoRichiesta statoRichiesta = StatoRichiesta.Immessa;

                                    if (model.Data.FromHR)
                                        if (item.IdAspNetUsers == CurrentUserId)
                                            statoRichiesta = StatoRichiesta.Approvata;



                                    RichiestaApprovazioneData.Add(new Dip_GG_Richiesta_Stato_Cronology()
                                    {
                                        IdAspNetUsers = item.IdAspNetUsers,
                                        RichiestaStato = statoRichiesta,
                                        Data = DateTime.Now,
                                        //TODO ELIMINARE serve x debug
                                        UsrName_DEB = applicationUser.UserName
                                    });
                                }

                            }

                            var RevocaApprovazioneData = new List<Dip_GG_Richiesta_Stato_Cronology>();

                            dip_GG_Richiesta.RichiestaApprovazioneData = JsonConvert.SerializeObject(RichiestaApprovazioneData, Formatting.Indented);
                            dip_GG_Richiesta.RevocaApprovazioneData = JsonConvert.SerializeObject(RevocaApprovazioneData, Formatting.Indented);

                            // ── Validazione contatori ───────────────────────────────────────
                            if (dip_GG_Richiesta.RichiestaTipo == TipoRichiesta.Giustificativo)
                            {
                                // giustificativo a importo: serve un importo positivo (euro, 2 decimali)
                                var erroreImporto = ControllaImportoRichiesta(dip_GG_Richiesta);
                                if (erroreImporto != null)
                                {
                                    retVal.Messages.Add(new Message(erroreImporto, MessageType.Exception));
                                    return retVal;
                                }

                                // giustificativo a ore: l'ora di inizio (dalle) e' obbligatoria
                                var erroreDalle = ControllaDalleRichiesta(dip_GG_Richiesta);
                                if (erroreDalle != null)
                                {
                                    retVal.Messages.Add(new Message(erroreDalle, MessageType.Exception));
                                    return retVal;
                                }

                                var orePerGiorno = OreGiustificativoPerGiorno(dip_GG_Richiesta, user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id);
                                if (orePerGiorno.Count == 0)
                                {
                                    retVal.Messages.Add(new Message(AttendanceTrackingMessages.Get("RequestedPeriodNoWorkingDays"), MessageType.Exception));
                                    return retVal;
                                }

                                // lavoro agile (AT-SW.2): accordo valido e firmato, giorni consentiti e limite settimanale
                                var bodyGiust = JsonConvert.DeserializeObject<Dip_GG_Richiesta_Body_Giustificativo>(dip_GG_Richiesta.Dati);
                                if (bodyGiust != null && _lavoroAgileUtility.IsGiustificativoLavoroAgile(bodyGiust.IdPar_Giustificativi))
                                {
                                    int.TryParse(this.CurrentCompany, out int idCompanySW);
                                    var erroreSW = await _lavoroAgileUtility.ValidaRichiestaAsync(idCompanySW, user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id, orePerGiorno.Keys);
                                    if (erroreSW != null)
                                    {
                                        retVal.Messages.Add(new Message(erroreSW, MessageType.Exception));
                                        return retVal;
                                    }
                                }

                                var validazione = await ValidaContatoriAsync(
                                    dip_GG_Richiesta,
                                    user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id,
                                    TimeSpan.FromTicks(orePerGiorno.Values.Sum(x => x.Ticks)));

                                if (validazione.Bloccante)
                                {
                                    retVal.Messages.Add(new Message(validazione.Messaggio!, MessageType.Exception));
                                    return retVal;
                                }

                                if (!string.IsNullOrEmpty(validazione.Messaggio))
                                    retVal.Messages.Add(new Message(validazione.Messaggio, MessageType.Warning));
                            }
                            // ────────────────────────────────────────────────────────────────

                            dip_GG_Richiesta = await SalvaRichiestaAsync(dip_GG_Richiesta);

                            retVal.Dip_GG_Richiesta.Add(_mapper.Map<Dip_GG_RichiestaModel>(dip_GG_Richiesta));

                            switch (dip_GG_Richiesta.RichiestaTipo)
                            {
                                case TipoRichiesta.Timbratura:
                                    var timbr = await Add_Dip_GG_Timbratura(dip_GG_Richiesta, user_DATA_COMB_DipAna_DipRapp);
                                    if (timbr != null)
                                        retVal.Dip_GG_Timbratura.Add(_mapper.Map<Dip_GG_TimbraturaModel>(timbr));

                                    break;

                                case TipoRichiesta.Giustificativo:
                                    var giust = await Add_Dip_GG_Giustificativi(dip_GG_Richiesta, user_DATA_COMB_DipAna_DipRapp);
                                    if (giust != null)
                                        retVal.Dip_GG_Giustificativi.Add(_mapper.Map<Dip_GG_GiustificativiModel>(giust));

                                    break;
                                case TipoRichiesta.NotaSpesa:
                                    dip_GG_Richiesta = await Add_Dip_GG_NotaSpesa(dip_GG_Richiesta, notaSpesa!);
                                    retVal.Dip_GG_Richiesta[retVal.Dip_GG_Richiesta.Count - 1] = _mapper.Map<Dip_GG_RichiestaModel>(dip_GG_Richiesta);
                                    break;
                            }

                            // la nota spese non tocca il cartellino
                            if(!model.Data.ExcludeRicalc && dip_GG_Richiesta.RichiestaTipo != TipoRichiesta.NotaSpesa)
                                await CalculateGiorno(dip_GG_Richiesta.IdDip_RapportoLavoro.Value, dip_GG_Richiesta.Data);

                            if (!isSubProcess)
                                await NotifyRichieste(new List<int> { dip_GG_Richiesta.Id });

                        }
                        else
                        {
                            //TODO GESTIRE COMUNICAZIONE SERVER CON ERRORI != EXCEPTION
                            retVal.Messages.Add(new Message(AttendanceTrackingMessages.Get("NoApproverEnabled"), MessageType.Exception));
                        }

                    }

                }



                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }

        /// <summary>
        /// Modifica di una nota spese da parte del dipendente che l'ha inviata, finche' non e' approvata
        /// (immessa o in approvazione, senza revoca). Le spese mandate con Id si aggiornano, quelle nuove si
        /// aggiungono, quelle assenti si tolgono; lo stesso per gli allegati. La nota torna "Immessa" e le
        /// approvazioni gia' date si azzerano: chi approva deve rivedere la versione modificata.
        /// </summary>
        public virtual async Task<GenericResult<Dip_GG_Richiesta_NotaSpesaUpdate_OutModel>> NotaSpesaUpdate(GenericRequest<Dip_GG_Richiesta_NotaSpesaUpdate_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new Dip_GG_Richiesta_NotaSpesaUpdate_OutModel();

                var richiesta = _dip_GG_RichiestaRepository.FindAll(x => x.Id == model.Data.IdDip_GG_Richiesta).FirstOrDefault();
                if (richiesta == null || richiesta.RichiestaTipo != TipoRichiesta.NotaSpesa)
                    throw new UserMessageException(AttendanceTrackingMessages.Get("ExpenseReportNotFound"));

                // solo il dipendente che l'ha inviata
                var utente = await _gestionePresenzeUserUtility.Get_DipAna_DipRapp(this.CurrentUserId, false);
                bool propria = utente?.dip_Anagrafica != null &&
                               _dip_RapportoLavoroRepository.FindAll(r => r.Id == richiesta.IdDip_RapportoLavoro && r.IdDip_Anagrafica == utente.dip_Anagrafica.Id).Any();
                if (!propria)
                    throw new UserMessageException(AttendanceTrackingMessages.Get("ExpenseReportOnlyOwn"));

                var modificabile = new[] { StatoRichiesta.Immessa, StatoRichiesta.ApprovazioneInCorso, StatoRichiesta.ParzialmenteApprovata };
                if (!modificabile.Contains(richiesta.RichiestaStato) || richiesta.RevocaStato != null)
                {
                    retVal.Messages.Add(new Message(AttendanceTrackingMessages.Get("ExpenseReportNotEditable"), MessageType.Exception));
                    return retVal;
                }

                Dip_GG_Richiesta_Body_NotaSpesa? notaSpesa;
                try { notaSpesa = JsonConvert.DeserializeObject<Dip_GG_Richiesta_Body_NotaSpesa>(model.Data.Dati); }
                catch { notaSpesa = null; }

                int.TryParse(this.CurrentCompany, out int idCompany);
                var azienda = await _gestionePresenzeUserUtility.Get_AzAna_AzSedi_AzReparto_Az_Cfg(idCompany, true);
                var tipiSpesa = _par_TipoSpesaRepository.FindAll(x => x.IdAz_Anagrafica == (azienda.az_Anagrafica != null ? azienda.az_Anagrafica.Id : 0)).Select(x => x.Id).ToList();

                var errore = CalcolaRimborsiKm(notaSpesa, azienda.az_Anagrafica != null ? azienda.az_Anagrafica.Id : 0, richiesta.IdDip_RapportoLavoro ?? 0)
                             ?? Dip_GG_NotaSpesaService.Dip_GG_NotaSpesaService.ValidaNotaSpesa(notaSpesa, tipiSpesa);

                // le spese e gli allegati con Id devono essere di questa nota
                var speseSalvate = _dip_GG_NotaSpesaRepository.FindAll(x => x.IdDip_GG_Richiesta == richiesta.Id).ToList();
                var idSpeseSalvate = speseSalvate.Select(x => x.Id).ToList();
                var allegatiSalvati = _dip_GG_NotaSpesa_AllegatoRepository.FindAll(x => idSpeseSalvate.Contains(x.IdDip_GG_NotaSpesa))
                    .Select(x => new { x.Id, x.IdDip_GG_NotaSpesa, x.Dimensione }).ToList();
                if (errore == null)
                {
                    foreach (var spesa in notaSpesa!.Spese!)
                    {
                        if (spesa.Id != null && !idSpeseSalvate.Contains(spesa.Id.Value))
                            errore = AttendanceTrackingMessages.Get("ExpenseNotInReport");
                        foreach (var a in (spesa.Allegati ?? new()).Where(a => a.Id != null))
                            if (spesa.Id == null || !allegatiSalvati.Any(x => x.Id == a.Id && x.IdDip_GG_NotaSpesa == spesa.Id))
                                errore = AttendanceTrackingMessages.Get("AttachmentNotInExpense");
                    }
                }
                if (errore == null)
                {
                    // limite complessivo: allegati tenuti + nuovi
                    long byteTenuti = notaSpesa!.Spese!.SelectMany(s => s.Allegati ?? new()).Where(a => a.Id != null)
                                                       .Sum(a => (long)allegatiSalvati.First(x => x.Id == a.Id).Dimensione);
                    long byteNuovi = notaSpesa.Spese!.SelectMany(s => s.Allegati ?? new()).Where(a => a.Id == null)
                                                     .Sum(a => (long)(((a.Contenuto ?? string.Empty).Length * 3) / 4));
                    if (byteTenuti + byteNuovi > Dip_GG_NotaSpesaService.Dip_GG_NotaSpesaService.AllegatiMaxByteRichiesta)
                        errore = AttendanceTrackingMessages.Get("ExpenseReportAttachmentsTooLarge", Dip_GG_NotaSpesaService.Dip_GG_NotaSpesaService.AllegatiMaxByteRichiesta / (1024 * 1024));
                }
                if (errore == null)
                {
                    var dal = notaSpesa!.Spese!.Min(x => x.Data).Date;
                    var al = notaSpesa.Spese!.Max(x => x.Data).Date;
                    errore = _gestionePresenzeUserUtility.VerificaGiorniNelRapporto(richiesta.IdDip_RapportoLavoro ?? 0, dal, al);
                }
                if (errore != null)
                {
                    retVal.Messages.Add(new Message(errore, MessageType.Exception));
                    return retVal;
                }

                // spese tolte (con i loro allegati)
                var idTenute = notaSpesa!.Spese!.Where(s => s.Id != null).Select(s => s.Id!.Value).ToList();
                foreach (var tolta in speseSalvate.Where(s => !idTenute.Contains(s.Id)))
                    await _dip_GG_NotaSpesaRepository.DeleteAsync(tolta);

                foreach (var spesa in notaSpesa.Spese!)
                {
                    Dip_GG_NotaSpesa dettaglio;
                    if (spesa.Id != null)
                    {
                        dettaglio = speseSalvate.First(s => s.Id == spesa.Id);
                        dettaglio.Data = spesa.Data.Date;
                        dettaglio.IdPar_TipoSpesa = spesa.IdPar_TipoSpesa;
                        dettaglio.Importo = Math.Round(spesa.Importo, 2);
                        dettaglio.Descrizione = spesa.Descrizione?.Trim();
                        dettaglio.Km = spesa.Km;
                        dettaglio.IdDip_RapportoAutovetture = spesa.IdDip_RapportoAutovetture;
                        dettaglio.RichiestaStato = StatoRichiesta.Immessa;
                        dettaglio = await _dip_GG_NotaSpesaRepository.UpsertAsync(dettaglio);

                        // allegati tolti
                        var allegatiTenuti = (spesa.Allegati ?? new()).Where(a => a.Id != null).Select(a => a.Id!.Value).ToList();
                        var daTogliere = _dip_GG_NotaSpesa_AllegatoRepository.FindAll(x => x.IdDip_GG_NotaSpesa == dettaglio.Id && !allegatiTenuti.Contains(x.Id)).ToList();
                        if (daTogliere.Count > 0)
                            await _dip_GG_NotaSpesa_AllegatoRepository.DeleteRangeAsync(daTogliere);
                    }
                    else
                    {
                        dettaglio = await _dip_GG_NotaSpesaRepository.UpsertAsync(new Dip_GG_NotaSpesa
                        {
                            IdDip_RapportoLavoro = richiesta.IdDip_RapportoLavoro ?? 0,
                            IdDip_GG_Richiesta = richiesta.Id,
                            RichiestaStato = StatoRichiesta.Immessa,
                            Data = spesa.Data.Date,
                            IdPar_TipoSpesa = spesa.IdPar_TipoSpesa,
                            Importo = Math.Round(spesa.Importo, 2),
                            Descrizione = spesa.Descrizione?.Trim(),
                            Km = spesa.Km,
                            IdDip_RapportoAutovetture = spesa.IdDip_RapportoAutovetture
                        });
                    }

                    // allegati nuovi
                    foreach (var allegato in (spesa.Allegati ?? new()).Where(a => a.Id == null))
                    {
                        var contenuto = Convert.FromBase64String(allegato.Contenuto);
                        await _dip_GG_NotaSpesa_AllegatoRepository.UpsertAsync(new Dip_GG_NotaSpesa_Allegato
                        {
                            IdDip_GG_NotaSpesa = dettaglio.Id,
                            NomeFile = Path.GetFileName(allegato.NomeFile ?? "allegato"),
                            ContentType = allegato.ContentType.ToLowerInvariant(),
                            Dimensione = contenuto.Length,
                            Contenuto = contenuto
                        });
                    }
                }

                // richiesta: periodo, riepilogo, di nuovo "Immessa" con le approvazioni azzerate
                var approvazioni = !string.IsNullOrEmpty(richiesta.RichiestaApprovazioneData)
                    ? JsonConvert.DeserializeObject<List<Dip_GG_Richiesta_Stato_Cronology>>(richiesta.RichiestaApprovazioneData) ?? new List<Dip_GG_Richiesta_Stato_Cronology>()
                    : new List<Dip_GG_Richiesta_Stato_Cronology>();
                foreach (var a in approvazioni)
                {
                    a.RichiestaStato = StatoRichiesta.Immessa;
                    a.Data = DateTime.Now;
                }
                richiesta.RichiestaApprovazioneData = JsonConvert.SerializeObject(approvazioni, Formatting.Indented);
                richiesta.RichiestaStato = StatoRichiesta.Immessa;
                richiesta.Data = notaSpesa.Spese!.Min(x => x.Data).Date;
                richiesta.DataA = notaSpesa.Spese!.Max(x => x.Data).Date;
                richiesta.Dati = JsonConvert.SerializeObject(new Dip_GG_Richiesta_Body_NotaSpesa
                {
                    Descrizione = (notaSpesa.Descrizione ?? string.Empty).Trim(),
                    Totale = notaSpesa.Spese!.Sum(x => Math.Round(x.Importo, 2)),
                    NumeroSpese = notaSpesa.Spese!.Count,
                    Spese = null
                });
                richiesta = await SalvaRichiestaAsync(richiesta);

                retVal.Dip_GG_Richiesta = _mapper.Map<Dip_GG_RichiestaModel>(richiesta);

                if (!isSubProcess)
                    await NotifyRichieste(new List<int> { richiesta.Id });

                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<Dip_GG_Richiesta_SetState_OutModel>> SetState(GenericRequest<Dip_GG_Richiesta_SetState_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new Dip_GG_Richiesta_SetState_OutModel();




                var reqAz_Cfg = new GenericRequest<Az_Cfg_Get_InModel>();
                var resAz_Cfg = await _az_CfgService.Az_CfgGet(reqAz_Cfg, true);

                if (resAz_Cfg.Success && resAz_Cfg.Data != null && resAz_Cfg.Data.Az_Cfg != null)
                {
                    var richieste = _dip_GG_RichiestaRepository.FindAll(x => model.Data.IdDip_GG_Richiesta.Contains(x.Id)).ToList();

                    // RICH-AT.4 (ANALISI_INFRASTRUCTURE_RICHIESTE.md): permessi, prima di cambiare qualsiasi richiesta; solo per le
                    // azioni del client: il motore del cartellino (sottoprocesso) approva per conto dell'amministratore che salva
                    if (!isSubProcess)
                    {
                        bool admin = await AmministratoreAziendaAsync();
                        foreach (var r in richieste)
                        {
                            var errore = VerificaPermesso(r, model.Data.RichiestaStato, model.Data.FromHR, resAz_Cfg.Data.Az_Cfg.ApprovazioneTipo, admin);
                            if (errore != null)
                                throw new UserMessageException(errore);
                        }
                    }

                    foreach (var curr_richiesta in richieste)
                    {

                        for (var idxStato = 0; idxStato <= 1; idxStato++) // 0= richiesta, 1=revoca
                        {
                            StatoRichiesta? Stato = idxStato == 0 ? curr_richiesta.RichiestaStato : curr_richiesta.RevocaStato;
                            string? jsonReq = idxStato == 0 ? curr_richiesta.RichiestaApprovazioneData : curr_richiesta.RevocaApprovazioneData;

                            switch (model.Data.RichiestaStato)
                            {
                                case StatoRichiesta.Immessa:
                                    if (idxStato == 0)
                                    {  //qui gestisco solo 'immissione della revoca
                                        continue;
                                    }
                                    else
                                    {
                                        // ciclo unico delle richieste: l'annullamento si chiede solo su una richiesta approvata e una volta
                                        // sola (respinto o ritirato, la pratica e' conclusa)
                                        if (!nvxapp.server.service.ClientServer_Service.Infrastructure.Request.RichiestaRegole.PuoChiedereAnnullamento(curr_richiesta))
                                            throw new UserMessageException(AttendanceTrackingMessages.Get("RequestRevokeClosed"));

                                        // prendo la lista che ho usato nell'approvazione , azzero lo stato e la metto in RevocaApprovazioneData
                                        List<Dip_GG_Richiesta_Stato_Cronology> listaAppr = !string.IsNullOrEmpty(curr_richiesta.RichiestaApprovazioneData) ? JsonConvert.DeserializeObject<List<Dip_GG_Richiesta_Stato_Cronology>>(curr_richiesta.RichiestaApprovazioneData) ?? new List<Dip_GG_Richiesta_Stato_Cronology>() : new List<Dip_GG_Richiesta_Stato_Cronology>();

                                        foreach (var o in listaAppr)
                                        {
                                            o.RichiestaStato = StatoRichiesta.Immessa;
                                            o.Data = DateTime.Now;
                                        }

                                        curr_richiesta.RevocaApprovazioneData = JsonConvert.SerializeObject(listaAppr, Formatting.Indented);
                                        curr_richiesta.RevocaStato = model.Data.RichiestaStato;
                                        var curr_richiesta_updated = await _dip_GG_RichiestaRepository.UpdateAsync(curr_richiesta);

                                        UpdateRetVal_SetStatus(retVal, _mapper.Map<Dip_GG_RichiestaModel>(curr_richiesta_updated), null, null);
                                        continue;
                                    }
                                case StatoRichiesta.Cancellata:
                                    // la cancellazione è possibile solo se la richiesta non è stata approvata


                                    if (idxStato == 0)
                                    {
                                        if (Stato == StatoRichiesta.Immessa || Stato == StatoRichiesta.ApprovazioneInCorso || Stato == StatoRichiesta.ParzialmenteApprovata)
                                        {
                                            curr_richiesta.RichiestaStato = model.Data.RichiestaStato;
                                            var curr_richiesta_updated = await _dip_GG_RichiestaRepository.UpdateAsync(curr_richiesta);
                                            UpdateRetVal_SetStatus(retVal, _mapper.Map<Dip_GG_RichiestaModel>(curr_richiesta_updated), null, null);

                                            //posso cancellare i dettagli
                                            await Dip_GG_Richiesta_Canc_Dettaglio(curr_richiesta);
                                        }
                                    }
                                    else if (nvxapp.server.service.ClientServer_Service.Infrastructure.Request.RichiestaRegole.AnnullamentoInAttesa(curr_richiesta.RevocaStato))
                                    {
                                        // ritiro dell'annullamento ancora in attesa (ciclo unico delle richieste): la pratica si chiude,
                                        // la richiesta resta approvata e l'annullamento non si puo' piu' chiedere
                                        curr_richiesta.RevocaStato = StatoRichiesta.Cancellata;
                                        var curr_richiesta_updated = await _dip_GG_RichiestaRepository.UpdateAsync(curr_richiesta);
                                        UpdateRetVal_SetStatus(retVal, _mapper.Map<Dip_GG_RichiestaModel>(curr_richiesta_updated), null, null);
                                    }



                                    break;

                                case StatoRichiesta.Approvata:
                                    // dal client non si approva una richiesta con giorni fuori dal rapporto di lavoro (la revoca si')
                                    if (idxStato == 0 && !isSubProcess)
                                    {
                                        var fuoriRapporto = _gestionePresenzeUserUtility.VerificaGiorniNelRapporto(curr_richiesta.IdDip_RapportoLavoro ?? 0,
                                                                                                                    curr_richiesta.Data,
                                                                                                                    curr_richiesta.DataA < curr_richiesta.Data ? curr_richiesta.Data : curr_richiesta.DataA);
                                        if (fuoriRapporto != null)
                                        {
                                            retVal.Messages.Add(new Message(fuoriRapporto, MessageType.Exception));
                                            continue;
                                        }
                                    }
                                    if (Stato == StatoRichiesta.Immessa || Stato == StatoRichiesta.ApprovazioneInCorso || Stato == StatoRichiesta.ParzialmenteApprovata)
                                    {
                                        List<Dip_GG_Richiesta_Stato_Cronology> listaAppr = !string.IsNullOrEmpty(jsonReq) ? JsonConvert.DeserializeObject<List<Dip_GG_Richiesta_Stato_Cronology>>(jsonReq) ?? new List<Dip_GG_Richiesta_Stato_Cronology>() : new List<Dip_GG_Richiesta_Stato_Cronology>();

                                        var iAppr = listaAppr.FirstOrDefault(x => x.IdAspNetUsers == this.CurrentUserId);
                                        if (iAppr != null)
                                        {
                                            iAppr.RichiestaStato = StatoRichiesta.Approvata;
                                            iAppr.Data = DateTime.Now;
                                        }

                                        StatoRichiesta? RichiestaStato_Orig;
                                        if (idxStato == 0)
                                            RichiestaStato_Orig = curr_richiesta.RichiestaStato;
                                        else
                                            RichiestaStato_Orig = curr_richiesta.RevocaStato;

                                        switch (resAz_Cfg.Data.Az_Cfg.ApprovazioneTipo)
                                        {
                                            case TipoApprovazione.SigleAdmin:
                                                if (idxStato == 0)
                                                    curr_richiesta.RichiestaStato = model.Data.RichiestaStato;
                                                else
                                                    curr_richiesta.RevocaStato = model.Data.RichiestaStato;
                                                break;
                                            case TipoApprovazione.AllAdmin:
                                            case TipoApprovazione.AllAdminHierarchy:
                                                if (listaAppr.Where(x => x.RichiestaStato != StatoRichiesta.Approvata).Any())
                                                    //se FromHR forzatura
                                                    if (idxStato == 0)
                                                        curr_richiesta.RichiestaStato = model.Data.FromHR ? model.Data.RichiestaStato : StatoRichiesta.ApprovazioneInCorso;
                                                    else
                                                        curr_richiesta.RevocaStato = model.Data.FromHR ? model.Data.RichiestaStato : StatoRichiesta.ApprovazioneInCorso;
                                                else
                                                    if (idxStato == 0)
                                                    curr_richiesta.RichiestaStato = model.Data.RichiestaStato;
                                                else
                                                    curr_richiesta.RevocaStato = model.Data.RichiestaStato;


                                                break;
                                        }
                                        if (idxStato == 0)
                                            curr_richiesta.RichiestaApprovazioneData = JsonConvert.SerializeObject(listaAppr, Formatting.Indented);
                                        else
                                            curr_richiesta.RevocaApprovazioneData = JsonConvert.SerializeObject(listaAppr, Formatting.Indented);

                                        var curr_richiesta_updated = await _dip_GG_RichiestaRepository.UpdateAsync(curr_richiesta);
                                        UpdateRetVal_SetStatus(retVal, _mapper.Map<Dip_GG_RichiestaModel>(curr_richiesta_updated), null, null);

                                        if (idxStato == 0 && RichiestaStato_Orig != curr_richiesta.RichiestaStato) // Aggiorno i dettagli solo se lo stato è cambiato  e solo per le richieste approvazioni
                                        {
                                            switch (curr_richiesta.RichiestaTipo)
                                            {
                                                case TipoRichiesta.Timbratura:
                                                    var timbr = _dip_GG_TimbraturaRepository.FindAll(x => x.IdDip_GG_Richiesta == curr_richiesta.Id).ToList();
                                                    foreach (var idemDett in timbr)
                                                    {
                                                        idemDett.RichiestaStato = curr_richiesta.RichiestaStato;
                                                        var curr_timbr_updated = await _dip_GG_TimbraturaRepository.UpsertAsync(idemDett);
                                                        UpdateRetVal_SetStatus(retVal, null, _mapper.Map<Dip_GG_TimbraturaModel>(curr_timbr_updated), null);
                                                    }


                                                    break;
                                                case TipoRichiesta.Giustificativo:

                                                    var just = _dip_GG_GiustificativiRepository.FindAll(x => x.IdDip_GG_Richiesta == curr_richiesta.Id).ToList();
                                                    foreach (var idemDett in just)
                                                    {
                                                        idemDett.RichiestaStato = curr_richiesta.RichiestaStato;
                                                        var curr_giust_updated = await _dip_GG_GiustificativiRepository.UpsertAsync(idemDett);
                                                        UpdateRetVal_SetStatus(retVal, null, null, _mapper.Map<Dip_GG_GiustificativiModel>(curr_giust_updated));
                                                    }

                                                    break;
                                                case TipoRichiesta.NotaSpesa:

                                                    var nota = _dip_GG_NotaSpesaRepository.FindAll(x => x.IdDip_GG_Richiesta == curr_richiesta.Id).ToList();
                                                    foreach (var idemDett in nota)
                                                    {
                                                        idemDett.RichiestaStato = curr_richiesta.RichiestaStato;
                                                        await _dip_GG_NotaSpesaRepository.UpsertAsync(idemDett);
                                                        //IMLEMENTARE
                                                        //UpdateRetVal_SetStatus(retVal,null,null,_mapper.Map<Dip_GG_GiustificativiModel>(curr_giust_updated));
                                                    }

                                                    break;
                                                case TipoRichiesta.ScambioTurno:
                                                    // AT-TURNI.3: approvazione completa -> scambio dei turni
                                                    var esitoScambio = await _turnoScambioHandler.ApplicaAsync(curr_richiesta);
                                                    if (esitoScambio != null)
                                                        retVal.Messages.Add(new Message(esitoScambio, MessageType.Warning));
                                                    break;
                                            }
                                        }
                                        else
                                        {
                                            switch (resAz_Cfg.Data.Az_Cfg.ApprovazioneTipo)
                                            {
                                                case TipoApprovazione.SigleAdmin:
                                                    await Dip_GG_Richiesta_Canc_Dettaglio(curr_richiesta);
                                                    break;
                                                case TipoApprovazione.AllAdmin:
                                                case TipoApprovazione.AllAdminHierarchy:
                                                    //approvazione revoca, cancello i dettagli
                                                    if (listaAppr.Where(x => x.RichiestaStato != StatoRichiesta.Approvata).Count() == 0)
                                                        await Dip_GG_Richiesta_Canc_Dettaglio(curr_richiesta);
                                                    break;
                                            }


                                        }

                                    }
                                    break;
                                case StatoRichiesta.Rifiutata:
                                    if (Stato == StatoRichiesta.Immessa || Stato == StatoRichiesta.ApprovazioneInCorso || Stato == StatoRichiesta.ParzialmenteApprovata)
                                    {
                                        List<Dip_GG_Richiesta_Stato_Cronology> listaAppr = !string.IsNullOrEmpty(jsonReq) ? JsonConvert.DeserializeObject<List<Dip_GG_Richiesta_Stato_Cronology>>(jsonReq) ?? new List<Dip_GG_Richiesta_Stato_Cronology>() : new List<Dip_GG_Richiesta_Stato_Cronology>();

                                        var iAppr = listaAppr.FirstOrDefault(x => x.IdAspNetUsers == this.CurrentUserId);
                                        if (iAppr != null)
                                        {
                                            iAppr.RichiestaStato = StatoRichiesta.Rifiutata;
                                            iAppr.Data = DateTime.Now;
                                        }

                                        StatoRichiesta? RichiestaStato_Orig;
                                        if (idxStato == 0)
                                            RichiestaStato_Orig = curr_richiesta.RichiestaStato;
                                        else
                                            RichiestaStato_Orig = curr_richiesta.RevocaStato;

                                        switch (resAz_Cfg.Data.Az_Cfg.ApprovazioneTipo)
                                        {
                                            case TipoApprovazione.SigleAdmin:
                                                if (idxStato == 0)
                                                    curr_richiesta.RichiestaStato = model.Data.RichiestaStato;
                                                else
                                                    curr_richiesta.RevocaStato = model.Data.RichiestaStato;
                                                break;
                                            case TipoApprovazione.AllAdmin:
                                            case TipoApprovazione.AllAdminHierarchy:
                                                if (listaAppr.Where(x => x.RichiestaStato == StatoRichiesta.Rifiutata).Any())
                                                    // se almeno uno ha rifiutato, allora la richiesta è rifiutata
                                                    if (idxStato == 0)
                                                        curr_richiesta.RichiestaStato = StatoRichiesta.Rifiutata;
                                                    else
                                                        curr_richiesta.RevocaStato = StatoRichiesta.Rifiutata;
                                                else
                                                    if (idxStato == 0)
                                                    curr_richiesta.RichiestaStato = StatoRichiesta.ApprovazioneInCorso;
                                                else
                                                    curr_richiesta.RevocaStato = StatoRichiesta.ApprovazioneInCorso;

                                                break;
                                        }
                                        if (idxStato == 0)
                                            curr_richiesta.RichiestaApprovazioneData = JsonConvert.SerializeObject(listaAppr, Formatting.Indented);
                                        else
                                            curr_richiesta.RevocaApprovazioneData = JsonConvert.SerializeObject(listaAppr, Formatting.Indented);

                                        var curr_richiesta_updated = await _dip_GG_RichiestaRepository.UpdateAsync(curr_richiesta);
                                        UpdateRetVal_SetStatus(retVal, _mapper.Map<Dip_GG_RichiestaModel>(curr_richiesta_updated), null, null);


                                        if (idxStato == 0 && RichiestaStato_Orig != curr_richiesta.RichiestaStato) // Aggiorno i dettagli solo se lo stato è cambiato  e solo per le richieste approvazioni
                                        {
                                            //posso cancellare i dettagli
                                            await Dip_GG_Richiesta_Canc_Dettaglio(curr_richiesta);

                                        }
                                    }
                                    break;
                            }
                        }
                        if(!model.Data.ExcludeRicalc)
                                await CalculateGiorno(curr_richiesta.IdDip_RapportoLavoro ?? 0, curr_richiesta.Data);
                    }

                    // il motore del cartellino (subprocess) approva giorno per giorno: si avvisa solo per le azioni dal client
                    if (!isSubProcess)
                        await NotifyRichieste(richieste.Select(x => x.Id).ToList());
                }


                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }

        /*
         Annullamento HR di una richiesta approvata (calendario HR). Chi gestisce il cartellino (CompanyPowerAdmin, come per la
         cancellazione dei movimenti) annulla una richiesta gia' approvata senza passare dalla richiesta del dipendente:
         la revoca nasce gia' approvata (cronologia con l'utente HR e la nota) e produce gli stessi effetti di una revoca
         approvata dal normale ciclo: dettagli tolti (giustificativi, timbrature), spese annullate, scambio turni ripristinato,
         giorni ricalcolati. Il dipendente riceve una notifica con la nota.
         Valida: richiesta di un dipendente dell'azienda, mese non approvato (cartellino chiuso), tipo gestito, richiesta
         approvata o diretta e senza revoca (l'annullamento si chiede una volta sola; una revoca in attesa si decide con SetState).
        */
        private static readonly TipoRichiesta[] TipiAnnullabiliDaHR =
        {
            TipoRichiesta.Timbratura, TipoRichiesta.Giustificativo, TipoRichiesta.NotaSpesa, TipoRichiesta.ScambioTurno
        };
        private const int NotaAnnullamentoMax = 500;

        public virtual async Task<GenericResult<Dip_GG_Richiesta_AnnullaApprovata_OutModel>> AnnullaApprovata(GenericRequest<Dip_GG_Richiesta_AnnullaApprovata_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new Dip_GG_Richiesta_AnnullaApprovata_OutModel();

                var richiesta = _dip_GG_RichiestaRepository.FindAll(x => x.Id == model.Data.IdDip_GG_Richiesta).FirstOrDefault();
                if (richiesta == null || richiesta.IdDip_RapportoLavoro == null)
                    throw new UserMessageException(InfrastructureMessages.Get("RequestNotFound"));

                var al = richiesta.DataA < richiesta.Data ? richiesta.Data : richiesta.DataA;

                // permessi (power admin), dipendente dell'azienda e cartellino non chiuso: come la cancellazione dei movimenti
                var nonConsentita = await _gestionePresenzeUserUtility.VerificaCancellazione(this.CurrentUserId, richiesta.IdDip_RapportoLavoro.Value, richiesta.Data, al);
                if (nonConsentita != null)
                    throw new UserMessageException(nonConsentita);

                if (!TipiAnnullabiliDaHR.Contains(richiesta.RichiestaTipo))
                    throw new UserMessageException(AttendanceTrackingMessages.Get("RequestHrCancelType"));
                if (richiesta.RevocaStato != null || (richiesta.RichiestaStato != StatoRichiesta.Approvata && richiesta.RichiestaStato != StatoRichiesta.Diretta))
                    throw new UserMessageException(AttendanceTrackingMessages.Get("RequestHrCancelState"));

                var nota = (model.Data.Nota ?? string.Empty).Trim();
                if (nota.Length > NotaAnnullamentoMax)
                    nota = nota[..NotaAnnullamentoMax];

                // revoca auto-approvata: l'unico approvatore e' l'utente HR, con la nota come motivo
                var utente = await _userManager.FindByIdAsync(this.CurrentUserId);
                var cronologia = new List<Dip_GG_Richiesta_Stato_Cronology>
                {
                    new Dip_GG_Richiesta_Stato_Cronology
                    {
                        IdAspNetUsers = this.CurrentUserId,
                        RichiestaStato = StatoRichiesta.Approvata,
                        Data = DateTime.Now,
                        Motivo = string.IsNullOrEmpty(nota) ? null : nota,
                        UsrName_DEB = utente?.UserName
                    }
                };
                richiesta.RevocaApprovazioneData = JsonConvert.SerializeObject(cronologia, Formatting.Indented);
                richiesta.RevocaStato = StatoRichiesta.Approvata;
                var aggiornata = await _dip_GG_RichiestaRepository.UpdateAsync(richiesta);

                // effetti della revoca approvata: tolti i movimenti generati dalla richiesta
                await Dip_GG_Richiesta_Canc_Dettaglio(richiesta);

                retVal.Dip_GG_Richiesta = _mapper.Map<Dip_GG_RichiestaModel>(aggiornata);

                // ricalcolo dei giorni della richiesta: la revoca e' gia' salvata, un errore del calcolo non la annulla
                try
                {
                    await CalculateGiorni(richiesta.IdDip_RapportoLavoro.Value, richiesta.Data, al);
                }
                catch (Exception ex)
                {
                    Log.Warning(ex, "Richiesta {Id}: annullata ma ricalcolo dei giorni non riuscito", richiesta.Id);
                    retVal.Messages.Add(new Message(AttendanceTrackingMessages.Get("RequestHrCancelRecalc"), MessageType.Warning));
                }

                await NotificaAnnullamentoHR(richiesta, nota);
                await NotifyRichieste(new List<int> { richiesta.Id });

                return retVal;
            }, isSubProcess);
        }

        // notifica al dipendente (conservata, con avviso a comparsa ed email secondo le sue preferenze): la nota dell'HR e' nel testo
        private async Task NotificaAnnullamentoHR(Dip_GG_Richiesta richiesta, string nota)
        {
            try
            {
                var destinatario = Richiedente(richiesta);
                if (string.IsNullOrEmpty(destinatario) || destinatario == this.CurrentUserId)
                    return;

                var tipo = AttendanceTrackingMessages.Get("RequestType_" + richiesta.RichiestaTipo);
                var testo = richiesta.DataA.Date > richiesta.Data.Date
                    ? AttendanceTrackingMessages.Get("RequestHrCancelNotifyTextPeriod", tipo, richiesta.Data, richiesta.DataA)
                    : AttendanceTrackingMessages.Get("RequestHrCancelNotifyText", tipo, richiesta.Data);
                if (!string.IsNullOrEmpty(nota))
                    testo += "\n" + AttendanceTrackingMessages.Get("RequestHrCancelNotifyNote", nota);

                await _notificationSender.SendAsync(new NotificationMessage
                {
                    UserIds = new[] { destinatario },
                    IdCompany = int.TryParse(CurrentCompany, out var idCompany) ? idCompany : null,
                    Categoria = NotificationCategory.Richieste.Code,
                    Titolo = AttendanceTrackingMessages.Get("RequestHrCancelNotifyTitle"),
                    Messaggio = testo,
                    Url = "/attendancerequests"
                });
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Richiesta {Id}: notifica dell'annullamento non inviata", richiesta.Id);
            }
        }

        /// <summary>
        /// RICH-AT.6 (ANALISI_INFRASTRUCTURE_RICHIESTE.md): la richiesta sta nella tabella comune Dip_GG_Richiesta e si scrive
        /// solo con il repository comune. Prima di salvarla si completano dal rapporto di lavoro l'azienda, il dipendente e
        /// l'utente richiedente (quello del dipendente, anche quando la richiesta la fa l'HR per suo conto): servono alle
        /// pagine comuni ("Le mie richieste" = IdAspNetUsers). La richiesta va salvata prima dei dettagli che ne usano l'id.
        /// </summary>
        private async Task<Dip_GG_Richiesta> SalvaRichiestaAsync(Dip_GG_Richiesta richiesta)
        {
            if (richiesta.IdDip_RapportoLavoro != null && (richiesta.IdAz_Anagrafica == 0 || richiesta.IdDip_Anagrafica == null || string.IsNullOrEmpty(richiesta.IdAspNetUsers)))
            {
                var dipendente = (from rl in _dip_RapportoLavoroRepository.FindAll(x => x.Id == richiesta.IdDip_RapportoLavoro)
                                  join a in _dip_AnagraficaRepository.FindAll(x => true) on rl.IdDip_Anagrafica equals a.Id
                                  select new { a.Id, a.IdAz_Anagrafica, a.IdAspNetUsers }).FirstOrDefault();
                if (dipendente != null)
                {
                    richiesta.IdDip_Anagrafica = dipendente.Id;
                    richiesta.IdAz_Anagrafica = dipendente.IdAz_Anagrafica;
                    richiesta.IdAspNetUsers = dipendente.IdAspNetUsers;
                }
            }
            return await _dip_GG_RichiestaRepository.UpsertAsync(richiesta);
        }

        // utente collegato amministratore dell'azienda (CompanyAdmin, CompanyPowerAdmin)
        private async Task<bool> AmministratoreAziendaAsync()
        {
            var user = await _userManager.FindByIdAsync(this.CurrentUserId);
            if (user == null)
                return false;
            var ruoli = await _userManager.GetRolesAsync(user);
            return ruoli.Contains(nameof(RoleCode.CompanyAdmin)) || ruoli.Contains(nameof(RoleCode.CompanyPowerAdmin));
        }

        // utente del dipendente che ha fatto la richiesta
        private string? Richiedente(Dip_GG_Richiesta r)
        {
            var idDip_Anagrafica = _dip_RapportoLavoroRepository.FindAll(x => x.Id == r.IdDip_RapportoLavoro).Select(x => x.IdDip_Anagrafica).FirstOrDefault();
            return _dip_AnagraficaRepository.FindAll(x => x.Id == idDip_Anagrafica).Select(x => x.IdAspNetUsers).FirstOrDefault();
        }

        /// <summary>
        /// RICH-AT.4: chi puo' portare la richiesta al nuovo stato (null = consentito, altrimenti il testo dell'errore)
        ///  - revoca (Immessa) e cancellazione: il richiedente o un amministratore dell'azienda
        ///  - approvazione / rifiuto per conto dell'ufficio del personale (FromHR): un amministratore dell'azienda
        ///  - approvazione / rifiuto: un approvatore della fase corrente (richiesta o revoca); con SigleAdmin anche un
        ///    amministratore dell'azienda; con AllAdmin / AllAdminHierarchy solo se non ha ancora deciso e, in gerarchia,
        ///    dopo l'approvatore precedente. Una fase gia' decisa non e' un errore: SetState non la cambia
        /// </summary>
        private string? VerificaPermesso(Dip_GG_Richiesta r, StatoRichiesta nuovo, bool fromHR, TipoApprovazione tipo, bool admin)
        {
            switch (nuovo)
            {
                case StatoRichiesta.Immessa:
                case StatoRichiesta.Cancellata:
                    return admin || Richiedente(r) == this.CurrentUserId ? null : AttendanceTrackingMessages.Get("RequestNotAllowedCancel");

                case StatoRichiesta.Approvata:
                case StatoRichiesta.Rifiutata:
                    if (fromHR)
                        return admin ? null : AttendanceTrackingMessages.Get("RequestNotAllowedHR");

                    bool revoca = r.RevocaStato != null && StatiInApprovazione.Contains(r.RevocaStato.Value);
                    if (!revoca && !StatiInApprovazione.Contains(r.RichiestaStato))
                        return null;

                    var lista = Approvatori(revoca ? r.RevocaApprovazioneData : r.RichiestaApprovazioneData);
                    int idx = lista.FindIndex(x => x.IdAspNetUsers == this.CurrentUserId);
                    var negato = AttendanceTrackingMessages.Get("RequestNotApprover");
                    if (tipo == TipoApprovazione.SigleAdmin)
                        return admin || idx >= 0 ? null : negato;
                    if (idx < 0 || lista[idx].RichiestaStato != StatoRichiesta.Immessa)
                        return negato;
                    if (tipo == TipoApprovazione.AllAdminHierarchy && idx > 0 && lista[idx - 1].RichiestaStato != StatoRichiesta.Approvata)
                        return negato;
                    return null;

                default:
                    return null;
            }
        }

        private void UpdateRetVal_SetStatus(Dip_GG_Richiesta_SetState_OutModel outModel,
                                            Dip_GG_RichiestaModel? dip_GG_Richiesta = null,
                                            Dip_GG_TimbraturaModel? dip_GG_Timbratura = null,
                                            Dip_GG_GiustificativiModel? dip_GG_Giustificativi = null)
        {
            if (dip_GG_Richiesta != null)
            {
                var item = outModel.Dip_GG_Richiesta.FirstOrDefault(x => x.Id == dip_GG_Richiesta.Id);
                if (item != null)
                    item.RichiestaStato = dip_GG_Richiesta.RichiestaStato;
                else
                    outModel.Dip_GG_Richiesta.Add(dip_GG_Richiesta);
            }

            if (dip_GG_Timbratura != null)
            {
                var item = outModel.Dip_GG_Timbratura.FirstOrDefault(x => x.Id == dip_GG_Timbratura.Id);
                if (item != null)
                    item.RichiestaStato = dip_GG_Timbratura.RichiestaStato;
                else
                    outModel.Dip_GG_Timbratura.Add(dip_GG_Timbratura);
            }

            if (dip_GG_Giustificativi != null)
            {
                var item = outModel.Dip_GG_Giustificativi.FirstOrDefault(x => x.Id == dip_GG_Giustificativi.Id);
                if (item != null)
                    item.RichiestaStato = dip_GG_Giustificativi.RichiestaStato;
                else
                    outModel.Dip_GG_Giustificativi.Add(dip_GG_Giustificativi);
            }

        }


        private async Task Dip_GG_Richiesta_Canc_Dettaglio(Dip_GG_Richiesta item)
        {
            switch (item.RichiestaTipo)
            {
                case TipoRichiesta.Timbratura:
                    var timbr = _dip_GG_TimbraturaRepository.FindAll(x => x.IdDip_GG_Richiesta == item.Id).ToList();
                    await _dip_GG_TimbraturaRepository.DeleteRangeAsync(timbr);

                    break;
                case TipoRichiesta.Giustificativo:

                    var just = _dip_GG_GiustificativiRepository.FindAll(x => x.IdDip_GG_Richiesta == item.Id).ToList();
                    await _dip_GG_GiustificativiRepository.DeleteRangeAsync(just);

                    break;
                case TipoRichiesta.NotaSpesa:

                    // le note spese non approvate (annullate, rifiutate, revocate) restano con spese e allegati:
                    // le spese prendono lo stato della nota (revoca approvata = annullata)
                    var statoSpese = item.RevocaStato == StatoRichiesta.Approvata ? StatoRichiesta.Cancellata : item.RichiestaStato;
                    var nota = _dip_GG_NotaSpesaRepository.FindAll(x => x.IdDip_GG_Richiesta == item.Id).ToList();
                    foreach (var spesa in nota)
                    {
                        spesa.RichiestaStato = statoSpese;
                        await _dip_GG_NotaSpesaRepository.UpsertAsync(spesa);
                    }

                    break;
                case TipoRichiesta.ScambioTurno:
                    // AT-TURNI.3: rifiutata/annullata -> stato dello scambio; revoca approvata -> turni rimessi come prima
                    var esitoScambio = await _turnoScambioHandler.EsitoNegativoAsync(item);
                    if (esitoScambio != null)
                        Log.Warning("Richiesta {Id}: {Esito}", item.Id, esitoScambio);
                    break;
            }
        }


        private async Task<Dip_GG_Timbratura?> Add_Dip_GG_Timbratura(Dip_GG_Richiesta dip_GG_Richiesta,
                                                                     User_DATA_COMB_DipAna_DipRapp user_DATA_COMB_DipAna_DipRapp)
        {

            Dip_GG_Timbratura? dip_GG_Timbratura = null;

            if (user_DATA_COMB_DipAna_DipRapp != null && user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro != null)
            {

                if (dip_GG_Richiesta.Dati != null)
                {
                    Dip_GG_Richiesta_Body_Timbratura? richiesta = JsonConvert.DeserializeObject<Dip_GG_Richiesta_Body_Timbratura>(dip_GG_Richiesta.Dati);
                    if (user_DATA_COMB_DipAna_DipRapp != null && user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro != null)
                    {
                        if (richiesta != null)
                        {
                            string fullDateTime = $"{dip_GG_Richiesta.Data.ToString("dd/MM/yyyy")} {richiesta.hhmm}";

                            // Fai il parsing della stringa completa
                            DateTime parsedDateTime = DateTime.ParseExact(fullDateTime, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture);

                            dip_GG_Timbratura = new Dip_GG_Timbratura()
                            {
                                IdDip_RapportoLavoro = user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id,
                                IdDip_GG_Richiesta = dip_GG_Richiesta.Id,
                                Timbratura = parsedDateTime,
                                TimbraturaOriginale = parsedDateTime,
                                TimbraturaArrotondata = parsedDateTime,
                                GiornoCompetenza = new DateTime(parsedDateTime.Year, parsedDateTime.Month, parsedDateTime.Day),
                                TimbraturaTipo = TipoTimbratura.SenzaVerso,
                                RichiestaStato = dip_GG_Richiesta.RichiestaStato,
                                // la timbratura e' sempre su un'attivita': senza attivita' si usa quella proposta
                                IdAz_SubCommessaAttivita = await _gestionePresenzeUserUtility.GetIdAz_SubCommessaAttivita_4Timbratura(user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id, richiesta.IdAz_SubCommessaAttivita) //nvx 27/04/2026
                                
                            };
                            dip_GG_Timbratura = await _dip_GG_TimbraturaRepository.UpsertAsync(dip_GG_Timbratura);
                        }
                    }
                }
            }

            return dip_GG_Timbratura;

        }
        // rimborsi km della nota: importo calcolato con le autovetture del dipendente del rapporto di lavoro della richiesta
        // (autovetture nella tabella comune, legate al dipendente: AT-COM)
        private string? CalcolaRimborsiKm(Dip_GG_Richiesta_Body_NotaSpesa? notaSpesa, int idAz_Anagrafica, int idDip_RapportoLavoro)
        {
            var tipiSpesaKm = _par_TipoSpesaRepository.FindAll(x => x.IdAz_Anagrafica == idAz_Anagrafica && x.Tipo == TipoSpesaTipo.RimborsoKm)
                                                      .Select(x => x.Id).ToList();
            var idDip_Anagrafica = _dip_RapportoLavoroRepository.FindAll(x => x.Id == idDip_RapportoLavoro).Select(x => x.IdDip_Anagrafica).FirstOrDefault();
            var autovetture = _dip_RapportoAutovettureRepository.FindAll(x => x.IdDip_Anagrafica == idDip_Anagrafica).ToList();
            return Dip_GG_NotaSpesaService.Dip_GG_NotaSpesaService.CalcolaRimborsiKm(notaSpesa, tipiSpesaKm, autovetture);
        }

        // salva le spese (dettagli) e i loro allegati; nella richiesta resta solo il riepilogo (senza i file)
        private async Task<Dip_GG_Richiesta> Add_Dip_GG_NotaSpesa(Dip_GG_Richiesta dip_GG_Richiesta, Dip_GG_Richiesta_Body_NotaSpesa notaSpesa)
        {
            foreach (var spesa in notaSpesa.Spese!)
            {
                var dettaglio = await _dip_GG_NotaSpesaRepository.UpsertAsync(new Dip_GG_NotaSpesa
                {
                    IdDip_RapportoLavoro = dip_GG_Richiesta.IdDip_RapportoLavoro ?? 0,
                    IdDip_GG_Richiesta = dip_GG_Richiesta.Id,
                    RichiestaStato = dip_GG_Richiesta.RichiestaStato,
                    Data = spesa.Data.Date,
                    IdPar_TipoSpesa = spesa.IdPar_TipoSpesa,
                    Importo = Math.Round(spesa.Importo, 2),
                    Descrizione = spesa.Descrizione?.Trim(),
                    Km = spesa.Km,
                    IdDip_RapportoAutovetture = spesa.IdDip_RapportoAutovetture
                });

                foreach (var allegato in spesa.Allegati ?? new List<Dip_GG_Richiesta_Body_NotaSpesa_Allegato>())
                {
                    var contenuto = Convert.FromBase64String(allegato.Contenuto);
                    await _dip_GG_NotaSpesa_AllegatoRepository.UpsertAsync(new Dip_GG_NotaSpesa_Allegato
                    {
                        IdDip_GG_NotaSpesa = dettaglio.Id,
                        NomeFile = Path.GetFileName(allegato.NomeFile ?? "allegato"),
                        ContentType = allegato.ContentType.ToLowerInvariant(),
                        Dimensione = contenuto.Length,
                        Contenuto = contenuto
                    });
                }
            }

            dip_GG_Richiesta.Dati = JsonConvert.SerializeObject(new Dip_GG_Richiesta_Body_NotaSpesa
            {
                Descrizione = (notaSpesa.Descrizione ?? string.Empty).Trim(),
                Totale = notaSpesa.Spese!.Sum(x => Math.Round(x.Importo, 2)),
                NumeroSpese = notaSpesa.Spese!.Count,
                IdDispositivo = notaSpesa.IdDispositivo,
                Spese = null
            });
            return await SalvaRichiestaAsync(dip_GG_Richiesta);
        }

        private async Task<Dip_GG_Giustificativi?> Add_Dip_GG_Giustificativi(Dip_GG_Richiesta dip_GG_Richiesta,
                                                     User_DATA_COMB_DipAna_DipRapp user_DATA_COMB_DipAna_DipRapp)
        {

            Dip_GG_Giustificativi? dip_GG_Giustificativi = null;
            if (user_DATA_COMB_DipAna_DipRapp != null && user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro != null)
            {
                if (user_DATA_COMB_DipAna_DipRapp != null && user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro != null)
                {

                    if (dip_GG_Richiesta.Dati != null)
                    {
                        Dip_GG_Richiesta_Body_Giustificativo? richiesta = JsonConvert.DeserializeObject<Dip_GG_Richiesta_Body_Giustificativo>(dip_GG_Richiesta.Dati);
                        if (user_DATA_COMB_DipAna_DipRapp != null && user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro != null)
                        {
                            if (richiesta != null)
                            {

                                // a importo: lo stesso importo in ogni giorno, nessuna ora
                                var aImporto = TipoGiustificativo(richiesta.IdPar_Giustificativi) == TipoValore.Importo;

                                // a ore: ora di inizio (dalle) dello stesso intervallo in ogni giorno; la giornata intera non ha intervallo
                                TimeSpan? dalle = !aImporto && !richiesta.AllDay && GestionePresenzeGiustificativiOrari.TryParseDalle(richiesta.From, out var dalleRichiesta)
                                    ? dalleRichiesta
                                    : null;

                                // solo i giorni lavorativi, con le ore del giorno (giornata intera) o quelle richieste
                                foreach (var (date, ore) in OreGiustificativoPerGiorno(dip_GG_Richiesta, user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id))
                                {
                                    dip_GG_Giustificativi = new Dip_GG_Giustificativi()
                                    {
                                        Data = date,
                                        IdDip_RapportoLavoro = user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id,
                                        IdDip_GG_Richiesta = dip_GG_Richiesta.Id,
                                        IdPar_Giustificativi = richiesta.IdPar_Giustificativi,
                                        RichiestaStato = dip_GG_Richiesta.RichiestaStato,
                                        InputType = richiesta.AllDay && !aImporto ? JustificationInputType.AllDay : JustificationInputType.Manual,
                                        Hours = aImporto ? null : ore,
                                        From = dalle,
                                        Importo = aImporto && richiesta.Importo is decimal importo ? Math.Round(importo, 2) : null
                                    };
                                    await _dip_GG_GiustificativiRepository.UpsertAsync(dip_GG_Giustificativi);
                                }
                            }
                        }
                    }
                }


            }

            return dip_GG_Giustificativi;
        }
        // vistaApprovatore: con l'approvazione multipla (AllAdmin / AllAdminHierarchy) l'approvatore vede la fase corrente con il
        // proprio stato e, in gerarchia, solo quando tocca a lui; la vista del richiedente (GetAll4User) mostra le richieste
        // cosi' come sono, anche se il richiedente e' a sua volta un approvatore (RICH-AT.4); il cartellino di un altro
        // dipendente (GetAll4User con IdAspNetUsers, amministratori) e' una vista da approvatore
        private async Task<List<Dip_GG_Richiesta>> Get_Dip_GG_Richiesta(List<int> idDipRappList, int Year, int Month, bool vistaApprovatore)
        {

            var richiesta = new List<Dip_GG_Richiesta>();

            var reqAz_Cfg = new GenericRequest<Az_Cfg_Get_InModel>();

            var resAz_Cfg = await _az_CfgService.Az_CfgGet(reqAz_Cfg, true);

            if (resAz_Cfg.Success && resAz_Cfg.Data != null && resAz_Cfg.Data.Az_Cfg != null)
            {
                // senza tracking: sotto lo stato della fase corrente viene portato a quello personale dell'approvatore e non deve
                // finire salvato da un SetState successivo nella stessa richiesta HTTP (es. chat AI: elenco e poi approvazione).
                // Year/Month non filtrano (filtro commentato qui sotto): pagine delle richieste, chat AI e hub delle richieste comuni
                // (ANALISI_INFRASTRUCTURE_RICHIESTE.md) vogliono tutte le richieste ancora da decidere, di qualunque mese
                richiesta = _dip_GG_RichiestaRepository.FindAll(x => x.IdDip_RapportoLavoro != null && idDipRappList.Contains(x.IdDip_RapportoLavoro.Value)
                                                                                  // &&
                                                                                  //(
                                                                                  //    (x.Data.Year == Year && x.Data.Month == Month) ||
                                                                                  //    (x.DataA.Year == Year && x.DataA.Month == Month) ||
                                                                                  //    (x.Data.Year < Year || (x.Data.Year == Year && x.Data.Month < Month)) && (x.DataA.Year > Year || (x.DataA.Year == Year && x.DataA.Month > Month))
                                                                                  //)
                                                                                  )
                                                                          .AsNoTracking()
                                                                          .ToList();

                if (richiesta.Count > 0)
                {
                    if (vistaApprovatore && (resAz_Cfg.Data.Az_Cfg.ApprovazioneTipo == TipoApprovazione.AllAdminHierarchy || resAz_Cfg.Data.Az_Cfg.ApprovazioneTipo == TipoApprovazione.AllAdmin))
                    {
                        var richiesta_tmp = new List<Dip_GG_Richiesta>();

                        foreach (var item in richiesta)
                        {
                            for (var idxStato = 0; idxStato <= 1; idxStato++) // 0= richiesta, 1=revoca
                            {
                                StatoRichiesta? Stato = idxStato == 0 ? item.RichiestaStato : item.RevocaStato;
                                string? jsonReq = idxStato == 0 ? item.RichiestaApprovazioneData : item.RevocaApprovazioneData;

                                if (Stato != null)
                                {
                                    // è attiva la fase di revoca, quindi non esamino la fase di approvazione e continuo
                                    if (idxStato == 0 && Stato == StatoRichiesta.Approvata && item.RevocaStato != null)
                                        continue;

                                    List<Dip_GG_Richiesta_Stato_Cronology> lista = !string.IsNullOrEmpty(jsonReq)
                                            ? JsonConvert.DeserializeObject<List<Dip_GG_Richiesta_Stato_Cronology>>(jsonReq) ?? new List<Dip_GG_Richiesta_Stato_Cronology>()
                                            : new List<Dip_GG_Richiesta_Stato_Cronology>();

                                    int idxReq = lista.FindIndex(x => x.IdAspNetUsers == this.CurrentUserId);

                                    if (idxReq >= 0)
                                    {
                                        if (Stato == StatoRichiesta.Immessa || Stato == StatoRichiesta.ApprovazioneInCorso || Stato == StatoRichiesta.ParzialmenteApprovata)
                                        {
                                            Boolean showReq = false;

                                            switch (resAz_Cfg.Data.Az_Cfg.ApprovazioneTipo)
                                            {
                                                case TipoApprovazione.AllAdminHierarchy:
                                                    // il primo approvatore della gerarchia non ha un precedente (RICH-AT.4)
                                                    if (idxReq == 0 || lista[idxReq - 1].RichiestaStato == StatoRichiesta.Approvata)
                                                    {
                                                        showReq = true;
                                                        //forzatura 
                                                        if (idxStato == 0)
                                                            item.RichiestaStato = (StatoRichiesta)lista[idxReq].RichiestaStato;
                                                        else
                                                            item.RevocaStato = (StatoRichiesta)lista[idxReq].RichiestaStato;
                                                    }
                                                    break;
                                                case TipoApprovazione.AllAdmin:
                                                case TipoApprovazione.SigleAdmin:
                                                    showReq = true;
                                                    if (lista[idxReq].RichiestaStato == StatoRichiesta.Immessa)
                                                    {
                                                        //forzatura 
                                                        if (idxStato == 0)
                                                            item.RichiestaStato = (StatoRichiesta)lista[idxReq].RichiestaStato;
                                                        else
                                                            item.RevocaStato = (StatoRichiesta)lista[idxReq].RichiestaStato;
                                                    }
                                                    break;
                                            }

                                            //////if (resAz_Cfg.Data.Az_Cfg.ApprovazioneTipo == TipoApprovazione.AllAdminHierarchy)
                                            //////{
                                            //////    if (lista[idxReq - 1].RichiestaStato == StatoRichiesta.Approvata)
                                            //////    {
                                            //////        showReq = true;
                                            //////        //forzatura 
                                            //////        item.RichiestaStato = (StatoRichiesta)lista[idxReq].RichiestaStato; //StatoRichiesta.Immessa;
                                            //////    }
                                            //////}
                                            //////else if (resAz_Cfg.Data.Az_Cfg.ApprovazioneTipo == TipoApprovazione.AllAdmin)
                                            //////{
                                            //////    showReq = true;
                                            //////    if (lista[idxReq].RichiestaStato == StatoRichiesta.Immessa)
                                            //////    {
                                            //////        //forzatura 
                                            //////        item.RichiestaStato = (StatoRichiesta)lista[idxReq].RichiestaStato; //StatoRichiesta.Immessa;
                                            //////    }
                                            //////}
                                            //////if (resAz_Cfg.Data.Az_Cfg.ApprovazioneTipo == TipoApprovazione.SigleAdmin)
                                            //////{
                                            //////    showReq = true;
                                            //////    if (lista[idxReq].RichiestaStato == StatoRichiesta.Immessa)
                                            //////    {
                                            //////        //forzatura 
                                            //////        item.RichiestaStato = (StatoRichiesta)lista[idxReq].RichiestaStato; //StatoRichiesta.Immessa;
                                            //////    }
                                            //////}

                                            if (showReq)
                                            {
                                                richiesta_tmp.Add(item);
                                                continue;
                                            }
                                        }
                                        else
                                        {   // Diretta,Cancellata,Rifiutata,Approvata la visualizzo
                                            richiesta_tmp.Add(item);
                                            continue;
                                        }
                                    }
                                    else
                                    {
                                        //passo da qui x gli user
                                        richiesta_tmp.Add(item);
                                    }

                                }
                            }


                        }

                        richiesta = richiesta_tmp;
                    }
                }
            }


            // prima quelle da approvare, poi per data (piu' recenti prima)
            // una richiesta con revoca passa da entrambe le fasi: una sola volta
            richiesta = richiesta.GroupBy(x => x.Id).Select(g => g.First())
                                 .OrderByDescending(x => InApprovazione(x)).ThenByDescending(x => x.Data).ToList();

            return richiesta;
        }

        public virtual async Task<GenericResult<Dip_GG_Richiesta_Get_4Calculation_OutModel>> Dip_GG_Richiesta_Get_4Calculation(GenericRequest<Dip_GG_Richiesta_Get_4Calculation_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                Dip_GG_Richiesta_Get_4Calculation_OutModel retVal = new Dip_GG_Richiesta_Get_4Calculation_OutModel();

                List<int> idRapportoLavoroList = new List<int>();

                foreach (string userId in model.Data.UsersId)
                {
                    User_DATA_COMB_DipAna_DipRapp userData = await _gestionePresenzeUserUtility.Get_DipAna_DipRapp(userId, false);
                    if (userData?.dip_RapportoLavoro != null)
                    {
                        idRapportoLavoroList.Add(userData.dip_RapportoLavoro.Id);
                    }
                }

                if (idRapportoLavoroList.Count > 0)
                {
                    var richieste = _dip_GG_RichiestaRepository
                        .FindAll(x => x.IdDip_RapportoLavoro != null && idRapportoLavoroList.Contains(x.IdDip_RapportoLavoro.Value) &&
                                      x.Data >= model.Data.Dal &&
                                      x.Data <= model.Data.Al)
                        .OrderBy(x => x.IdDip_RapportoLavoro)
                        .ThenBy(x => x.Data)
                        .ToList();

                    retVal.Dip_GG_Richiesta = _mapper.Map<List<Dip_GG_RichiestaModel>>(richieste);
                }

                //eliminare
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<Dip_GG_Richiesta_DeleteOutModel>> Dip_GG_RichiestaDelete(GenericRequest<Dip_GG_Richiesta_DeleteInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new Dip_GG_Richiesta_DeleteOutModel();

                var entity = await _dip_GG_RichiestaRepository.FindByIdAsync(model.Data.Id);
                if (entity != null)
                {
                    var IdDip_RapportoLavoro = entity.IdDip_RapportoLavoro;
                    var GiornoCompetenza = entity.Data;

                    // dal client cancella solo chi ne ha il diritto, su un dipendente dell'azienda e fuori dai mesi approvati,
                    // controllando tutti i giorni della richiesta (il motore, sottoprocesso, no)
                    if (!isSubProcess)
                    {
                        var nonConsentita = await _gestionePresenzeUserUtility.VerificaCancellazione(this.CurrentUserId, IdDip_RapportoLavoro ?? 0, entity.Data, entity.DataA < entity.Data ? entity.Data : entity.DataA);
                        if (nonConsentita != null)
                        {
                            retVal.Messages.Add(new Message(nonConsentita, MessageType.Exception));
                            return retVal;
                        }
                    }

                    await _dip_GG_RichiestaRepository.DeleteAsync(entity);

                    if(!model.Data.ExcludeRicalc)
                        await CalculateGiorno(IdDip_RapportoLavoro ?? 0, GiornoCompetenza);
                }
                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<Dip_GG_RichiestaPutOutModel>> Dip_GG_RichiestaPut(GenericRequest<Dip_GG_RichiestaPutInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                Dip_GG_RichiestaPutOutModel retVal = new Dip_GG_RichiestaPutOutModel();
                retVal.Dip_GG_Richiesta = model.Data.Dip_GG_Richiesta;

                int idCompany;
                int.TryParse(this.CurrentCompany, out idCompany);



                Dip_GG_Richiesta? dip_GG_Richiesta = await _dip_GG_RichiestaRepository.FindByIdAsync(model.Data.Dip_GG_Richiesta.Id);
                if (dip_GG_Richiesta == null)
                {
                    dip_GG_Richiesta = _mapper.Map<Dip_GG_Richiesta>(model.Data.Dip_GG_Richiesta);
                    //dip_GG_Richiesta.IdDip_RapportoLavoro = model.Data.IdDip_RapportoLavoro;
                }
                else
                {
                    dip_GG_Richiesta = _mapper.Map<Dip_GG_Richiesta>(model.Data.Dip_GG_Richiesta);
                }

                dip_GG_Richiesta = await SalvaRichiestaAsync(dip_GG_Richiesta);
                retVal.Dip_GG_Richiesta = _mapper.Map<Dip_GG_RichiestaModel>(dip_GG_Richiesta);

                if(!model.Data.ExcludeRicalc)
                    await CalculateGiorno(dip_GG_Richiesta.IdDip_RapportoLavoro ?? 0, dip_GG_Richiesta.Data);


                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }


        // ── Validazione contatori ─────────────────────────────────────────────

        private record ValidazioneContatori(bool Bloccante, string? Messaggio);

        // Ore del giustificativo per ogni giorno del periodo richiesto.
        // Si saltano i giorni con 0 ore teoriche nel profilo orario (es. sabato e domenica con orario RIPOSO).
        // Giornata intera: le ore teoriche del giorno; senza profilo orario quel giorno, le ore inviate dal client.
        // Autorizzazione alle ore in piu': vale per tutti i giorni (anche riposo e festivi, dove lo straordinario
        // e' tutto fuori orario) e sempre per le ore indicate, mai per la giornata intera.
        private Dictionary<DateTime, TimeSpan> OreGiustificativoPerGiorno(Dip_GG_Richiesta richiesta, int idDip_RapportoLavoro)
        {
            var retVal = new Dictionary<DateTime, TimeSpan>();

            var body = string.IsNullOrEmpty(richiesta.Dati) ? null : JsonConvert.DeserializeObject<Dip_GG_Richiesta_Body_Giustificativo>(richiesta.Dati);
            if (body == null)
                return retVal;

            // giustificativo a importo: i giorni sono gli stessi, ma senza ore (hhmm puo' mancare)
            var oreRichieste = TimeSpan.TryParse(body.hhmm, out var hhmm) ? hhmm : TimeSpan.Zero;
            var oreTeoriche = _gestionePresenzeOreTeoriche.GetOreTeoriche(idDip_RapportoLavoro, richiesta.Data, richiesta.DataA);

            bool autorizzazione = _par_GiustificativiRepository.FindAll(j => j.Id == body.IdPar_Giustificativi)
                                                               .Select(j => j.AutorizzaStraordinario)
                                                               .FirstOrDefault();
            if (TipoGiustificativo(body.IdPar_Giustificativi) == TipoValore.Importo)
            {
                foreach (var (giorno, oreTeo) in oreTeoriche)
                    if (oreTeo != TimeSpan.Zero)
                        retVal[giorno] = TimeSpan.Zero;
                return retVal;
            }
            if (autorizzazione)
            {
                foreach (var giorno in oreTeoriche.Keys)
                    retVal[giorno] = oreRichieste;
                return retVal;
            }

            foreach (var (giorno, oreTeo) in oreTeoriche)
            {
                if (oreTeo == TimeSpan.Zero)
                    continue;

                retVal[giorno] = body.AllDay && oreTeo.HasValue ? oreTeo.Value : oreRichieste;
            }

            return retVal;
        }

        /// <summary>
        /// Giorni e ore di un giustificativo su un periodo, con le stesse regole delle richieste (giorni senza
        /// orario saltati, giornata intera = ore teoriche). Per chi registra direttamente un periodo (chat dell'HR).
        /// </summary>
        public Dictionary<DateTime, TimeSpan> GiorniGiustificativo(int idDip_RapportoLavoro, DateTime dal, DateTime al,
            int idPar_Giustificativi, TimeSpan? ore, bool allDay)
        {
            var richiesta = new Dip_GG_Richiesta
            {
                IdDip_RapportoLavoro = idDip_RapportoLavoro,
                RichiestaTipo = TipoRichiesta.Giustificativo,
                Data = dal.Date,
                DataA = al.Date < dal.Date ? dal.Date : al.Date,
                RichiestaApprovazioneData = string.Empty,
                RevocaApprovazioneData = string.Empty,
                Dati = JsonConvert.SerializeObject(new Dip_GG_Richiesta_Body_Giustificativo
                {
                    hhmm = ore != null ? $"{(int)ore.Value.TotalHours:D2}:{ore.Value.Minutes:D2}" : "00:00",
                    AllDay = allDay,
                    IdPar_Giustificativi = idPar_Giustificativi
                })
            };
            return OreGiustificativoPerGiorno(richiesta, idDip_RapportoLavoro);
        }

        private TipoValore TipoGiustificativo(int idPar_Giustificativi) =>
            _par_GiustificativiRepository.FindAll(j => j.Id == idPar_Giustificativi).Select(j => j.Tipo).FirstOrDefault();

        /// <summary>Richiesta di un giustificativo a importo senza importo positivo: messaggio di errore (null se va bene).</summary>
        private string? ControllaImportoRichiesta(Dip_GG_Richiesta richiesta)
        {
            var body = string.IsNullOrEmpty(richiesta.Dati) ? null : JsonConvert.DeserializeObject<Dip_GG_Richiesta_Body_Giustificativo>(richiesta.Dati);
            if (body == null || TipoGiustificativo(body.IdPar_Giustificativi) != TipoValore.Importo)
                return null;
            return body.Importo is decimal importo && importo > 0 && importo < 100_000_000m
                ? null
                : AttendanceTrackingMessages.Get("GiustificativoImportoObbligatorio");
        }

        /// <summary>Richiesta di un giustificativo a ore (non giornata intera) senza ora di inizio valida: messaggio di errore (null se va bene).</summary>
        private string? ControllaDalleRichiesta(Dip_GG_Richiesta richiesta)
        {
            var body = string.IsNullOrEmpty(richiesta.Dati) ? null : JsonConvert.DeserializeObject<Dip_GG_Richiesta_Body_Giustificativo>(richiesta.Dati);
            if (body == null || body.AllDay)
                return null;
            var par = _par_GiustificativiRepository.FindAll(j => j.Id == body.IdPar_Giustificativi)
                                                   .Select(j => new { j.Tipo, j.AutorizzaStraordinario, j.AnnullaPausa })
                                                   .FirstOrDefault();
            if (par == null || !GestionePresenzeGiustificativiOrari.RichiedeDalle(par.Tipo, par.AutorizzaStraordinario, par.AnnullaPausa))
                return null;
            return GestionePresenzeGiustificativiOrari.TryParseDalle(body.From, out _)
                ? null
                : AttendanceTrackingMessages.Get("GiustificativoDalleObbligatorio");
        }

        private async Task<ValidazioneContatori> ValidaContatoriAsync(
            Dip_GG_Richiesta richiesta,
            int idDip_RapportoLavoro,
            TimeSpan oreRichieste)
        {
            if (string.IsNullOrEmpty(richiesta.Dati))
                return new ValidazioneContatori(false, null);

            var body = JsonConvert.DeserializeObject<Dip_GG_Richiesta_Body_Giustificativo>(richiesta.Dati);
            if (body == null)
                return new ValidazioneContatori(false, null);

            var parJust = _par_GiustificativiRepository
                .FindAll(j => j.Id == body.IdPar_Giustificativi)
                .FirstOrDefault();

            if (parJust == null
                || parJust.TipoContatore == TipoContatore.NoContatore
                || parJust.TipoContatore == TipoContatore.Contatore)
                return new ValidazioneContatori(false, null);

            var reqContatori = new GenericRequest<Contatori_Calcolo_InModel>();
            reqContatori.Data.IdDip_RapportoLavoro = idDip_RapportoLavoro;
            reqContatori.Data.Anno                 = richiesta.Data.Year;
            reqContatori.Data.Mese                 = richiesta.Data.Month;

            var resContatori = await _contatoriService.CalcolaContatori(reqContatori, true);
            if (!resContatori.Success || resContatori.Data == null)
                return new ValidazioneContatori(false, null);

            var risultato = resContatori.Data.Risultati
                .FirstOrDefault(r => r.IdPar_Giustificativi == body.IdPar_Giustificativi);
            if (risultato == null)
                return new ValidazioneContatori(false, null);

            // i saldi sono nel formato di visualizzazione ("[-][Xg ]HH:mm"): TimeSpan.Parse non gestisce "Xg"
            TimeSpan saldoAdOggi = ContatoriService.ContatoriService.ParseTimeSpanDisplay(risultato.PeriodoPrecedente.Saldo)
                                 + ContatoriService.ContatoriService.ParseTimeSpanDisplay(risultato.PeriodoCorrente.Saldo);
            TimeSpan saldoFuturo = saldoAdOggi + ContatoriService.ContatoriService.ParseTimeSpanDisplay(risultato.PeriodoSuccessivo.Saldo);

            string nomeJust = parJust.Descrizione ?? parJust.Codice ?? AttendanceTrackingMessages.Get("JustificationFallbackName");

            if (parJust.TipoContatore == TipoContatore.ContatoreConBlocco && saldoFuturo < oreRichieste)
                return new ValidazioneContatori(
                    Bloccante: true,
                    Messaggio: AttendanceTrackingMessages.Get("BalanceInsufficient", nomeJust, ContatoriService.ContatoriService.FormatTimeSpanDisplay(saldoFuturo), ContatoriService.ContatoriService.FormatTimeSpanDisplay(oreRichieste)));

            if (saldoAdOggi < oreRichieste)
                return new ValidazioneContatori(
                    Bloccante: false,
                    Messaggio: AttendanceTrackingMessages.Get("BalanceWarningFutureCovers", nomeJust, ContatoriService.ContatoriService.FormatTimeSpanDisplay(saldoAdOggi), ContatoriService.ContatoriService.FormatTimeSpanDisplay(saldoFuturo)));

            return new ValidazioneContatori(false, null);
        }

        // ─────────────────────────────────────────────────────────────────────

        // ricalcolo dei giorni dal al, un mese alla volta (il motore lavora per mese)
        private async Task CalculateGiorni(int IdDip_RapportoLavoro, DateTime dal, DateTime al)
        {
            for (var inizio = dal.Date; inizio <= al.Date;)
            {
                var fine = new DateTime(inizio.Year, inizio.Month, DateTime.DaysInMonth(inizio.Year, inizio.Month));
                if (fine > al.Date)
                    fine = al.Date;
                await CalculateGiorno(IdDip_RapportoLavoro, inizio, fine);
                inizio = fine.AddDays(1);
            }
        }

        private async Task CalculateGiorno(int IdDip_RapportoLavoro, DateTime GiornoCompetenza, DateTime? GiornoFine = null)
        {
            User_DATA_COMB_DipAna_DipRapp user_DATA_COMB_DipAna_DipRapp = await _gestionePresenzeUserUtility.Get_DipRapp_DipAna(IdDip_RapportoLavoro);

            if (user_DATA_COMB_DipAna_DipRapp != null && user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro != null && user_DATA_COMB_DipAna_DipRapp.dip_Anagrafica != null)
            {
                var TimeSheet_Calculate = new GenericRequest<TimeSheet_CalculateInModel>();
                TimeSheet_Calculate.Data = new TimeSheet_CalculateInModel()
                {
                    TimeSheet_Calculate = new TimeSheet_CalculateModel()
                    {
                        SelectedUserId = new List<string>() { user_DATA_COMB_DipAna_DipRapp.dip_Anagrafica.IdAspNetUsers },
                        Dal = GiornoCompetenza,
                        Al = GiornoFine ?? GiornoCompetenza,
                        Month = GiornoCompetenza.Month,
                        Year = GiornoCompetenza.Year,
                    }
                };

                await _timeSheet_EngineService.Calculate(TimeSheet_Calculate, true);

                
            }
        }
    }

    public interface IDip_GG_RichiestaService : IServiceBase
    {
        public Task<GenericResult<Dip_GG_Richiesta_GetAll4User_OutModel>> GetAll4User(GenericRequest<Dip_GG_Richiesta_GetAll4User_InModel> model, Boolean isSubProcess);
        public Task<GenericResult<Dip_GG_Richiesta_GetAll4Admin_OutModel>> GetAll4Admin(GenericRequest<Dip_GG_Richiesta_GetAll4Admin_InModel> model, Boolean isSubProcess);
        public Task<GenericResult<Dip_GG_Richiesta_Count_OutModel>> RichiestaCount(GenericRequest<Dip_GG_Richiesta_Count_InModel> model, Boolean isSubProcess);
        public Task<GenericResult<Dip_GG_Richiesta_Send_OutModel>> Send(GenericRequest<Dip_GG_Richiesta_Send_InModel> model, Boolean isSubProcess);
        public Task<GenericResult<Dip_GG_Richiesta_SetState_OutModel>> SetState(GenericRequest<Dip_GG_Richiesta_SetState_InModel> model, Boolean isSubProcess);
        public Task<GenericResult<Dip_GG_Richiesta_AnnullaApprovata_OutModel>> AnnullaApprovata(GenericRequest<Dip_GG_Richiesta_AnnullaApprovata_InModel> model, Boolean isSubProcess);
        public Task<GenericResult<Dip_GG_Richiesta_NotaSpesaUpdate_OutModel>> NotaSpesaUpdate(GenericRequest<Dip_GG_Richiesta_NotaSpesaUpdate_InModel> model, Boolean isSubProcess);
        public Task<GenericResult<Dip_GG_Richiesta_Get_4Calculation_OutModel>> Dip_GG_Richiesta_Get_4Calculation(GenericRequest<Dip_GG_Richiesta_Get_4Calculation_InModel> model, Boolean isSubProcess);
        public Task<GenericResult<Dip_GG_Richiesta_DeleteOutModel>> Dip_GG_RichiestaDelete(GenericRequest<Dip_GG_Richiesta_DeleteInModel> model, bool isSubProcess);
        public Task<GenericResult<Dip_GG_RichiestaPutOutModel>> Dip_GG_RichiestaPut(GenericRequest<Dip_GG_RichiestaPutInModel> model, bool isSubProcess);
        public Dictionary<DateTime, TimeSpan> GiorniGiustificativo(int idDip_RapportoLavoro, DateTime dal, DateTime al, int idPar_Giustificativi, TimeSpan? ore, bool allDay);

    }
}
