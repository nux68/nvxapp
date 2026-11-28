using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Offline;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Offline.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.Utility;


namespace nvxapp.server.Controllers.Infrastructure
{
    // Lavoro senza rete (ANALISI_INFRASTRUCTURE_OFFLINE.md): API delle pagine del client (registrazione del dispositivo,
    // "I miei dispositivi", revoca dell'HR, impostazione dell'azienda) e verifica della credenziale.
    // Gli endpoint con cui i moduli ricevono i dati raccolti senza rete NON stanno qui: sono dei moduli e usano [OfflineDeviceOnly].
    [ApiController]
    [Route("api/[controller]")]
    public class OfflineAccessController : NvxControllerBase
    {
        private readonly IOfflineAccessService _service;

        public OfflineAccessController(IHttpContextAccessor httpContextAccessor,
                                       IOfflineAccessService service) : base(httpContextAccessor)
        {
            _service = service;
        }

        [Authorize]
        [HttpPost]
        [Route("OfflineDeviceRegister")]
        public async Task<GenericResult<OfflineDeviceRegisterOutModel>> OfflineDeviceRegister(GenericRequest<OfflineDeviceRegisterInModel> inModel)
        {
            return await _service.OfflineDeviceRegister(inModel, false);
        }

        [Authorize]
        [HttpPost]
        [Route("OfflineDeviceList")]
        public async Task<GenericResult<OfflineDeviceListOutModel>> OfflineDeviceList(GenericRequest<OfflineDeviceListInModel> inModel)
        {
            return await _service.OfflineDeviceList(inModel, false);
        }

        [Authorize]
        [HttpPost]
        [Route("OfflineDeviceRevoke")]
        public async Task<GenericResult<OfflineDeviceRevokeOutModel>> OfflineDeviceRevoke(GenericRequest<OfflineDeviceRevokeInModel> inModel)
        {
            return await _service.OfflineDeviceRevoke(inModel, false);
        }

        [Authorize]
        [HttpPost]
        [Route("OfflineDeviceUserList")]
        public async Task<GenericResult<OfflineDeviceUserListOutModel>> OfflineDeviceUserList(GenericRequest<OfflineDeviceUserListInModel> inModel)
        {
            return await _service.OfflineDeviceUserList(inModel, false);
        }

        [Authorize]
        [HttpPost]
        [Route("OfflineDeviceUserRevoke")]
        public async Task<GenericResult<OfflineDeviceUserRevokeOutModel>> OfflineDeviceUserRevoke(GenericRequest<OfflineDeviceUserRevokeInModel> inModel)
        {
            return await _service.OfflineDeviceUserRevoke(inModel, false);
        }

        [Authorize]
        [HttpPost]
        [Route("OfflineCompanySettingGet")]
        public async Task<GenericResult<OfflineCompanySettingGetOutModel>> OfflineCompanySettingGet(GenericRequest<OfflineCompanySettingGetInModel> inModel)
        {
            return await _service.OfflineCompanySettingGet(inModel, false);
        }

        [Authorize]
        [HttpPost]
        [Route("OfflineCompanySettingPut")]
        public async Task<GenericResult<OfflineCompanySettingPutOutModel>> OfflineCompanySettingPut(GenericRequest<OfflineCompanySettingPutInModel> inModel)
        {
            return await _service.OfflineCompanySettingPut(inModel, false);
        }

        // verifica della credenziale: accetta SOLO la credenziale offline (intestazione X-Offline-Credential), non il login.
        // Il client la usa al ritorno della rete prima di inviare la coda; e' anche l'esempio per le API di invio dei moduli.
        [OfflineDeviceOnly]
        [HttpPost]
        [Route("OfflineDevicePing")]
        public async Task<GenericResult<OfflineDevicePingOutModel>> OfflineDevicePing(GenericRequest<OfflineDevicePingInModel> inModel)
        {
            return await _service.OfflineDevicePing(inModel, false);
        }
    }
}
