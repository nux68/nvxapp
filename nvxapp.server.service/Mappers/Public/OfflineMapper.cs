using AutoMapper;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Offline.Models;

namespace nvxapp.server.service.Mappers.Public
{
    /*
     Lavoro senza rete (ANALISI_INFRASTRUCTURE_OFFLINE.md). Della credenziale arrivano al client solo i dati descrittivi
     (mai l'impronta); nome dell'utente e stato li completa il servizio.
    */
    public class OfflineMapper : Profile
    {
        public OfflineMapper()
        {
            CreateMap<OfflineDevice, OfflineDeviceModel>()
                .ForMember(x => x.UserName, o => o.Ignore())
                .ForMember(x => x.State, o => o.Ignore());

            CreateMap<OfflineCompanySetting, OfflineCompanySettingModel>();
        }
    }
}
