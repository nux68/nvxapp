using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Legal;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Legal.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;

namespace nvxapp.server.Controllers.Infrastructure
{
    // Accettazioni dei documenti legali (BETA64, BETA65): LegalVersionsGet e' anonimo (registrazione e pagine legali) e restituisce
    // solo le versioni correnti; LegalAcceptPut richiede il login e salva l'accettazione dell'utente collegato.
    [ApiController]
    [Route("api/[controller]")]
    public class LegalAcceptanceController : NvxControllerBase
    {
        private readonly ILegalAcceptanceService _service;

        public LegalAcceptanceController(IHttpContextAccessor httpContextAccessor, ILegalAcceptanceService service) : base(httpContextAccessor)
        {
            _service = service;
        }

        [AllowAnonymous, HttpPost, Route("LegalVersionsGet")]
        public async Task<GenericResult<LegalVersionsGetOutModel>> LegalVersionsGet(GenericRequest<LegalVersionsGetInModel> inModel)
            => await _service.LegalVersionsGet(inModel, false);

        [Authorize, HttpPost, Route("LegalAcceptPut")]
        public async Task<GenericResult<LegalAcceptPutOutModel>> LegalAcceptPut(GenericRequest<LegalAcceptPutInModel> inModel)
            => await _service.LegalAcceptPut(inModel, false);
    }
}
