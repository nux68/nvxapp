import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { GenericRequest } from '../../ModelsBase/generic-request';
import { GenericResult } from '../../ModelsBase/generic-result';
import {
  MonitoringAccessInModel, MonitoringAccessOutModel, MonitoringAssistantInModel, MonitoringAssistantOutModel,
  MonitoringAuditInModel, MonitoringAuditOutModel, MonitoringFiltersInModel, MonitoringFiltersOutModel,
  MonitoringPerformanceInModel, MonitoringPerformanceOutModel, MonitoringSummaryInModel, MonitoringSummaryOutModel,
  MonitoringSystemInModel, MonitoringSystemOutModel, MonitoringUsageInModel, MonitoringUsageOutModel
} from './Models/monitoring-model';

// Monitoraggio dell'utilizzo (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_MONITORAGGIO.md): viste per SuperUser,
// PowerAdmin e Admin. L'invio degli eventi (MonitoringTrack) lo fa MonitorTrackerService con fetch, fuori dall'interceptor.
@Injectable({
  providedIn: 'root'
})
export class MonitoringService {

  private readonly base = environment.remoteData.apiUri + 'Monitoring/';

  constructor(private http: HttpClient) { }

  MonitoringFilters(model: GenericRequest<MonitoringFiltersInModel>): Observable<GenericResult<MonitoringFiltersOutModel>> {
    return this.http.post<GenericResult<MonitoringFiltersOutModel>>(this.base + 'MonitoringFilters', model);
  }

  MonitoringSummary(model: GenericRequest<MonitoringSummaryInModel>): Observable<GenericResult<MonitoringSummaryOutModel>> {
    return this.http.post<GenericResult<MonitoringSummaryOutModel>>(this.base + 'MonitoringSummary', model);
  }

  MonitoringUsage(model: GenericRequest<MonitoringUsageInModel>): Observable<GenericResult<MonitoringUsageOutModel>> {
    return this.http.post<GenericResult<MonitoringUsageOutModel>>(this.base + 'MonitoringUsage', model);
  }

  MonitoringAccess(model: GenericRequest<MonitoringAccessInModel>): Observable<GenericResult<MonitoringAccessOutModel>> {
    return this.http.post<GenericResult<MonitoringAccessOutModel>>(this.base + 'MonitoringAccess', model);
  }

  MonitoringAssistant(model: GenericRequest<MonitoringAssistantInModel>): Observable<GenericResult<MonitoringAssistantOutModel>> {
    return this.http.post<GenericResult<MonitoringAssistantOutModel>>(this.base + 'MonitoringAssistant', model);
  }

  MonitoringPerformance(model: GenericRequest<MonitoringPerformanceInModel>): Observable<GenericResult<MonitoringPerformanceOutModel>> {
    return this.http.post<GenericResult<MonitoringPerformanceOutModel>>(this.base + 'MonitoringPerformance', model);
  }

  MonitoringSystem(model: GenericRequest<MonitoringSystemInModel>): Observable<GenericResult<MonitoringSystemOutModel>> {
    return this.http.post<GenericResult<MonitoringSystemOutModel>>(this.base + 'MonitoringSystem', model);
  }

  MonitoringAudit(model: GenericRequest<MonitoringAuditInModel>): Observable<GenericResult<MonitoringAuditOutModel>> {
    return this.http.post<GenericResult<MonitoringAuditOutModel>>(this.base + 'MonitoringAudit', model);
  }
}
