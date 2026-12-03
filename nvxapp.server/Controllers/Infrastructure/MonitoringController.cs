using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Monitoring;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Monitoring.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;

namespace nvxapp.server.Controllers.Infrastructure
{
    // Monitoraggio dell'utilizzo (ANALISI_INFRASTRUCTURE_MONITORAGGIO.md): le viste sono solo per SuperUser, PowerAdmin
    // e Admin (controllo nel servizio); MonitoringTrack (pagine visitate, logout, errori del browser) per ogni utente collegato.
    [ApiController]
    [Route("api/[controller]")]
    public class MonitoringController : NvxControllerBase
    {
        private readonly IMonitoringService _service;

        public MonitoringController(IHttpContextAccessor httpContextAccessor, IMonitoringService service) : base(httpContextAccessor)
        {
            _service = service;
        }

        [Authorize, HttpPost, Route("MonitoringTrack")]
        public async Task<GenericResult<MonitoringTrackOutModel>> MonitoringTrack(GenericRequest<MonitoringTrackInModel> inModel)
            => await _service.MonitoringTrack(inModel, false);

        [Authorize, HttpPost, Route("MonitoringFilters")]
        public async Task<GenericResult<MonitoringFiltersOutModel>> MonitoringFilters(GenericRequest<MonitoringFiltersInModel> inModel)
            => await _service.MonitoringFilters(inModel, false);

        [Authorize, HttpPost, Route("MonitoringSummary")]
        public async Task<GenericResult<MonitoringSummaryOutModel>> MonitoringSummary(GenericRequest<MonitoringSummaryInModel> inModel)
            => await _service.MonitoringSummary(inModel, false);

        [Authorize, HttpPost, Route("MonitoringUsage")]
        public async Task<GenericResult<MonitoringUsageOutModel>> MonitoringUsage(GenericRequest<MonitoringUsageInModel> inModel)
            => await _service.MonitoringUsage(inModel, false);

        [Authorize, HttpPost, Route("MonitoringAccess")]
        public async Task<GenericResult<MonitoringAccessOutModel>> MonitoringAccess(GenericRequest<MonitoringAccessInModel> inModel)
            => await _service.MonitoringAccess(inModel, false);

        [Authorize, HttpPost, Route("MonitoringAssistant")]
        public async Task<GenericResult<MonitoringAssistantOutModel>> MonitoringAssistant(GenericRequest<MonitoringAssistantInModel> inModel)
            => await _service.MonitoringAssistant(inModel, false);

        [Authorize, HttpPost, Route("MonitoringPerformance")]
        public async Task<GenericResult<MonitoringPerformanceOutModel>> MonitoringPerformance(GenericRequest<MonitoringPerformanceInModel> inModel)
            => await _service.MonitoringPerformance(inModel, false);

        [Authorize, HttpPost, Route("MonitoringSystem")]
        public async Task<GenericResult<MonitoringSystemOutModel>> MonitoringSystem(GenericRequest<MonitoringSystemInModel> inModel)
            => await _service.MonitoringSystem(inModel, false);

        [Authorize, HttpPost, Route("MonitoringAudit")]
        public async Task<GenericResult<MonitoringAuditOutModel>> MonitoringAudit(GenericRequest<MonitoringAuditInModel> inModel)
            => await _service.MonitoringAudit(inModel, false);
    }
}
