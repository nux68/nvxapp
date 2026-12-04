import { ModelResult } from '../../../ModelsBase/model-result';

// Monitoraggio dell'utilizzo (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_MONITORAGGIO.md)

/** periodo (date incluse), centro / studio / azienda, applicativo; vuoti = tutto */
export class MonitoringFilterModel {
  public from: string | null = null;
  public to: string | null = null;
  public idDealer: number | null = null;
  public idFinancialAdvisor: number | null = null;
  public idCompany: number | null = null;
  public application: number | null = null;
}

export class MonitoringLookupItem {
  public id!: number;
  public name!: string;
  public idParent: number | null = null;
}

export class MonitoringFiltersInModel { }

export class MonitoringFiltersOutModel extends ModelResult {
  public dealers: MonitoringLookupItem[] = [];
  public financialAdvisors: MonitoringLookupItem[] = [];
  public companies: MonitoringLookupItem[] = [];
  public applications: number[] = [];
}

export class MonitoringCount {
  public key!: string;
  public label: string | null = null;
  public value = 0;
  public value2 = 0;
  public percent: number | null = null;
}

export class MonitoringKpi {
  public key!: string;
  public value = 0;
  public previous = 0;
}

export class MonitoringDay {
  public day!: string;
  public users = 0;
  public events = 0;
  public logins = 0;
}

export class MonitoringCompanyRow {
  public idCompany!: number;
  public company!: string;
  public financialAdvisor: string | null = null;
  public dealer: string | null = null;
  public users = 0;
  public events = 0;
  public logins = 0;
  public lastActivity: string | null = null;
  public daysInactive: number | null = null;
  public activeApplications: number[] = [];
  public usedApplications: number[] = [];
  public online = 0;
}

export class MonitoringFilterInModel {
  public filter: MonitoringFilterModel = new MonitoringFilterModel();
}

export class MonitoringSummaryInModel extends MonitoringFilterInModel { }

export class MonitoringSummaryOutModel extends ModelResult {
  public from!: string;
  public to!: string;
  public kpi: MonitoringKpi[] = [];
  public trend: MonitoringDay[] = [];
  public topCompanies: MonitoringCompanyRow[] = [];
  public inactiveCompanies: MonitoringCompanyRow[] = [];
  public applications: MonitoringCount[] = [];
  public onlineNow = 0;
}

export class MonitoringUnusedLicense {
  public idCompany!: number;
  public company!: string;
  public application!: number;
  public activationDate: string | null = null;
}

export class MonitoringUsageInModel extends MonitoringFilterInModel { }

export class MonitoringUsageOutModel extends ModelResult {
  public applications: MonitoringCount[] = [];
  public pages: MonitoringCount[] = [];
  public functions: MonitoringCount[] = [];
  public devices: MonitoringCount[] = [];
  public channels: MonitoringCount[] = [];
  public roles: MonitoringCount[] = [];
  public hours: MonitoringCount[] = [];
  public weekdays: MonitoringCount[] = [];
  public companies: MonitoringCompanyRow[] = [];
  public unusedLicenses: MonitoringUnusedLicense[] = [];
  public aiUsage: MonitoringAiUsage = new MonitoringAiUsage();
}

export class MonitoringAiModelRow {
  public provider!: string;
  public model!: string;
  /** 0 = chat, 1 = riconoscimento immagini (visione) */
  public kind!: number;
  public calls!: number;
  public errors!: number;
  public tokenIn!: number;
  public tokenOut!: number;
  public tokenTotal!: number;
}

export class MonitoringAiCompanyRow {
  /** null = chiamate di sistema (job senza azienda) */
  public idCompany?: number | null;
  public company?: string | null;
  public chatCalls!: number;
  public visionCalls!: number;
  public errors!: number;
  public tokenIn!: number;
  public tokenOut!: number;
  public tokenTotal!: number;
}

export class MonitoringAiUsage {
  public models: MonitoringAiModelRow[] = [];
  public companies: MonitoringAiCompanyRow[] = [];
}

export class MonitoringAccessRow {
  public id!: number;
  public data!: string;
  public type!: number;
  public userName: string | null = null;
  public userNameLogin: string | null = null;
  public company: string | null = null;
  public reason: string | null = null;
  public ip: string | null = null;
  public device = 0;
  public browser: string | null = null;
  public channel: string | null = null;
}

export class MonitoringNeverLogged {
  public userName!: string;
  public company: string | null = null;
  public creationDate: string | null = null;
}

export class MonitoringAccessInModel extends MonitoringFilterInModel {
  public type: number | null = null;
}

export class MonitoringAccessOutModel extends ModelResult {
  public kpi: MonitoringKpi[] = [];
  public events: MonitoringAccessRow[] = [];
  public truncated = false;
  public failedByUser: MonitoringCount[] = [];
  public failedByIp: MonitoringCount[] = [];
  public neverLogged: MonitoringNeverLogged[] = [];
  public devices: MonitoringCount[] = [];
}

export class MonitoringPhrase {
  public data!: string;
  public company: string | null = null;
  public page: string | null = null;
  public phrase: string | null = null;
  public channel: string | null = null;
}

export class MonitoringAssistantInModel extends MonitoringFilterInModel { }

export class MonitoringAssistantOutModel extends ModelResult {
  public kpi: MonitoringKpi[] = [];
  public intents: MonitoringCount[] = [];
  public companies: MonitoringCount[] = [];
  public channels: MonitoringCount[] = [];
  public phrases: MonitoringPhrase[] = [];
  public mcpTools: MonitoringCount[] = [];
  public quotaByCompany: MonitoringCount[] = [];
}

export class MonitoringEndpointRow {
  public endpoint!: string;
  public calls = 0;
  public errors4xx = 0;
  public errors5xx = 0;
  public slow = 0;
  public avgMs = 0;
  public maxMs = 0;
}

export class MonitoringErrorRow {
  public id!: number;
  public source = 0;
  public signature!: string;
  public message: string | null = null;
  public page: string | null = null;
  public firstSeen!: string;
  public lastSeen!: string;
  public count = 0;
  public lastGuid: string | null = null;
  public company: string | null = null;
  public version: string | null = null;
}

export class MonitoringPerformanceInModel extends MonitoringFilterInModel { }

export class MonitoringPerformanceOutModel extends ModelResult {
  public kpi: MonitoringKpi[] = [];
  public endpoints: MonitoringEndpointRow[] = [];
  public errors: MonitoringErrorRow[] = [];
  public trend: MonitoringDay[] = [];
}

export class MonitoringJobRow {
  public job!: string;
  public lastStart: string | null = null;
  public lastEnd: string | null = null;
  public lastSuccess: boolean | null = null;
  public lastItems: number | null = null;
  public lastError: string | null = null;
  public runs = 0;
  public failures = 0;
}

export class MonitoringSystemInModel { }

export class MonitoringSystemOutModel extends ModelResult {
  public databaseOk = false;
  public databaseMs = 0;
  public version: string | null = null;
  public environment: string | null = null;
  public startedAt!: string;
  public now!: string;
  public queuePending = 0;
  public queueDropped = 0;
  public onlineUsers = 0;
  public onlineByCompany: MonitoringCount[] = [];
  public diskFreeMb: number | null = null;
  public diskTotalMb: number | null = null;
  public memoryMb = 0;
  public jobs: MonitoringJobRow[] = [];
  public tables: MonitoringCount[] = [];
  public settings: MonitoringCount[] = [];
}

export class MonitoringAuditRow {
  public key!: string;
  public data!: string;
  public operation!: string;
  public userNameLogin: string | null = null;
  public userName: string | null = null;
  public company: string | null = null;
  public objectType: string | null = null;
  public objectId: string | null = null;
  public summary: string | null = null;
}

export class MonitoringAuditInModel extends MonitoringFilterInModel { }

export class MonitoringAuditOutModel extends ModelResult {
  public events: MonitoringAuditRow[] = [];
  public truncated = false;
  public operations: MonitoringCount[] = [];
}

export class MonitoringTrackEvent {
  public type!: 'page' | 'logout' | 'error';
  public at!: string;
  public route: string | null = null;
  public application: number | null = null;
  public message: string | null = null;
  public signature: string | null = null;
}

export class MonitoringTrackInModel {
  public events: MonitoringTrackEvent[] = [];
  public display: string | null = null;
  public version: string | null = null;
}
