using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using nvxapp.server.service.ClientServer_Service.Infrastructure.ChatPreference;
using nvxapp.server.service.ClientServer_Service.Infrastructure.ChatPreference.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;


namespace nvxapp.server.Controllers.Infrastructure
{
    // Preferenze "Chat e voce" dell'utente corrente (utente e azienda solo dal token)
    [ApiController]
    [Route("api/[controller]")]
    public class ChatPreferenceController : NvxControllerBase
    {
        private readonly IChatPreferenceService _service;

        public ChatPreferenceController(IHttpContextAccessor httpContextAccessor,
                                        IChatPreferenceService service) : base(httpContextAccessor)
        {
            _service = service;
        }

        [Authorize]
        [HttpPost]
        [Route("ChatPreferenceGet")]
        public async Task<GenericResult<ChatPreferenceGetOutModel>> ChatPreferenceGet(GenericRequest<ChatPreferenceGetInModel> inModel)
        {
            return await _service.ChatPreferenceGet(inModel, false);
        }

        [Authorize]
        [HttpPost]
        [Route("ChatPreferencePut")]
        public async Task<GenericResult<ChatPreferencePutOutModel>> ChatPreferencePut(GenericRequest<ChatPreferencePutInModel> inModel)
        {
            return await _service.ChatPreferencePut(inModel, false);
        }
    }
}
