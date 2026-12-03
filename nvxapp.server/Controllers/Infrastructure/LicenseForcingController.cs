using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using nvxapp.server.service.ClientServer_Service.Infrastructure.License;
using nvxapp.server.service.ClientServer_Service.Infrastructure.License.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;

namespace nvxapp.server.Controllers.Infrastructure
{
    // Forzatura del piano delle licenze (ANALISI_INFRASTRUCTURE_LICENZE.md §5.4): riservata al SuperUser (controllo nel servizio).
    [ApiController]
    [Route("api/[controller]")]
    public class LicenseForcingController : NvxControllerBase
    {
        private readonly ILicenseForcingService _service;

        public LicenseForcingController(IHttpContextAccessor httpContextAccessor, ILicenseForcingService service) : base(httpContextAccessor)
        {
            _service = service;
        }

        [Authorize, HttpPost, Route("LicenseForcingGet")]
        public async Task<GenericResult<LicenseForcingGetOutModel>> LicenseForcingGet(GenericRequest<LicenseForcingGetInModel> inModel)
            => await _service.LicenseForcingGet(inModel, false);

        [Authorize, HttpPost, Route("LicenseForcingPut")]
        public async Task<GenericResult<LicenseForcingPutOutModel>> LicenseForcingPut(GenericRequest<LicenseForcingPutInModel> inModel)
            => await _service.LicenseForcingPut(inModel, false);
    }
}
