using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.TimbraturaEvolutaService;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.TimbraturaEvolutaService.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.Utility;

namespace nvxapp.server.Controllers.GestionePresenze
{
    // I permessi (ruoli dell'azienda) li controllano i servizi: qui solo l'autenticazione.
    [ApiController]
    [Route("api/[controller]")]
    public class TimbraturaEvolutaController : NvxControllerBase
    {
        private readonly ITimbraturaEvolutaService _service;
        public TimbraturaEvolutaController(IHttpContextAccessor httpContextAccessor, ITimbraturaEvolutaService service) : base(httpContextAccessor) { _service = service; }

        [Authorize, HttpPost, Route("Sedi")]
        public async Task<GenericResult<TimbraturaEvoluta_SediOutModel>> Sedi(GenericRequest<TimbraturaEvoluta_SediInModel> inModel) => await _service.Sedi(inModel, false);

        [Authorize, HttpPost, Route("ConfigGet")]
        public async Task<GenericResult<TimbraturaEvoluta_ConfigGetOutModel>> ConfigGet(GenericRequest<TimbraturaEvoluta_ConfigGetInModel> inModel) => await _service.ConfigGet(inModel, false);

        [Authorize, HttpPost, Route("ConfigPut")]
        public async Task<GenericResult<TimbraturaEvoluta_ConfigPutOutModel>> ConfigPut(GenericRequest<TimbraturaEvoluta_ConfigPutInModel> inModel) => await _service.ConfigPut(inModel, false);

        [Authorize, HttpPost, Route("QrCode")]
        public async Task<GenericResult<TimbraturaEvoluta_QrCodeOutModel>> QrCode(GenericRequest<TimbraturaEvoluta_QrCodeInModel> inModel) => await _service.QrCode(inModel, false);

        [Authorize, HttpPost, Route("Stamp")]
        public async Task<GenericResult<TimbraturaEvoluta_StampOutModel>> Stamp(GenericRequest<TimbraturaEvoluta_StampInModel> inModel) => await _service.Stamp(inModel, false);

        [Authorize, HttpPost, Route("KioskRegistra")]
        public async Task<GenericResult<TimbraturaEvoluta_KioskRegistraOutModel>> KioskRegistra(GenericRequest<TimbraturaEvoluta_KioskRegistraInModel> inModel) => await _service.KioskRegistra(inModel, false);

        [Authorize, HttpPost, Route("KioskAnnulla")]
        public async Task<GenericResult<TimbraturaEvoluta_KioskAnnullaOutModel>> KioskAnnulla(GenericRequest<TimbraturaEvoluta_KioskAnnullaInModel> inModel) => await _service.KioskAnnulla(inModel, false);

        [Authorize, HttpPost, Route("Opzioni")]
        public async Task<GenericResult<TimbraturaEvoluta_OpzioniOutModel>> Opzioni(GenericRequest<TimbraturaEvoluta_OpzioniInModel> inModel) => await _service.Opzioni(inModel, false);

        [Authorize, HttpPost, Route("KioskIdentifica")]
        public async Task<GenericResult<TimbraturaEvoluta_KioskIdentificaOutModel>> KioskIdentifica(GenericRequest<TimbraturaEvoluta_KioskIdentificaInModel> inModel) => await _service.KioskIdentifica(inModel, false);

        [Authorize, HttpPost, Route("KioskStamp")]
        public async Task<GenericResult<TimbraturaEvoluta_KioskStampOutModel>> KioskStamp(GenericRequest<TimbraturaEvoluta_KioskStampInModel> inModel) => await _service.KioskStamp(inModel, false);

        [Authorize, HttpPost, Route("TerminaleSblocca")]
        public async Task<GenericResult<TimbraturaEvoluta_TerminaleSbloccaOutModel>> TerminaleSblocca(GenericRequest<TimbraturaEvoluta_TerminaleSbloccaInModel> inModel) => await _service.TerminaleSblocca(inModel, false);

        [Authorize, HttpPost, Route("PinGetAll")]
        public async Task<GenericResult<TimbraturaEvoluta_PinGetAllOutModel>> PinGetAll(GenericRequest<TimbraturaEvoluta_PinGetAllInModel> inModel) => await _service.PinGetAll(inModel, false);

        [Authorize, HttpPost, Route("PinPut")]
        public async Task<GenericResult<TimbraturaEvoluta_PinPutOutModel>> PinPut(GenericRequest<TimbraturaEvoluta_PinPutInModel> inModel) => await _service.PinPut(inModel, false);

        // dati per timbrare senza rete (sessione normale: si scaricano quando c'e' la rete)
        [Authorize, HttpPost, Route("OfflineDati")]
        public async Task<GenericResult<TimbraturaEvoluta_OfflineDatiOutModel>> OfflineDati(GenericRequest<TimbraturaEvoluta_OfflineDatiInModel> inModel) => await _service.OfflineDati(inModel, false);

        // invio di una timbratura fatta senza rete: solo con la credenziale del dispositivo (X-Offline-Credential), non con il login
        [OfflineDeviceOnly, HttpPost, Route("OfflineStamp")]
        public async Task<GenericResult<TimbraturaEvoluta_StampOutModel>> OfflineStamp(GenericRequest<TimbraturaEvoluta_StampInModel> inModel) => await _service.OfflineStamp(inModel, false);

        // kiosk senza rete (variante B, ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md §3.7): elenco reparto - attivita' della sede da salvare sul kiosk (sessione)
        [Authorize, HttpPost, Route("KioskOpzioniSede")]
        public async Task<GenericResult<TimbraturaEvoluta_KioskOpzioniSedeOutModel>> KioskOpzioniSede(GenericRequest<TimbraturaEvoluta_KioskOpzioniSedeInModel> inModel) => await _service.KioskOpzioniSede(inModel, false);

        // invio della coda del kiosk al ritorno della rete: solo con la credenziale del dispositivo (X-Offline-Credential) e il token del kiosk della sede
        [OfflineDeviceOnly, HttpPost, Route("KioskOfflineStamp")]
        public async Task<GenericResult<TimbraturaEvoluta_KioskOfflineStampOutModel>> KioskOfflineStamp(GenericRequest<TimbraturaEvoluta_KioskOfflineStampInModel> inModel) => await _service.KioskOfflineStamp(inModel, false);

        // stesso invio con il login (kiosk collegato quando la rete torna)
        [Authorize, HttpPost, Route("KioskOfflineStampSessione")]
        public async Task<GenericResult<TimbraturaEvoluta_KioskOfflineStampOutModel>> KioskOfflineStampSessione(GenericRequest<TimbraturaEvoluta_KioskOfflineStampInModel> inModel) => await _service.KioskOfflineStamp(inModel, false);

        [Authorize, HttpPost, Route("Info4Giorno")]
        public async Task<GenericResult<TimbraturaEvoluta_Info4GiornoOutModel>> Info4Giorno(GenericRequest<TimbraturaEvoluta_Info4GiornoInModel> inModel) => await _service.Info4Giorno(inModel, false);
    }
}
