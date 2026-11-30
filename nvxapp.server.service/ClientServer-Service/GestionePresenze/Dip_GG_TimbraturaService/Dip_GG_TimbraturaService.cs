using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using nvxapp.server.Base;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Entities.Tenant;
using nvxapp.server.data.Entities.Tenant.GestionePresenze;
using nvxapp.server.data.Localization;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.data.Repositories.Tenant.GestionePresenze;
using nvxapp.server.service.ClientServer_Service.GestionePresenze._utility;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_TimbraturaService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_RapportoLavoroService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Par_AttivitaService;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Par_AttivitaService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.TimeSheet_EngineService;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.TimeSheet_EngineService.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;

namespace nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_TimbraturaService
{

    public class Dip_GG_TimbraturaService : ServiceBase, IDip_GG_TimbraturaService
    {
        private readonly IGestionePresenzeUserUtility _gestionePresenzeUserUtility;
        private readonly IDip_GG_TimbraturaRepository _dip_GG_TimbraturaRepository;
        private readonly IDip_GG_TimbraturaInfoRepository _dip_GG_TimbraturaInfoRepository;
        private readonly IDip_RapportoLavoroRepository _dip_RapportoLavoroRepository;

        private IPar_AttivitaService _par_AttivitaService;
        private ITimeSheet_EngineService_OnlyCalculate _timeSheet_EngineService;

        public Dip_GG_TimbraturaService(IMapper mapper,
                                          UserManager<ApplicationUser> userManager,
                                          IAspNetUsersRepository aspNetUsersRepository,
                                          IOptions<JwtParameter> jwtParameter,
                                          IHttpContextAccessor httpContextAccessor,
                                          IConfiguration configuration,
                                          ITimeSheet_EngineService_OnlyCalculate timeSheet_EngineService,
                                          IPar_AttivitaService par_AttivitaService, 

                                          IDip_RapportoLavoroRepository dip_RapportoLavoroRepository,
                                          IGestionePresenzeUserUtility gestionePresenzeUserUtility,
                                          IDip_GG_TimbraturaRepository dip_GG_TimbraturaRepository,
                                          IDip_GG_TimbraturaInfoRepository dip_GG_TimbraturaInfoRepository
                                  ) : base(mapper, userManager, aspNetUsersRepository, jwtParameter, configuration, httpContextAccessor)
        {
            _gestionePresenzeUserUtility = gestionePresenzeUserUtility;
            _dip_GG_TimbraturaRepository = dip_GG_TimbraturaRepository;
            _dip_GG_TimbraturaInfoRepository = dip_GG_TimbraturaInfoRepository;
            _dip_RapportoLavoroRepository = dip_RapportoLavoroRepository;

            _timeSheet_EngineService = timeSheet_EngineService;
            _par_AttivitaService = par_AttivitaService;

        }

        public virtual async Task<GenericResult<Dip_GG_Timbratura_GetAll_OutModel>> GetAll(GenericRequest<Dip_GG_Timbratura_GetAll_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                Dip_GG_Timbratura_GetAll_OutModel retVal = new Dip_GG_Timbratura_GetAll_OutModel();

                string userId = string.IsNullOrEmpty(model.Data.IdAspNetUsers) ? this.CurrentUserId : model.Data.IdAspNetUsers;

                User_DATA_COMB_DipAna_DipRapp user_DATA_COMB_DipAna_DipRapp = await _gestionePresenzeUserUtility.Get_DipAna_DipRapp(userId, true);

                if (user_DATA_COMB_DipAna_DipRapp != null && user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro != null)
                {

                    List<Dip_GG_Timbratura> timbratura = _dip_GG_TimbraturaRepository.FindAll(x => x.GiornoCompetenza.Year == model.Data.Year &&
                                                                                              x.GiornoCompetenza.Month == model.Data.Month &&
                                                                                              x.IdDip_RapportoLavoro == user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id)
                                                                                     .OrderBy(x => x.TimbraturaOriginale).ToList();

                    var groupedByDay = timbratura.GroupBy(x => x.GiornoCompetenza.Date).ToList();

                    foreach (var group in groupedByDay)
                    {
                        for (int i = 0; i < group.Count(); i++)
                        {
                            var timbraturaItem = group.ElementAt(i);

                            // Applica la logica solo se il TipoTimbratura è diverso da Attivita
                            //if (timbraturaItem.TimbraturaTipo != TipoTimbratura.Attivita)
                            //{
                            //    timbraturaItem.TimbraturaTipo = (i % 2 == 0) ? TipoTimbratura.Entrata : TipoTimbratura.Uscita;
                            //}
                        }
                    }

                    retVal.Dip_GG_Timbratura = _mapper.Map<List<Dip_GG_TimbraturaModel>>(timbratura);

                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<Dip_GG_Timbratura_StampPrepare_OutModel>> PrepareStamp(GenericRequest<Dip_GG_Timbratura_StampPrepare_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                Dip_GG_Timbratura_StampPrepare_OutModel retVal = new Dip_GG_Timbratura_StampPrepare_OutModel();

                retVal.CurrentDate = DateTime.Now;
                if(!string.IsNullOrEmpty(model.Data.IdAspNetUsers))
                    retVal.IdAspNetUsers = model.Data.IdAspNetUsers;
                else
                    retVal.IdAspNetUsers = this.CurrentUserId;


                User_DATA_COMB_DipAna_DipRapp userData = await _gestionePresenzeUserUtility.Get_DipAna_DipRapp(retVal.IdAspNetUsers, false);
                if (userData?.dip_RapportoLavoro != null)
                {
                    retVal.IdPar_Attivita = userData.dip_RapportoLavoro.IdAz_SubCommessaAttivita;
                }


                var req_1 = new GenericRequest<Par_Attivita_Get_4User_InModel>();
                req_1.Data = new Par_Attivita_Get_4User_InModel()
                {
                    Giorno = retVal.CurrentDate,
                    UserId = retVal.IdAspNetUsers
                };

                var res_1 = await _par_AttivitaService.Par_AttivitaGet_4User(req_1, true);
                if(res_1.Success && res_1.Data != null)
                {
                  retVal.Par_Attivita = res_1.Data.Par_Attivita;
                }

                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }


        public virtual async Task<GenericResult<Dip_GG_Timbratura_Stamp_OutModel>> Stamp(GenericRequest<Dip_GG_Timbratura_Stamp_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                Dip_GG_Timbratura_Stamp_OutModel retVal = new Dip_GG_Timbratura_Stamp_OutModel();

                // Il client manda ISO 8601 senza offset, es. "2026-03-12T10:28:00"
                // DateTimeOffset.Parse lo interpreta come ora locale del server → corretto
                DateTime finalDate = DateTimeOffset.Parse(
                    model.Data.DateStamp,
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AssumeLocal
                ).LocalDateTime;

                User_DATA_COMB_DipAna_DipRapp user_DATA_COMB_DipAna_DipRapp = await _gestionePresenzeUserUtility.Get_DipAna_DipRapp(this.CurrentUserId, true);

                if (user_DATA_COMB_DipAna_DipRapp != null && user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro != null)
                {
                    // anti-doppione (solo con l'id del dispositivo, lavoro senza rete): id gia' ricevuto = timbratura gia' registrata, non se ne crea un'altra
                    var idDispositivo = (model.Data.IdDispositivo ?? string.Empty).Trim();
                    if (idDispositivo.Length > 0)
                    {
                        if (idDispositivo.Length > 64 || !idDispositivo.All(c => char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_'))
                        {
                            retVal.Messages.Add(new Message(AttendanceTrackingMessages.Get("TimbIdDispositivoNonValido"), MessageType.Exception));
                            return retVal;
                        }
                        var idRapportoDisp = user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id;
                        if (_dip_GG_TimbraturaInfoRepository.FindAll(i => i.IdDip_RapportoLavoro == idRapportoDisp && i.IdDispositivo == idDispositivo).Any())
                        {
                            retVal.Messages.Add(new Message(AttendanceTrackingMessages.Get("TimbOfflineGiaRicevuta"), MessageType.Information));
                            return retVal;
                        }
                    }

                    // dal client non si movimentano i giorni fuori dal rapporto di lavoro (le chiamate interne del motore sono gia' nel rapporto)
                    if (!isSubProcess)
                    {
                        var fuoriRapporto = _gestionePresenzeUserUtility.VerificaGiorniNelRapporto(user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id, finalDate, finalDate);
                        if (fuoriRapporto != null)
                        {
                            retVal.Messages.Add(new Message(fuoriRapporto, MessageType.Exception));
                            return retVal;
                        }
                    }

                    // la timbratura e' sempre su un'attivita': senza attivita' si usa quella proposta,
                    // dal client il dipendente puo' usare solo quelle consentite
                    int idAz_SubCommessaAttivita = await _gestionePresenzeUserUtility.GetIdAz_SubCommessaAttivita_4Timbratura(user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id, model.Data.IdAz_SubCommessaAttivita);
                    if (!isSubProcess)
                    {
                        var nonConsentita = await _gestionePresenzeUserUtility.VerificaAttivitaConsentita(user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id, idAz_SubCommessaAttivita);
                        if (nonConsentita != null)
                        {
                            retVal.Messages.Add(new Message(nonConsentita, MessageType.Exception));
                            return retVal;
                        }
                    }

                    Dip_GG_Timbratura dip_GG_Timbratura = new Dip_GG_Timbratura()
                    {
                        IdDip_RapportoLavoro = user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id,
                        Timbratura = finalDate,
                        TimbraturaOriginale = finalDate,
                        TimbraturaArrotondata = finalDate,
                        GiornoCompetenza = finalDate.Date,
                        TimbraturaTipo = TipoTimbratura.SenzaVerso,
                        RichiestaStato = StatoRichiesta.Diretta,
                        IdAz_SubCommessaAttivita = idAz_SubCommessaAttivita //nvx 27/04/2026
                    };
                    dip_GG_Timbratura = await _dip_GG_TimbraturaRepository.UpsertAsync(dip_GG_Timbratura);

                    // con l'id del dispositivo si salva la riga di informazioni (indice univoco per rapporto di lavoro): anti-doppione anche in contemporanea
                    if (idDispositivo.Length > 0)
                    {
                        try
                        {
                            await _dip_GG_TimbraturaInfoRepository.CreateAsync(new Dip_GG_TimbraturaInfo
                            {
                                IdDip_GG_Timbratura = dip_GG_Timbratura.Id,
                                IdDip_RapportoLavoro = dip_GG_Timbratura.IdDip_RapportoLavoro,
                                Origine = OrigineTimbratura.App,
                                DataRicezione = DateTime.Now,
                                IdDispositivo = idDispositivo
                            });
                        }
                        catch (DbUpdateException)
                        {
                            // stesso id usato in contemporanea da un'altra chiamata: la timbratura appena creata si toglie
                            await _dip_GG_TimbraturaRepository.DeleteAsync(dip_GG_Timbratura);
                            retVal.Messages.Add(new Message(AttendanceTrackingMessages.Get("TimbOfflineGiaRicevuta"), MessageType.Information));
                            return retVal;
                        }
                    }
                    
                    //aggiono l'attivita del dip rapporto
                    user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.IdAz_SubCommessaAttivita = idAz_SubCommessaAttivita;
                    await _dip_RapportoLavoroRepository.UpsertAsync(user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro);

                    if(!model.Data.ExcludeRicalc)
                        await CalculateGiorno(dip_GG_Timbratura.IdDip_RapportoLavoro, dip_GG_Timbratura.GiornoCompetenza);

                }

                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<Dip_GG_Timbratura_Get_4Calculation_OutModel>> Dip_GG_Timbratura_Get_4Calculation(GenericRequest<Dip_GG_Timbratura_Get_4Calculation_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                Dip_GG_Timbratura_Get_4Calculation_OutModel retVal = new Dip_GG_Timbratura_Get_4Calculation_OutModel();

                // Recupera i IdDip_RapportoLavoro per tutti gli utenti richiesti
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
                    List<Dip_GG_Timbratura> timbrature = _dip_GG_TimbraturaRepository
                        .FindAll(x => idRapportoLavoroList.Contains(x.IdDip_RapportoLavoro) &&
                                      x.GiornoCompetenza >= model.Data.Dal &&
                                      x.GiornoCompetenza <= model.Data.Al)
                        .OrderBy(x => x.IdDip_RapportoLavoro)
                        .ThenBy(x => x.TimbraturaOriginale)
                        .ToList();

                    retVal.Dip_GG_Timbratura = _mapper.Map<List<Dip_GG_TimbraturaModel>>(timbrature);

                    // esito della timbratura evoluta (posizione, QR, kiosk): icone del cartellino
                    var idTimbrature = timbrature.Select(x => x.Id).ToList();
                    var info = _dip_GG_TimbraturaInfoRepository
                        .FindAll(i => idTimbrature.Contains(i.IdDip_GG_Timbratura))
                        .Select(i => new { i.IdDip_GG_Timbratura, i.EsitoGeofence, i.DistanzaMetri, i.PrecisioneMetri, i.Origine, i.Differita })
                        .ToList()
                        .ToDictionary(i => i.IdDip_GG_Timbratura);
                    foreach (var m in retVal.Dip_GG_Timbratura)
                        if (info.TryGetValue(m.Id, out var i))
                        {
                            m.EsitoGeofence = i.EsitoGeofence;
                            m.DistanzaMetri = i.DistanzaMetri;
                            m.PrecisioneMetri = i.PrecisioneMetri;
                            m.Origine = i.Origine;
                            m.Differita = i.Differita;
                        }
                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<Dip_GG_TimbraturaGetOutModel>> Dip_GG_TimbraturaGet(GenericRequest<Dip_GG_TimbraturaGetInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                Dip_GG_TimbraturaGetOutModel retVal = new Dip_GG_TimbraturaGetOutModel();

                User_DATA_COMB_DipAna_DipRapp user_DATA_COMB_DipAna_DipRapp = await _gestionePresenzeUserUtility.Get_DipRapp_DipAna(model.Data.IdDip_RapportoLavoro);

                if (user_DATA_COMB_DipAna_DipRapp != null && user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro != null)
                {
                    Dip_GG_Timbratura? dip_GG_Timbratura = await _dip_GG_TimbraturaRepository.FindByIdAsync(model.Data.Id);

                    if (dip_GG_Timbratura == null)
                        dip_GG_Timbratura = new Dip_GG_Timbratura()
                        {
                            Id = 0,
                            IdDip_RapportoLavoro = user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id,
                            Timbratura = model.Data.Data != null ? model.Data.Data.Value : DateTime.Now,
                            TimbraturaOriginale = model.Data.Data != null ? model.Data.Data.Value : DateTime.Now,
                            TimbraturaArrotondata = model.Data.Data != null ? model.Data.Data.Value : DateTime.Now,
                            TimbraturaTipo = TipoTimbratura.SenzaVerso,
                            GiornoCompetenza = model.Data.Data != null ? model.Data.Data.Value : DateTime.Now,
                            // nuova timbratura: attivita' proposta (ultima timbratura, rapporto o default)
                            IdAz_SubCommessaAttivita = await _gestionePresenzeUserUtility.GetIdAz_SubCommessaAttivita_Proposta(user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro.Id)
                        };


                    retVal.Dip_GG_Timbratura = _mapper.Map<Dip_GG_TimbraturaModel>(dip_GG_Timbratura);
                }

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<Dip_GG_TimbraturaPutOutModel>> Dip_GG_TimbraturaPut(GenericRequest<Dip_GG_TimbraturaPutInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                Dip_GG_TimbraturaPutOutModel retVal = new Dip_GG_TimbraturaPutOutModel();
                retVal.Dip_GG_Timbratura = model.Data.Dip_GG_Timbratura;

                int idCompany;
                int.TryParse(this.CurrentCompany, out idCompany);

                Dip_GG_Timbratura? dip_GG_Timbratura = await _dip_GG_TimbraturaRepository.FindByIdAsync(model.Data.Dip_GG_Timbratura.Id);
                if (dip_GG_Timbratura == null)
                {
                    dip_GG_Timbratura = _mapper.Map<Dip_GG_Timbratura>(model.Data.Dip_GG_Timbratura);
                    if (model.Data.IdDip_RapportoLavoro > 0)
                        dip_GG_Timbratura.IdDip_RapportoLavoro = model.Data.IdDip_RapportoLavoro;
                    dip_GG_Timbratura.TimbraturaOriginale = dip_GG_Timbratura.Timbratura;
                }
                else
                {
                    dip_GG_Timbratura = _mapper.Map<Dip_GG_Timbratura>(model.Data.Dip_GG_Timbratura);
                }

                // la timbratura e' sempre su un'attivita': senza attivita' (o con una non piu' esistente) si usa quella proposta
                dip_GG_Timbratura.IdAz_SubCommessaAttivita = await _gestionePresenzeUserUtility.GetIdAz_SubCommessaAttivita_4Timbratura(dip_GG_Timbratura.IdDip_RapportoLavoro, dip_GG_Timbratura.IdAz_SubCommessaAttivita);

                // dal client non si movimentano i giorni fuori dal rapporto di lavoro (le chiamate interne del motore sono gia' nel rapporto)
                if (!isSubProcess)
                {
                    var fuoriRapporto = _gestionePresenzeUserUtility.VerificaGiorniNelRapporto(dip_GG_Timbratura.IdDip_RapportoLavoro, dip_GG_Timbratura.GiornoCompetenza, dip_GG_Timbratura.GiornoCompetenza);
                    if (fuoriRapporto != null)
                    {
                        retVal.Messages.Add(new Message(fuoriRapporto, MessageType.Exception));
                        return retVal;
                    }
                }

                dip_GG_Timbratura = await _dip_GG_TimbraturaRepository.UpsertAsync(dip_GG_Timbratura);
                retVal.Dip_GG_Timbratura = _mapper.Map<Dip_GG_TimbraturaModel>(dip_GG_Timbratura);

                if(!model.Data.ExcludeRicalc)
                    await CalculateGiorno(dip_GG_Timbratura.IdDip_RapportoLavoro, dip_GG_Timbratura.GiornoCompetenza);



                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<Dip_GG_Timbratura_DeleteOutModel>> Dip_GG_TimbraturaDelete(GenericRequest<Dip_GG_Timbratura_DeleteInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                Dip_GG_Timbratura_DeleteOutModel retVal = new Dip_GG_Timbratura_DeleteOutModel();

                var entity = await _dip_GG_TimbraturaRepository.FindByIdAsync(model.Data.Id);
                if (entity != null)
                {

                    var IdDip_RapportoLavoro = entity.IdDip_RapportoLavoro;
                    var GiornoCompetenza = entity.GiornoCompetenza;

                    // dal client cancella solo chi ne ha il diritto, su un dipendente dell'azienda e fuori dai mesi approvati (il motore, sottoprocesso, no)
                    if (!isSubProcess)
                    {
                        var nonConsentita = await _gestionePresenzeUserUtility.VerificaCancellazione(this.CurrentUserId, IdDip_RapportoLavoro, GiornoCompetenza, GiornoCompetenza);
                        if (nonConsentita != null)
                        {
                            retVal.Messages.Add(new Message(nonConsentita, MessageType.Exception));
                            return retVal;
                        }
                    }

                    await _dip_GG_TimbraturaRepository.DeleteAsync(entity);

                    if(!model.Data.ExcludeRicalc)
                        await CalculateGiorno(IdDip_RapportoLavoro, GiornoCompetenza);
                }

                

                

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
    
    
        private  async Task CalculateGiorno(int IdDip_RapportoLavoro , DateTime GiornoCompetenza)
        {
            User_DATA_COMB_DipAna_DipRapp user_DATA_COMB_DipAna_DipRapp = await _gestionePresenzeUserUtility.Get_DipRapp_DipAna(IdDip_RapportoLavoro);

                if (user_DATA_COMB_DipAna_DipRapp != null && user_DATA_COMB_DipAna_DipRapp.dip_RapportoLavoro != null && user_DATA_COMB_DipAna_DipRapp.dip_Anagrafica!= null)
                {
                    var TimeSheet_Calculate = new GenericRequest<TimeSheet_CalculateInModel>();
                    TimeSheet_Calculate.Data = new TimeSheet_CalculateInModel()
                    {
                        TimeSheet_Calculate = new TimeSheet_CalculateModel()
                        {
                            SelectedUserId = new List<string>() { user_DATA_COMB_DipAna_DipRapp.dip_Anagrafica.IdAspNetUsers }, 
                            Dal = GiornoCompetenza,
                            Al = GiornoCompetenza,
                            Month = GiornoCompetenza.Month,
                            Year = GiornoCompetenza.Year,
                        }
                    };

                    await _timeSheet_EngineService.Calculate(TimeSheet_Calculate, true);
                }
        }
        
    }

    public interface IDip_GG_TimbraturaService : IServiceBase
    {
        public Task<GenericResult<Dip_GG_Timbratura_GetAll_OutModel>> GetAll(GenericRequest<Dip_GG_Timbratura_GetAll_InModel> model, Boolean isSubProcess);
        public Task<GenericResult<Dip_GG_Timbratura_Stamp_OutModel>> Stamp(GenericRequest<Dip_GG_Timbratura_Stamp_InModel> model, Boolean isSubProcess);
        public Task<GenericResult<Dip_GG_TimbraturaPutOutModel>> Dip_GG_TimbraturaPut(GenericRequest<Dip_GG_TimbraturaPutInModel> model, bool isSubProcess);
        public Task<GenericResult<Dip_GG_TimbraturaGetOutModel>> Dip_GG_TimbraturaGet(GenericRequest<Dip_GG_TimbraturaGetInModel> model, bool isSubProcess);
        public Task<GenericResult<Dip_GG_Timbratura_Get_4Calculation_OutModel>> Dip_GG_Timbratura_Get_4Calculation(GenericRequest<Dip_GG_Timbratura_Get_4Calculation_InModel> model, Boolean isSubProcess);
        public Task<GenericResult<Dip_GG_Timbratura_DeleteOutModel>> Dip_GG_TimbraturaDelete(GenericRequest<Dip_GG_Timbratura_DeleteInModel> model, bool isSubProcess);


        public Task<GenericResult<Dip_GG_Timbratura_StampPrepare_OutModel>> PrepareStamp(GenericRequest<Dip_GG_Timbratura_StampPrepare_InModel> model, Boolean isSubProcess);

    }


}