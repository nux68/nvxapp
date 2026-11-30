using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using nvxapp.server.data.Repositories.Tenant;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Account.Models;
using nvxapp.server.service.ClientServer_Service.Infrastructure.ChatAI;
using nvxapp.server.service.ClientServer_Service.Infrastructure.ChatAI.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;

namespace nvxapp.server.Controllers.Infrastructure
{
    // Solo utenti con login (JWT): l'utente e l'azienda sono quelli del token, mai quelli indicati dal client (AS1)
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ChatAIController : NvxControllerBase
    {
        private readonly IChatAIService _chatAIService;

        public ChatAIController(
                                IHttpContextAccessor httpContextAccessor,

                                IChatAIService chatAIService
                              ) : base(httpContextAccessor)
        {
            _chatAIService = chatAIService;
        }

        [HttpPost]
        [Route("SendMessage")]
        public async Task<GenericResult<ChatAIOutModel>> SendMessage(GenericRequest<ChatAIInModel> inModel)
        {
            var res = await _chatAIService.SendMessage(inModel, false);

            return res;
        }

    }
}
