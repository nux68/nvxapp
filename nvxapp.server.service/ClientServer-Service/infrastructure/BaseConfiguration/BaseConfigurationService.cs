using AutoMapper;
using System.Net.Mail;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using nvxapp.server.Base;
using nvxapp.server.data.Entities;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Localization;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.BaseConfiguration.Models;
using nvxapp.server.service.ClientServer_Service.Infrastructure.CompanyApplication;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Storage;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;
using BaseConfigurationEntity = nvxapp.server.data.Entities.Public.BaseConfiguration;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.BaseConfiguration
{
    /*
     Configurazione di base dell'installazione (ANALISI_INFRASTRUCTURE_LICENZE.md, "Configurazione di base e modalita' piani").
        - lettura e modifica: solo SuperUser (ruolo letto dal token, mai dal client)
        - PlansModeGet: lettura ANONIMA della sola modalita' piani, per le pagine pubbliche (vetrina, registrazione)
        - SignupStatusGet: lettura ANONIMA del solo stato delle iscrizioni (chiuse o aperte), per la pagina di registrazione (BETA53)
        - PublicInfoGet: lettura ANONIMA dei soli dati pubblici del promotore, per le pagine legali (privacy, condizioni, DPA, contatti...)
     Il rifiuto delle sottoscrizioni non Free con la modalita' "solo Free" sta in LicenseSubscriptionManager.
    */
    public class BaseConfigurationService : ServiceBase, IBaseConfigurationService
    {
        private readonly IBaseConfigurationRepository _baseConfigurationRepository;
        private readonly IApplicationActivationAuthorizer _authorizer;
        private readonly IDiskSpaceMonitor _diskSpaceMonitor;

        public BaseConfigurationService(IMapper mapper,
                                        UserManager<ApplicationUser> userManager,
                                        IAspNetUsersRepository aspNetUsersRepository,
                                        IOptions<JwtParameter> jwtParameter,
                                        IHttpContextAccessor httpContextAccessor,
                                        IConfiguration configuration,
                                        IBaseConfigurationRepository baseConfigurationRepository,
                                        IApplicationActivationAuthorizer authorizer,
                                        IDiskSpaceMonitor diskSpaceMonitor) : base(mapper, userManager, aspNetUsersRepository, jwtParameter, configuration, httpContextAccessor)
        {
            _baseConfigurationRepository = baseConfigurationRepository;
            _authorizer = authorizer;
            _diskSpaceMonitor = diskSpaceMonitor;
        }

        public virtual async Task<GenericResult<BaseConfigurationGetOutModel>> BaseConfigurationGet(GenericRequest<BaseConfigurationGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await SoloSuperUser();
                return new BaseConfigurationGetOutModel { Configuration = await ConfigurationAsync() };
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<BaseConfigurationPutOutModel>> BaseConfigurationPut(GenericRequest<BaseConfigurationPutInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await SoloSuperUser();
                var dati = model.Data?.Configuration ?? throw new UserMessageException(InfrastructureMessages.Get("BaseConfigurationInvalid"));
                if (!Enum.IsDefined(typeof(PlansMode), dati.PlansMode))
                    throw new UserMessageException(InfrastructureMessages.Get("BaseConfigurationInvalid"));

                var valori = new BaseConfigurationEntity
                {
                    PlansMode = (PlansMode)dati.PlansMode,
                    PromoterName = Testo(dati.PromoterName, BaseConfigurationEntity.PromoterNameMaxLength),
                    ContactEmail = Email(dati.ContactEmail, BaseConfigurationEntity.ContactEmailMaxLength),
                    PecEmail = Email(dati.PecEmail, BaseConfigurationEntity.PecEmailMaxLength),
                    PromoterAddress = Testo(dati.PromoterAddress, BaseConfigurationEntity.PromoterAddressMaxLength),
                    ProjectStartDate = dati.ProjectStartDate?.Date,
                    ServiceName = Testo(dati.ServiceName, BaseConfigurationEntity.ServiceNameMaxLength),
                    FreeSignupsClosed = dati.FreeSignupsClosed,
                    DiskAlertThresholdPercent = dati.DiskAlertThresholdPercent
                };
                if (valori.DiskAlertThresholdPercent < BaseConfigurationEntity.DiskAlertThresholdMin || valori.DiskAlertThresholdPercent > BaseConfigurationEntity.DiskAlertThresholdMax)
                    throw new UserMessageException(InfrastructureMessages.Get("BaseConfigurationInvalid"));
                await _baseConfigurationRepository.SetAsync(valori);
                return new BaseConfigurationPutOutModel { Configuration = await ConfigurationAsync() };
            }, isSubProcess);
        }

        // anonimo: restituisce solo la modalita' piani
        public virtual async Task<GenericResult<PlansModeGetOutModel>> PlansModeGet(GenericRequest<PlansModeGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
                new PlansModeGetOutModel { PlansMode = (int)await _baseConfigurationRepository.GetPlansModeAsync() }, isSubProcess);
        }

        // anonimo: restituisce solo se le nuove iscrizioni sono chiuse
        public virtual async Task<GenericResult<SignupStatusGetOutModel>> SignupStatusGet(GenericRequest<SignupStatusGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
                new SignupStatusGetOutModel { Closed = await _baseConfigurationRepository.GetFreeSignupsClosedAsync() }, isSubProcess);
        }

        // anonimo: restituisce solo i dati pubblici del promotore (vuoti se non ancora inseriti)
        public virtual async Task<GenericResult<PublicInfoGetOutModel>> PublicInfoGet(GenericRequest<PublicInfoGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var riga = await _baseConfigurationRepository.GetAsync();
                return new PublicInfoGetOutModel
                {
                    PromoterName = riga?.PromoterName,
                    ContactEmail = riga?.ContactEmail,
                    PecEmail = riga?.PecEmail,
                    PromoterAddress = riga?.PromoterAddress,
                    ProjectStartDate = riga?.ProjectStartDate,
                    ServiceName = riga?.ServiceName
                };
            }, isSubProcess);
        }

        // testo libero: senza spazi ai bordi, vuoto = non impostato, oltre il massimo = non valido
        private static string? Testo(string? valore, int maxLength)
        {
            var t = valore?.Trim();
            if (string.IsNullOrEmpty(t))
                return null;
            if (t.Length > maxLength)
                throw new UserMessageException(InfrastructureMessages.Get("BaseConfigurationInvalid"));
            return t;
        }

        private static string? Email(string? valore, int maxLength)
        {
            var t = Testo(valore, maxLength);
            if (t != null && !(MailAddress.TryCreate(t, out var indirizzo) && indirizzo.Address == t))
                throw new UserMessageException(InfrastructureMessages.Get("BaseConfigurationInvalid"));
            return t;
        }

        private async Task<BaseConfigurationModel> ConfigurationAsync()
        {
            var model = _mapper.Map<BaseConfigurationModel>(await _baseConfigurationRepository.GetAsync() ?? new BaseConfigurationEntity());
            // disco misurato ora (sola lettura): se non si riesce a misurare resta vuoto
            model.DiskUsedPercent = _diskSpaceMonitor.Worst() is { } volume ? (int)Math.Round(volume.UsedPercent) : null;
            return model;
        }

        private async Task SoloSuperUser()
        {
            if (!await _authorizer.IsSuperUserAsync())
                throw new UserMessageException(InfrastructureMessages.Get("BaseConfigurationNotAllowed"));
        }
    }

    public interface IBaseConfigurationService : IServiceBase
    {
        Task<GenericResult<BaseConfigurationGetOutModel>> BaseConfigurationGet(GenericRequest<BaseConfigurationGetInModel> model, Boolean isSubProcess);
        Task<GenericResult<BaseConfigurationPutOutModel>> BaseConfigurationPut(GenericRequest<BaseConfigurationPutInModel> model, Boolean isSubProcess);
        Task<GenericResult<PlansModeGetOutModel>> PlansModeGet(GenericRequest<PlansModeGetInModel> model, Boolean isSubProcess);
        Task<GenericResult<SignupStatusGetOutModel>> SignupStatusGet(GenericRequest<SignupStatusGetInModel> model, Boolean isSubProcess);
        Task<GenericResult<PublicInfoGetOutModel>> PublicInfoGet(GenericRequest<PublicInfoGetInModel> model, Boolean isSubProcess);
    }
}
