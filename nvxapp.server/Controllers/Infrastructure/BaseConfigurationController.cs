using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using nvxapp.server.service.ClientServer_Service.Infrastructure.BaseConfiguration;
using nvxapp.server.service.ClientServer_Service.Infrastructure.BaseConfiguration.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;

namespace nvxapp.server.Controllers.Infrastructure
{
    // Configurazione di base dell'installazione: lettura e modifica solo SuperUser (controllo nel servizio);
    // PlansModeGet e' anonimo (vetrina e registrazione) e restituisce solo la modalita' piani;
    // SignupStatusGet e' anonimo (registrazione) e restituisce solo se le iscrizioni sono chiuse;
    // PublicInfoGet e' anonimo (pagine legali) e restituisce solo i dati pubblici del promotore.
    [ApiController]
    [Route("api/[controller]")]
    public class BaseConfigurationController : NvxControllerBase
    {
        private readonly IBaseConfigurationService _service;

        public BaseConfigurationController(IHttpContextAccessor httpContextAccessor, IBaseConfigurationService service) : base(httpContextAccessor)
        {
            _service = service;
        }

        [Authorize, HttpPost, Route("BaseConfigurationGet")]
        public async Task<GenericResult<BaseConfigurationGetOutModel>> BaseConfigurationGet(GenericRequest<BaseConfigurationGetInModel> inModel)
            => await _service.BaseConfigurationGet(inModel, false);

        [Authorize, HttpPost, Route("BaseConfigurationPut")]
        public async Task<GenericResult<BaseConfigurationPutOutModel>> BaseConfigurationPut(GenericRequest<BaseConfigurationPutInModel> inModel)
            => await _service.BaseConfigurationPut(inModel, false);

        [AllowAnonymous, HttpPost, Route("PlansModeGet")]
        public async Task<GenericResult<PlansModeGetOutModel>> PlansModeGet(GenericRequest<PlansModeGetInModel> inModel)
            => await _service.PlansModeGet(inModel, false);

        [AllowAnonymous, HttpPost, Route("SignupStatusGet")]
        public async Task<GenericResult<SignupStatusGetOutModel>> SignupStatusGet(GenericRequest<SignupStatusGetInModel> inModel)
            => await _service.SignupStatusGet(inModel, false);

        [AllowAnonymous, HttpPost, Route("PublicInfoGet")]
        public async Task<GenericResult<PublicInfoGetOutModel>> PublicInfoGet(GenericRequest<PublicInfoGetInModel> inModel)
            => await _service.PublicInfoGet(inModel, false);
    }
}
