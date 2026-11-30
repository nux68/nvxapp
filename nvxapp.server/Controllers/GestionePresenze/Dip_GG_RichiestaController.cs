using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_RichiestaService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_RichiestaService;



namespace nvxapp.server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class Dip_GG_RichiestaController : NvxControllerBase
    {
        private readonly IDip_GG_RichiestaService _dip_GG_RichiestaService;

        public Dip_GG_RichiestaController(
                                        IHttpContextAccessor httpContextAccessor,
                                        IDip_GG_RichiestaService dip_GG_RichiestaService
        ) : base(httpContextAccessor)
        {
            _dip_GG_RichiestaService = dip_GG_RichiestaService;
        }

        

        [Authorize]
        [HttpPost]
        [Route("GetAll4User")]
        public async Task<GenericResult<Dip_GG_Richiesta_GetAll4User_OutModel>> GetAll4User(GenericRequest<Dip_GG_Richiesta_GetAll4User_InModel> inModel)
        {
            var res = await _dip_GG_RichiestaService.GetAll4User(inModel, false);

            return res;
        }


        [Authorize]
        [HttpPost]
        [Route("GetAll4Admin")]
        public async Task<GenericResult<Dip_GG_Richiesta_GetAll4Admin_OutModel>> GetAll4Admin(GenericRequest<Dip_GG_Richiesta_GetAll4Admin_InModel> inModel)
        {
            var res = await _dip_GG_RichiestaService.GetAll4Admin(inModel, false);

            return res;
        }

        [Authorize]
        [HttpPost]
        [Route("RichiestaCount")]
        public async Task<GenericResult<Dip_GG_Richiesta_Count_OutModel>> RichiestaCount(GenericRequest<Dip_GG_Richiesta_Count_InModel> inModel)
        {
            // contatori del menu "Richieste" (da approvare e in attesa)
            return await _dip_GG_RichiestaService.RichiestaCount(inModel, false);
        }

        [Authorize]
        [HttpPost]
        [Route("Send")]
        public async Task<GenericResult<Dip_GG_Richiesta_Send_OutModel>> Send(GenericRequest<Dip_GG_Richiesta_Send_InModel> inModel)
        {
            var res = await _dip_GG_RichiestaService.Send(inModel, false);

            return res;
        }

        [Authorize]
        [HttpPost]
        [Route("NotaSpesaUpdate")]
        public async Task<GenericResult<Dip_GG_Richiesta_NotaSpesaUpdate_OutModel>> NotaSpesaUpdate(GenericRequest<Dip_GG_Richiesta_NotaSpesaUpdate_InModel> inModel)
        {
            // modifica della nota spese da parte del dipendente, finche' non e' approvata
            return await _dip_GG_RichiestaService.NotaSpesaUpdate(inModel, false);
        }

        [Authorize]
        [HttpPost]
        [Route("SetState")]
        public async Task<GenericResult<Dip_GG_Richiesta_SetState_OutModel>> SetState(GenericRequest<Dip_GG_Richiesta_SetState_InModel> inModel)
        {
            var res = await _dip_GG_RichiestaService.SetState(inModel, false);

            return res;
        }

        [Authorize]
        [HttpPost]
        [Route("AnnullaApprovata")]
        public async Task<GenericResult<Dip_GG_Richiesta_AnnullaApprovata_OutModel>> AnnullaApprovata(GenericRequest<Dip_GG_Richiesta_AnnullaApprovata_InModel> inModel)
        {
            // annullamento di una richiesta approvata dal calendario HR (revoca auto-approvata, con nota e notifica al dipendente)
            return await _dip_GG_RichiestaService.AnnullaApprovata(inModel, false);
        }

        [Authorize]
        [HttpPost]
        [Route("Dip_GG_Richiesta_Get_4Calculation")]
        public async Task<GenericResult<Dip_GG_Richiesta_Get_4Calculation_OutModel>> Dip_GG_Richiesta_Get_4Calculation(GenericRequest<Dip_GG_Richiesta_Get_4Calculation_InModel> inModel)
        {
            var res = await _dip_GG_RichiestaService.Dip_GG_Richiesta_Get_4Calculation(inModel, false);

            return res;
        }

    }



}
