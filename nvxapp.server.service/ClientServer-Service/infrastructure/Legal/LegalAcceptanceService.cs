using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using nvxapp.server.Base;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Localization;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Legal.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.Legal
{
    /*
     Accettazioni dei documenti legali (BETA64, BETA65), regole in LegalAcceptanceManager.
        - LegalVersionsGet: ANONIMO, solo le versioni correnti di condizioni, informativa e DPA (le decide LegalDocumentCatalog)
        - LegalAcceptPut  : l'utente collegato conferma i documenti che gli restano da accettare; vale solo per chi ha fatto il login
          (non durante l'impersonificazione: nessuno accetta a nome di un altro) e il server salva la versione corrente,
          rifiutando la richiesta se quella confermata dal client non coincide
    */
    public class LegalAcceptanceService : ServiceBase, ILegalAcceptanceService
    {
        private readonly ILegalAcceptanceManager _manager;

        public LegalAcceptanceService(IMapper mapper,
                                      UserManager<ApplicationUser> userManager,
                                      IAspNetUsersRepository aspNetUsersRepository,
                                      IOptions<JwtParameter> jwtParameter,
                                      IHttpContextAccessor httpContextAccessor,
                                      IConfiguration configuration,
                                      ILegalAcceptanceManager manager) : base(mapper, userManager, aspNetUsersRepository, jwtParameter, configuration, httpContextAccessor)
        {
            _manager = manager;
        }

        public virtual async Task<GenericResult<LegalVersionsGetOutModel>> LegalVersionsGet(GenericRequest<LegalVersionsGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await Task.CompletedTask;
                return new LegalVersionsGetOutModel
                {
                    Documents = LegalDocumentCatalog.Documents.Select(LegalAcceptanceManager.Modello).ToList()
                };
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<LegalAcceptPutOutModel>> LegalAcceptPut(GenericRequest<LegalAcceptPutInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                string userId = CurrentUserId;
                if (string.IsNullOrEmpty(userId) || !string.Equals(userId, UserIdFirstConnection, StringComparison.Ordinal))
                    throw new UserMessageException(InfrastructureMessages.Get("LegalAcceptNotAllowed"));
                var user = await _userManager.FindByIdAsync(userId) ?? throw new UserMessageException(InfrastructureMessages.Get("LegalAcceptNotAllowed"));
                var roles = await _userManager.GetRolesAsync(user);
                string? ip = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

                return new LegalAcceptPutOutModel
                {
                    Pending = await _manager.AcceptAsync(userId, roles, model.Data?.Documents ?? new List<LegalDocumentVersionModel>(), ip)
                };
            }, isSubProcess);
        }
    }

    public interface ILegalAcceptanceService : IServiceBase
    {
        Task<GenericResult<LegalVersionsGetOutModel>> LegalVersionsGet(GenericRequest<LegalVersionsGetInModel> model, Boolean isSubProcess);
        Task<GenericResult<LegalAcceptPutOutModel>> LegalAcceptPut(GenericRequest<LegalAcceptPutInModel> model, Boolean isSubProcess);
    }
}
