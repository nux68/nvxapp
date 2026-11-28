using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_NotaSpesaOfflineService;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_NotaSpesaOfflineService.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.Utility;

namespace nvxapp.server.Controllers.GestionePresenze
{
    // Note spese compilate senza rete (ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OFFLINE.md): invio con la credenziale del dispositivo
    [ApiController]
    [Route("api/[controller]")]
    public class Dip_GG_NotaSpesaOfflineController : NvxControllerBase
    {
        private readonly IDip_GG_NotaSpesaOfflineService _service;
        public Dip_GG_NotaSpesaOfflineController(IHttpContextAccessor httpContextAccessor, IDip_GG_NotaSpesaOfflineService service) : base(httpContextAccessor) { _service = service; }

        // solo con la credenziale del dispositivo (X-Offline-Credential), non con il login
        [OfflineDeviceOnly, HttpPost, Route("Invia")]
        public async Task<GenericResult<Dip_GG_NotaSpesaOffline_InviaOutModel>> Invia(GenericRequest<Dip_GG_NotaSpesaOffline_InviaInModel> inModel) => await _service.Invia(inModel, false);

        // stesso invio, con il login: quando il dispositivo ha la sessione e la rete torna, si invia da qui (stesso anti-doppione)
        [Authorize, HttpPost, Route("InviaConSessione")]
        public async Task<GenericResult<Dip_GG_NotaSpesaOffline_InviaOutModel>> InviaConSessione(GenericRequest<Dip_GG_NotaSpesaOffline_InviaInModel> inModel) => await _service.Invia(inModel, false);
    }
}
