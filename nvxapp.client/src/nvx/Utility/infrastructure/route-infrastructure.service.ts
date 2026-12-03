import { Injectable } from '@angular/core';
import { Routes } from '@angular/router';
import { RoleGuard4Admin } from '../../pages/RoleGuard/infrastructure/role-guard-4-admin';
import { RoleGuard4CompanyAdmin } from '../../pages/RoleGuard/infrastructure/role-guard-4-company-admin';
import { RoleGuard4CompanyEdit } from '../../pages/RoleGuard/infrastructure/role-guard-4-company-edit';
import { RoleGuard4CompanyList } from '../../pages/RoleGuard/infrastructure/role-guard-4-company-list';
import { RoleGuard4CompanyPowerAdmin } from '../../pages/RoleGuard/infrastructure/role-guard-4-company-power-admin';
import { RoleGuard4CompanyUser } from '../../pages/RoleGuard/infrastructure/role-guard-4-company-user';
import { RoleGuard4DealerAdmin } from '../../pages/RoleGuard/infrastructure/role-guard-4-dealer-admin';
import { RoleGuard4DealerEdit } from '../../pages/RoleGuard/infrastructure/role-guard-4-dealer-edit';
import { RoleGuard4DealerList } from '../../pages/RoleGuard/infrastructure/role-guard-4-dealer-list';
import { RoleGuard4DealerPowerAdmin } from '../../pages/RoleGuard/infrastructure/role-guard-4-dealer-power-admin';
import { RoleGuard4FinancialAdvisorAdmin } from '../../pages/RoleGuard/infrastructure/role-guard-4-financial-advisor-admin';
import { RoleGuard4FinancialAdvisorEdit } from '../../pages/RoleGuard/infrastructure/role-guard-4-financial-advisor-edit';
import { RoleGuard4FinancialAdvisorList } from '../../pages/RoleGuard/infrastructure/role-guard-4-financial-advisor-list';
import { RoleGuard4FinancialAdvisorPowerAdmin } from '../../pages/RoleGuard/infrastructure/role-guard-4-financial-advisor-power-admin';
import { RoleGuard4SuperUser } from '../../pages/RoleGuard/infrastructure/role-guard-4-super-user';
import { RoleGuard4User } from '../../pages/RoleGuard/infrastructure/role-guard-4-user';
import { RoleGuard4UserCompanyList } from '../../pages/RoleGuard/infrastructure/role-guard-4-user-company-list';
import { RoleGuard4UserImpersonate } from '../../pages/RoleGuard/infrastructure/role-guard-4-user-impersonate';
import { authenticatedGuard, paginaIngresso } from '../../pages/RoleGuard/infrastructure/showcase-guard';
import { offlineWorkGuard } from '../../pages/RoleGuard/infrastructure/offline-guard';

@Injectable({
  providedIn: 'root'
})
export class RouteInfrastructureService {

  constructor() { }

  public getRoutes(): Routes {
    return [
      // ingresso nel sito: al login se su questo browser e' gia' stato fatto un login, altrimenti alla home
      { path: '', redirectTo: paginaIngresso, pathMatch: 'full' },
      // 'home' e le altre pagine pubbliche sono dello showcase (ShowcaseService); dopo il login si parte dalla dashboard
      { path: 'dashboard', loadChildren: () => import('../../pages/infrastructure/dashboard-page/dashboard-page.module').then(m => m.DashboardPageModule), canActivate: [authenticatedGuard] },
      // pagine legali e informative pubbliche (privacy, cookie, condizioni, DPA, sub-responsabili, AI, ...): visibili con e senza login
      // (non sono dello showcase: niente guardia che porta alla dashboard). Elenco e versioni: legal-documents.ts
      { path: 'legal', loadChildren: () => import('../../pages/infrastructure/legal-page/legal-page.module').then(m => m.LegalPageModule) },
      { path: 'legal/:page', loadChildren: () => import('../../pages/infrastructure/legal-page/legal-page.module').then(m => m.LegalPageModule) },
      // accettazione dei documenti legali al primo accesso (BETA64, BETA65): vi porta legalAcceptanceGuard
      { path: 'legalaccept', loadChildren: () => import('../../pages/infrastructure/legal-accept-page/legal-accept-page.module').then(m => m.LegalAcceptPageModule), canActivate: [authenticatedGuard] },
      { path: 'login', loadChildren: () => import('../../pages/infrastructure/login-page/login-page.module').then(m => m.LoginPageModule) },
      { path: 'logout', loadChildren: () => import('../../pages/infrastructure/logout-page/logout-page.module').then(m => m.LogoutPageModule) },
      { path: 'userimpersonate', loadChildren: () => import('../../pages/infrastructure/user-impersonate-page/user-impersonate-page.module').then(m => m.UserImpersonatePageModule), canActivate: [RoleGuard4UserImpersonate] },
      // personalizzazione della dashboard dei ruoli senza azienda (SuperUser, Admin, centri, studi): pagina dedicata
      { path: 'dashboardconfig', loadChildren: () => import('../../pages/infrastructure/dashboard-config-page/dashboard-config-page.module').then(m => m.DashboardConfigPageModule), canActivate: [authenticatedGuard] },
      { path: 'user', loadChildren: () => import('../../pages/infrastructure/user-page/user-page.module').then(m => m.UserPageModule), canActivate: [RoleGuard4User] },


      // monitoraggio dell'utilizzo (ANALISI_INFRASTRUCTURE_MONITORAGGIO.md): SuperUser, PowerAdmin e Admin; la scheda e' nella rotta
      { path: 'monitoring', redirectTo: 'monitoring/summary', pathMatch: 'full' },
      { path: 'monitoring/:scheda', loadChildren: () => import('../../pages/infrastructure/monitoring-page/monitoring-page.module').then(m => m.MonitoringPageModule), canActivate: [RoleGuard4Admin] },
      { path: 'superuser', loadChildren: () => import('../../pages/infrastructure/super-user-page/super-user-page.module').then(m => m.SuperUserPageModule), canActivate: [RoleGuard4SuperUser] },
      { path: 'companymove', loadChildren: () => import('../../pages/infrastructure/company-move-page/company-move-page.module').then(m => m.CompanyMovePageModule), canActivate: [RoleGuard4SuperUser] },
      { path: 'licenseforcing', loadChildren: () => import('../../pages/infrastructure/license-forcing-page/license-forcing-page.module').then(m => m.LicenseForcingPageModule), canActivate: [RoleGuard4SuperUser] },
      { path: 'poweradmin', loadChildren: () => import('../../pages/infrastructure/power-admin-page/power-admin-page.module').then(m => m.PowerAdminPageModule), canActivate: [RoleGuard4Admin] },
      { path: 'admin', loadChildren: () => import('../../pages/infrastructure/admin-page/admin-page.module').then(m => m.AdminPageModule), canActivate: [RoleGuard4Admin] },

      { path: 'companypoweradmin', loadChildren: () => import('../../pages/infrastructure/company-power-admin-page/company-power-admin-page.module').then(m => m.CompanyPowerAdminPageModule), canActivate: [RoleGuard4CompanyPowerAdmin] },
      // manuali utente in PDF (codice del manuale nell'url: /usermanual/infrastructure, /usermanual/crm...)
      { path: 'usermanual/:code', loadChildren: () => import('../../pages/infrastructure/user-manual-page/user-manual-page.module').then(m => m.UserManualPageModule), canActivate: [authenticatedGuard] },
      // anagrafiche comuni (schema Common): clienti
      { path: 'customerlist', loadChildren: () => import('../../pages/infrastructure/customer-list-page/customer-list-page.module').then(m => m.CustomerListPageModule), canActivate: [RoleGuard4CompanyPowerAdmin] },
      { path: 'customeredit', loadChildren: () => import('../../pages/infrastructure/customer-edit-page/customer-edit-page.module').then(m => m.CustomerEditPageModule), canActivate: [RoleGuard4CompanyPowerAdmin] },
      { path: 'companymenurestriction', loadChildren: () => import('../../pages/infrastructure/company-menu-restriction-page/company-menu-restriction-page.module').then(m => m.CompanyMenuRestrictionPageModule), canActivate: [RoleGuard4CompanyPowerAdmin] },
      { path: 'companyadmin', loadChildren: () => import('../../pages/infrastructure/company-admin-page/company-admin-page.module').then(m => m.CompanyAdminPageModule), canActivate: [RoleGuard4CompanyAdmin] },
      { path: 'companylist', loadChildren: () => import('../../pages/infrastructure/company-list-page/company-list-page.module').then(m => m.CompanyListPageModule), canActivate: [RoleGuard4CompanyList] },
      { path: 'companyedit', loadChildren: () => import('../../pages/infrastructure/company-edit-page/company-edit-page.module').then(m => m.CompanyEditPageModule), canActivate: [RoleGuard4CompanyEdit] },
      { path: 'companywizard', loadChildren: () => import('../../pages/infrastructure/company-wizard-page-component/company-wizard-page-component.module').then(m => m.CompanyWizardPageComponentModule), canActivate: [RoleGuard4CompanyList] },

      

      { path: 'dealerpoweradmin', loadChildren: () => import('../../pages/infrastructure/dealer-power-admin-page/dealer-power-admin-page.module').then(m => m.DealerPowerAdminPageModule), canActivate: [RoleGuard4DealerPowerAdmin] },
      { path: 'dealeradmin', loadChildren: () => import('../../pages/infrastructure/dealer-admin-page/dealer-admin-page.module').then(m => m.DealerAdminPageModule), canActivate: [RoleGuard4DealerAdmin] },
      { path: 'dealerlist', loadChildren: () => import('../../pages/infrastructure/dealer-list-page/dealer-list-page.module').then(m => m.DealerListPageModule), canActivate: [RoleGuard4DealerList] },
      { path: 'dealeredit', loadChildren: () => import('../../pages/infrastructure/dealer-edit-page/dealer-edit-page.module').then(m => m.DealerEditPageModule), canActivate: [RoleGuard4DealerEdit] },

      { path: 'financialadvisorpoweradmin', loadChildren: () => import('../../pages/infrastructure/financial-advisor-power-admin-page/financial-advisor-power-admin-page.module').then(m => m.FinancialAdvisorPowerAdminPageModule), canActivate: [RoleGuard4FinancialAdvisorPowerAdmin] },
      { path: 'financialadvisoradmin', loadChildren: () => import('../../pages/infrastructure/financial-advisor-admin-page/financial-advisor-admin-page.module').then(m => m.FinancialAdvisorAdminPageModule), canActivate: [RoleGuard4FinancialAdvisorAdmin] },
      { path: 'financialadvisorlist', loadChildren: () => import('../../pages/infrastructure/financial-advisor-list-page/financial-advisor-list-page.module').then(m => m.FinancialAdvisorListPageModule), canActivate: [RoleGuard4FinancialAdvisorList] },
      { path: 'financialadvisoredit', loadChildren: () => import('../../pages/infrastructure/financial-advisor-edit-page/financial-advisor-edit-page.module').then(m => m.FinancialAdvisorEditPageModule), canActivate: [RoleGuard4FinancialAdvisorEdit] },

      { path: 'userlist', loadChildren: () => import('../../pages/infrastructure/user-list-page/user-list-page.module').then(m => m.UserListPageModule), canActivate: [RoleGuard4Admin] },
      { path: 'useredit', loadChildren: () => import('../../pages/infrastructure/user-edit-page/user-edit-page.module').then(m => m.UserEditPageModule), canActivate: [RoleGuard4Admin] },
      { path: 'userdealerlist', loadChildren: () => import('../../pages/infrastructure/user-dealer-list-page/user-dealer-list-page.module').then(m => m.UserDealerListPageModule), canActivate: [RoleGuard4DealerAdmin] },
      { path: 'userdealeredit', loadChildren: () => import('../../pages/infrastructure/user-dealer-edit-page/user-dealer-edit-page.module').then(m => m.UserDealerEditPageModule), canActivate: [RoleGuard4DealerAdmin] },

      { path: 'userfinancialadvisorlist', loadChildren: () => import('../../pages/infrastructure/user-financial-advisor-list-page/user-financial-advisor-list-page.module').then(m => m.UserFinancialAdvisorListPageModule), canActivate: [RoleGuard4FinancialAdvisorAdmin] },
      { path: 'userfinancialadvisoredit', loadChildren: () => import('../../pages/infrastructure/user-financial-advisor-edit-page/user-financial-advisor-edit-page.module').then(m => m.UserFinancialAdvisorEditPageModule), canActivate: [RoleGuard4FinancialAdvisorAdmin] },

      { path: 'usercompanylist', loadChildren: () => import('../../pages/infrastructure/user-company-list-page/user-company-list-page.module').then(m => m.UserCompanyListPageModule), canActivate: [RoleGuard4UserCompanyList] },
      { path: 'usercompanyedit', loadChildren: () => import('../../pages/infrastructure/user-company-edit-page/user-company-edit-page.module').then(m => m.UserCompanyEditPageModule), canActivate: [RoleGuard4UserCompanyList] },
      { path: 'usercompanywizard', loadChildren: () => import('../../pages/infrastructure/user-company-wizard-page/user-company-wizard-page.module').then(m => m.UserCompanyWizardPageModule), canActivate: [RoleGuard4UserCompanyList] },

      // ticket di assistenza: per tutti gli utenti collegati (visibilita' e permessi li decide il server)
      { path: 'ticketlist', loadChildren: () => import('../../pages/infrastructure/ticket-list-page/ticket-list-page.module').then(m => m.TicketListPageModule), canActivate: [authenticatedGuard] },
      { path: 'ticketnew', loadChildren: () => import('../../pages/infrastructure/ticket-new-page/ticket-new-page.module').then(m => m.TicketNewPageModule), canActivate: [authenticatedGuard] },
      { path: 'ticketdetail', loadChildren: () => import('../../pages/infrastructure/ticket-detail-page/ticket-detail-page.module').then(m => m.TicketDetailPageModule), canActivate: [authenticatedGuard] },
      { path: 'tickettypelist', loadChildren: () => import('../../pages/infrastructure/ticket-type-list-page/ticket-type-list-page.module').then(m => m.TicketTypeListPageModule), canActivate: [RoleGuard4SuperUser] },
      { path: 'tickettypeedit', loadChildren: () => import('../../pages/infrastructure/ticket-type-edit-page/ticket-type-edit-page.module').then(m => m.TicketTypeEditPageModule), canActivate: [RoleGuard4SuperUser] },
      // spazio dei documenti: pacchetti e valori predefiniti (SuperUser); spazio delle aziende (SuperUser, centro, studio: i ruoli li controlla il server)
      { path: 'storagesettings', loadChildren: () => import('../../pages/infrastructure/storage-settings-page/storage-settings-page.module').then(m => m.StorageSettingsPageModule), canActivate: [RoleGuard4SuperUser] },
      { path: 'companystoragelist', loadChildren: () => import('../../pages/infrastructure/company-storage-list-page/company-storage-list-page.module').then(m => m.CompanyStorageListPageModule), canActivate: [authenticatedGuard] },
      { path: 'companystorageedit', loadChildren: () => import('../../pages/infrastructure/company-storage-edit-page/company-storage-edit-page.module').then(m => m.CompanyStorageEditPageModule), canActivate: [authenticatedGuard] },
      // licenze (ANALISI_INFRASTRUCTURE_LICENZE.md): impostazioni (SuperUser); listini (SuperUser, centro) e licenze dell'azienda o dello studio
      // (i ruoli li controlla il server)
      { path: 'licensesettings', loadChildren: () => import('../../pages/infrastructure/license-settings-page/license-settings-page.module').then(m => m.LicenseSettingsPageModule), canActivate: [RoleGuard4SuperUser] },
      { path: 'licensecataloglist', loadChildren: () => import('../../pages/infrastructure/license-catalog-list-page/license-catalog-list-page.module').then(m => m.LicenseCatalogListPageModule), canActivate: [authenticatedGuard] },
      { path: 'licensecatalogedit', loadChildren: () => import('../../pages/infrastructure/license-catalog-edit-page/license-catalog-edit-page.module').then(m => m.LicenseCatalogEditPageModule), canActivate: [authenticatedGuard] },
      { path: 'licensemanagement', loadChildren: () => import('../../pages/infrastructure/license-management-page/license-management-page.module').then(m => m.LicenseManagementPageModule), canActivate: [authenticatedGuard] },
      // pagamenti delle licenze e ripartizione ai centri (ANALISI_INFRASTRUCTURE_PAGAMENTI_CENTRI.md): il dettaglio del centro e i dati
      // di liquidazione li vedono anche gli utenti del centro (i permessi li ricontrolla il server)
      { path: 'paymentreport', loadChildren: () => import('../../pages/infrastructure/payment-report-page/payment-report-page.module').then(m => m.PaymentReportPageModule), canActivate: [RoleGuard4SuperUser] },
      { path: 'paymentdealer', loadChildren: () => import('../../pages/infrastructure/payment-dealer-page/payment-dealer-page.module').then(m => m.PaymentDealerPageModule), canActivate: [authenticatedGuard] },
      { path: 'paymentdealerconfig', loadChildren: () => import('../../pages/infrastructure/payment-dealer-config-page/payment-dealer-config-page.module').then(m => m.PaymentDealerConfigPageModule), canActivate: [authenticatedGuard] },
      { path: 'paymentsettings', loadChildren: () => import('../../pages/infrastructure/payment-settings-page/payment-settings-page.module').then(m => m.PaymentSettingsPageModule), canActivate: [RoleGuard4SuperUser] },
      { path: 'licensesubscribe', loadChildren: () => import('../../pages/infrastructure/license-subscribe-page/license-subscribe-page.module').then(m => m.LicenseSubscribePageModule), canActivate: [authenticatedGuard] },
      // documentazione e impostazioni per le risposte AI ai ticket: livelli e permessi li decide il server
      { path: 'aidocumentlist', loadChildren: () => import('../../pages/infrastructure/ai-document-list-page/ai-document-list-page.module').then(m => m.AiDocumentListPageModule), canActivate: [authenticatedGuard] },
      { path: 'aidocumentedit', loadChildren: () => import('../../pages/infrastructure/ai-document-edit-page/ai-document-edit-page.module').then(m => m.AiDocumentEditPageModule), canActivate: [authenticatedGuard] },
      { path: 'tickettypeaisetting', loadChildren: () => import('../../pages/infrastructure/ticket-type-ai-setting-page/ticket-type-ai-setting-page.module').then(m => m.TicketTypeAiSettingPageModule), canActivate: [authenticatedGuard] },
      // servizi comuni (ANALISI_INFRASTRUCTURE_NUOVI_MODULI.md, INF-SVC): scadenzario e prese visione per chi lavora in un'azienda,
      // notifiche e preferenze per tutti gli utenti collegati (gli url /deadlines e /acknowledgements li usa il server nelle notifiche)
      { path: 'deadlines', loadChildren: () => import('../../pages/infrastructure/deadline-list-page/deadline-list-page.module').then(m => m.DeadlineListPageModule), canActivate: [RoleGuard4CompanyUser] },
      { path: 'deadlineedit', loadChildren: () => import('../../pages/infrastructure/deadline-edit-page/deadline-edit-page.module').then(m => m.DeadlineEditPageModule), canActivate: [RoleGuard4CompanyAdmin] },
      { path: 'notifications', loadChildren: () => import('../../pages/infrastructure/notification-list-page/notification-list-page.module').then(m => m.NotificationListPageModule), canActivate: [authenticatedGuard] },
      // preferenze "Chat e voce" dell'utente (aperta dal pulsante nel FAB)
      { path: 'chatpreference', loadChildren: () => import('../../pages/infrastructure/chat-preference-page/chat-preference-page.module').then(m => m.ChatPreferencePageModule), canActivate: [authenticatedGuard] },
      { path: 'notificationpreference', loadChildren: () => import('../../pages/infrastructure/notification-preference-page/notification-preference-page.module').then(m => m.NotificationPreferencePageModule), canActivate: [authenticatedGuard] },
      // richieste da approvare comuni a tutti gli applicativi (ANALISI_INFRASTRUCTURE_RICHIESTE.md): stessa pagina, l'url sceglie la vista
      { path: 'requests', loadChildren: () => import('../../pages/infrastructure/request-list-page/request-list-page.module').then(m => m.RequestListPageModule), canActivate: [RoleGuard4CompanyUser] },
      { path: 'requestsadmin', loadChildren: () => import('../../pages/infrastructure/request-list-page/request-list-page.module').then(m => m.RequestListPageModule), canActivate: [RoleGuard4CompanyAdmin] },
      { path: 'acknowledgements', loadChildren: () => import('../../pages/infrastructure/acknowledgement-list-page/acknowledgement-list-page.module').then(m => m.AcknowledgementListPageModule), canActivate: [RoleGuard4CompanyUser] },
      // calendario personale (INF-CAL.3): feed iCalendar dell'utente nell'azienda corrente
      { path: 'calendarfeed', loadChildren: () => import('../../pages/infrastructure/calendar-feed-page/calendar-feed-page.module').then(m => m.CalendarFeedPageModule), canActivate: [RoleGuard4CompanyUser] },
      // riepiloghi periodici (INF-AI.3): amministratori dell'azienda e utenti dello studio (la visibilita' la decide il server);
      // l'url /digestdetail lo usa il server nella notifica del riepilogo
      // accesso di un'AI esterna tramite MCP (ANALISI_INFRASTRUCTURE_MCP.md): token personali e registro per tutti gli utenti
      // collegati, impostazione dell'azienda solo per il CompanyPowerAdmin (i permessi li ricontrolla il server)
      { path: 'aiaccess', loadChildren: () => import('../../pages/infrastructure/mcp-token-list-page/mcp-token-list-page.module').then(m => m.McpTokenListPageModule), canActivate: [authenticatedGuard] },
      { path: 'aiaccesstoken', loadChildren: () => import('../../pages/infrastructure/mcp-token-edit-page/mcp-token-edit-page.module').then(m => m.McpTokenEditPageModule), canActivate: [authenticatedGuard] },
      { path: 'aiaccesslog', loadChildren: () => import('../../pages/infrastructure/mcp-call-log-page/mcp-call-log-page.module').then(m => m.McpCallLogPageModule), canActivate: [authenticatedGuard] },
      { path: 'aiaccesssetting', loadChildren: () => import('../../pages/infrastructure/mcp-company-setting-page/mcp-company-setting-page.module').then(m => m.McpCompanySettingPageModule), canActivate: [RoleGuard4CompanyPowerAdmin] },
      // lavoro senza rete (ANALISI_INFRASTRUCTURE_OFFLINE.md): la pagina si usa SENZA login con l'identita' offline del dispositivo;
      // "I miei dispositivi" per gli utenti collegati, impostazione dell'azienda solo per il CompanyPowerAdmin (i permessi li ricontrolla il server)
      { path: 'offlinework', loadChildren: () => import('../../pages/infrastructure/offline-work-page/offline-work-page.module').then(m => m.OfflineWorkPageModule), canActivate: [offlineWorkGuard] },
      { path: 'offlinedevices', loadChildren: () => import('../../pages/infrastructure/offline-device-list-page/offline-device-list-page.module').then(m => m.OfflineDeviceListPageModule), canActivate: [authenticatedGuard] },
      { path: 'offlinesetting', loadChildren: () => import('../../pages/infrastructure/offline-company-setting-page/offline-company-setting-page.module').then(m => m.OfflineCompanySettingPageModule), canActivate: [RoleGuard4CompanyPowerAdmin] },
      { path: 'digests', loadChildren: () => import('../../pages/infrastructure/digest-list-page/digest-list-page.module').then(m => m.DigestListPageModule), canActivate: [authenticatedGuard] },
      { path: 'digestdetail', loadChildren: () => import('../../pages/infrastructure/digest-detail-page/digest-detail-page.module').then(m => m.DigestDetailPageModule), canActivate: [authenticatedGuard] },


    ];
  }

}
