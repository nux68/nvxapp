using AutoMapper;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.BaseConfiguration.Models;

namespace nvxapp.server.service.Mappers.Public
{
    // configurazione di base del SuperUser: PlansMode viaggia come numero (enum PlansMode)
    public class BaseConfigurationMapper : Profile
    {
        public BaseConfigurationMapper()
        {
            CreateMap<BaseConfiguration, BaseConfigurationModel>();
        }
    }
}
