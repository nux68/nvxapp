using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using nvxapp.server.Base;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Localization;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.ChatPreference.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.ChatPreference
{
    /*
     Preferenze "Chat e voce" dell'utente corrente (ANALISI_INFRASTRUCTURE_CHAT_AI_ASSISTENTE.md, piano passo passo, passo 1).
     Una sola variabile, la modalita' (nessuna / chat / chat e vocale / assistente), che decide cosa compare nel FAB.
     L'utente e' sempre quello del token (mai un id dal client). Senza riga salvata vale ChatVocale.
     Mentre si lavora come un altro utente ("lavora come") la scrittura e' rifiutata: le preferenze dell'altro non si toccano.
    */
    public class ChatPreferenceService : ServiceBase, IChatPreferenceService
    {
        private readonly IChatVocePreferenzaRepository _preferenzaRepository;

        public ChatPreferenceService(IMapper mapper,
                                     UserManager<ApplicationUser> userManager,
                                     IAspNetUsersRepository aspNetUsersRepository,
                                     IOptions<JwtParameter> jwtParameter,
                                     IHttpContextAccessor httpContextAccessor,
                                     IConfiguration configuration,

                                     IChatVocePreferenzaRepository preferenzaRepository) : base(mapper, userManager, aspNetUsersRepository, jwtParameter, configuration, httpContextAccessor)
        {
            _preferenzaRepository = preferenzaRepository;
        }

        public virtual async Task<GenericResult<ChatPreferenceGetOutModel>> ChatPreferenceGet(GenericRequest<ChatPreferenceGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () => new ChatPreferenceGetOutModel { ChatPreference = await Preferenza() }, isSubProcess);
        }

        public virtual async Task<GenericResult<ChatPreferencePutOutModel>> ChatPreferencePut(GenericRequest<ChatPreferencePutInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var io = this.CurrentUserId;
                if (string.IsNullOrEmpty(io))
                    throw new UserMessageException(InfrastructureMessages.Get("ChatPreferenceNoUser"));
                // chi ha fatto il login e lavora come un altro utente non scrive le preferenze dell'altro
                if (!string.IsNullOrEmpty(this.UserIdFirstConnection) && this.UserIdFirstConnection != io)
                    throw new UserMessageException(InfrastructureMessages.Get("ChatPreferenceImpersonating"));

                var modalita = model.Data?.ChatPreference?.Modalita ?? ModalitaChatVoce.ChatVocale;
                if (!Enum.IsDefined(modalita))
                    throw new UserMessageException(InfrastructureMessages.Get("ChatPreferenceModeInvalid"));

                var riga = await _preferenzaRepository.FindAll(x => x.IdAspNetUsers == io).FirstOrDefaultAsync();
                if (riga == null)
                    await _preferenzaRepository.CreateAsync(new ChatVocePreferenza { IdAspNetUsers = io, Modalita = modalita });
                else if (riga.Modalita != modalita)
                {
                    riga.Modalita = modalita;
                    await _preferenzaRepository.UpdateAsync(riga);
                }

                return new ChatPreferencePutOutModel { ChatPreference = await Preferenza() };
            }, isSubProcess);
        }

        // ---------------------------------------------------------------------------

        private async Task<ChatPreferenceModel> Preferenza()
        {
            var io = this.CurrentUserId;
            var riga = await _preferenzaRepository.FindAll(x => x.IdAspNetUsers == io).FirstOrDefaultAsync();
            return riga == null ? new ChatPreferenceModel() : _mapper.Map<ChatPreferenceModel>(riga);
        }
    }

    public interface IChatPreferenceService : IServiceBase
    {
        Task<GenericResult<ChatPreferenceGetOutModel>> ChatPreferenceGet(GenericRequest<ChatPreferenceGetInModel> model, Boolean isSubProcess);
        Task<GenericResult<ChatPreferencePutOutModel>> ChatPreferencePut(GenericRequest<ChatPreferencePutInModel> model, Boolean isSubProcess);
    }
}
