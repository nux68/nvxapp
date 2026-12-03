import { Injectable, Type, inject, signal } from '@angular/core';
import { MainMenuAttendanceTrackingService } from './main-menu-attendance-tracking.service';
import { MainMenuDocumentManagementService } from './main-menu-document-management.service';
import { MainMenuCrmService } from './main-menu-crm.service';
import { MainMenuHumanResourcesService } from './main-menu-human-resources.service';
import { MainMenuComplianceService } from './main-menu-compliance.service';
import { MainMenuAssetsService } from './main-menu-assets.service';
import { MainMenuInfrastructureService } from './main-menu-infrastructure.service';
import { AuthService } from './auth.service';
import { ApplicationType, LivelloLicenza } from '../../ClientServer-Service/Infrastructure/Account/Models/user-load-model';
import { DIALOG_REDEFINITION } from './dialog-redefinition';

@Injectable({
  providedIn: 'root'
})
export class MainMenuService implements iMainMenuService {

  // voci di menu che l'utente vede, con la sezione in cui compaiono (chiavi di traduzione). Le pubblica AppComponent
  // ogni volta che ricompone il menu (ruoli, applicativi, voci nascoste, licenze); la chat le manda al server cosi'
  // la navigazione a voce trova la pagina anche dal titolo della voce ("vai a tabelle" -> /crmparlist)
  // Anche come signal: la dashboard mostra i collegamenti alle voci scelte appena il menu e' composto
  public readonly VociNavigabiliSignal = signal<VoceNavigabile[]>([]);
  public get VociNavigabili(): VoceNavigabile[] {
    return this.VociNavigabiliSignal();
  }
  public set VociNavigabili(voci: VoceNavigabile[]) {
    this.VociNavigabiliSignal.set(voci);
  }

  // ridefinizioni dei dialog registrate dagli applicativi (vedi dialog-redefinition.ts)
  private readonly dialogRedefinitions = inject(DIALOG_REDEFINITION, { optional: true }) ?? [];

  constructor(private mainMenuInfrastructureService: MainMenuInfrastructureService,
              private mainMenuAttendanceTrackingService: MainMenuAttendanceTrackingService,
              private mainMenuDocumentManagementService: MainMenuDocumentManagementService,
              private mainMenuCrmService: MainMenuCrmService,
              private mainMenuHumanResourcesService: MainMenuHumanResourcesService,
              private mainMenuComplianceService: MainMenuComplianceService,
              private mainMenuAssetsService: MainMenuAssetsService,
              private authService: AuthService) { }

  // Voci di Infrastructure: sempre, salvo quelle legate ad applicativi (MainMenuItem.anyApplication, es. "Clienti")
  private forInfrastructure(items: MainMenuItem[]): MainMenuItem[] {
    return items.filter(item => !item.anyApplication || item.anyApplication.some(a => this.authService.hasApplication(a)));
  }

  // Le voci di menu di un applicativo compaiono solo se l'applicativo e' attivo per l'azienda
  // dell'utente (AuthService.ActiveApplications, da UserLoad). Le voci dell'infrastruttura sempre.
  // Ogni voce ricorda l'applicativo da cui arriva (MainMenuItem.application): il menu laterale la mette nella sezione
  // dell'applicativo; le voci di Infrastructure non lo hanno e vanno nella sezione "Amministrazione".
  private forApplication(items: MainMenuItem[], application: ApplicationType): MainMenuItem[] {
    return this.authService.hasApplication(application) ? items.map(item => ({ ...item, application })) : [];
  }

  // Voci lato studio di un applicativo: compaiono se l'applicativo e' abilitato per lo studio dell'utente
  // (AuthService.FinancialAdvisorApplications, da UserLoad), indipendentemente dalle aziende.
  private forFinancialAdvisorApplication(items: MainMenuItem[], application: ApplicationType): MainMenuItem[] {
    return this.authService.hasFinancialAdvisorApplication(application) ? items.map(item => ({ ...item, application })) : [];
  }

  

  public get Pages4SuperUser(): MainMenuItem[]  {

    let mainMenuItem: MainMenuItem[] = [];

    this.forInfrastructure(this.mainMenuInfrastructureService.Pages4SuperUser).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuAttendanceTrackingService.Pages4SuperUser, ApplicationType.AttendanceTracking).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuCrmService.Pages4SuperUser, ApplicationType.Crm).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuDocumentManagementService.Pages4SuperUser, ApplicationType.DocumentManagement).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuHumanResourcesService.Pages4SuperUser, ApplicationType.HumanResources).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuComplianceService.Pages4SuperUser, ApplicationType.Compliance).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuAssetsService.Pages4SuperUser, ApplicationType.Assets).forEach((item) => {
      mainMenuItem.push(item);
    });

    return mainMenuItem;
    
  }

  public get Pages4Admin(): MainMenuItem[] {

    let mainMenuItem: MainMenuItem[] = [];

    this.forInfrastructure(this.mainMenuInfrastructureService.Pages4Admin).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuAttendanceTrackingService.Pages4Admin, ApplicationType.AttendanceTracking).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuCrmService.Pages4Admin, ApplicationType.Crm).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuDocumentManagementService.Pages4Admin, ApplicationType.DocumentManagement).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuHumanResourcesService.Pages4Admin, ApplicationType.HumanResources).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuComplianceService.Pages4Admin, ApplicationType.Compliance).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuAssetsService.Pages4Admin, ApplicationType.Assets).forEach((item) => {
      mainMenuItem.push(item);
    });

    return mainMenuItem;

  }

  public get Pages4DealerAdmin(): MainMenuItem[] {

    let mainMenuItem: MainMenuItem[] = [];

    this.forInfrastructure(this.mainMenuInfrastructureService.Pages4DealerAdmin).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuAttendanceTrackingService.Pages4DealerAdmin, ApplicationType.AttendanceTracking).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuCrmService.Pages4DealerAdmin, ApplicationType.Crm).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuDocumentManagementService.Pages4DealerAdmin, ApplicationType.DocumentManagement).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuHumanResourcesService.Pages4DealerAdmin, ApplicationType.HumanResources).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuComplianceService.Pages4DealerAdmin, ApplicationType.Compliance).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuAssetsService.Pages4DealerAdmin, ApplicationType.Assets).forEach((item) => {
      mainMenuItem.push(item);
    });

    return mainMenuItem;

  }

  public get Pages4CompanyAdmin(): MainMenuItem[] {

    let mainMenuItem: MainMenuItem[] = [];

    this.forInfrastructure(this.mainMenuInfrastructureService.Pages4CompanyAdmin).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuAttendanceTrackingService.Pages4CompanyAdmin, ApplicationType.AttendanceTracking).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuCrmService.Pages4CompanyAdmin, ApplicationType.Crm).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuDocumentManagementService.Pages4CompanyAdmin, ApplicationType.DocumentManagement).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuHumanResourcesService.Pages4CompanyAdmin, ApplicationType.HumanResources).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuComplianceService.Pages4CompanyAdmin, ApplicationType.Compliance).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuAssetsService.Pages4CompanyAdmin, ApplicationType.Assets).forEach((item) => {
      mainMenuItem.push(item);
    });

    return mainMenuItem;

  }

  public get Pages4FinancialAdvisorAdmin(): MainMenuItem[] {

    let mainMenuItem: MainMenuItem[] = [];

    this.forInfrastructure(this.mainMenuInfrastructureService.Pages4FinancialAdvisorAdmin).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuAttendanceTrackingService.Pages4FinancialAdvisorAdmin, ApplicationType.AttendanceTracking).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forFinancialAdvisorApplication(this.mainMenuCrmService.Pages4FinancialAdvisorAdmin, ApplicationType.Crm).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forFinancialAdvisorApplication(this.mainMenuDocumentManagementService.Pages4FinancialAdvisorAdmin, ApplicationType.DocumentManagement).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forFinancialAdvisorApplication(this.mainMenuHumanResourcesService.Pages4FinancialAdvisorAdmin, ApplicationType.HumanResources).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forFinancialAdvisorApplication(this.mainMenuComplianceService.Pages4FinancialAdvisorAdmin, ApplicationType.Compliance).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forFinancialAdvisorApplication(this.mainMenuAssetsService.Pages4FinancialAdvisorAdmin, ApplicationType.Assets).forEach((item) => {
      mainMenuItem.push(item);
    });

    return mainMenuItem;

  }

  public get Pages4User(): MainMenuItem[] {

    let mainMenuItem: MainMenuItem[] = [];

    this.forInfrastructure(this.mainMenuInfrastructureService.Pages4User).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuAttendanceTrackingService.Pages4User, ApplicationType.AttendanceTracking).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuCrmService.Pages4User, ApplicationType.Crm).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuDocumentManagementService.Pages4User, ApplicationType.DocumentManagement).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuHumanResourcesService.Pages4User, ApplicationType.HumanResources).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuComplianceService.Pages4User, ApplicationType.Compliance).forEach((item) => {
      mainMenuItem.push(item);
    });
    this.forApplication(this.mainMenuAssetsService.Pages4User, ApplicationType.Assets).forEach((item) => {
      mainMenuItem.push(item);
    });

    return mainMenuItem;

  }

  // sezione "Monitoraggio" (solo Infrastructure): SuperUser, PowerAdmin e Admin
  public get Pages4Monitoring(): MainMenuItem[] {
    return this.forInfrastructure(this.mainMenuInfrastructureService.Pages4Monitoring);
  }

  // sezione "Assistenza": voci di Infrastructure (ticket, documentazione, manuale delle funzioni base) e voci dei rami
  // applicativi (es. il loro manuale), queste solo con l'applicativo attivo
  public get Pages4Support(): MainMenuItem[] {
    return [
      ...this.mainMenuInfrastructureService.Pages4Support,
      ...this.forApplication((this.mainMenuAttendanceTrackingService as iMainMenuService).Pages4Support ?? [], ApplicationType.AttendanceTracking),
      ...this.forApplication((this.mainMenuCrmService as iMainMenuService).Pages4Support ?? [], ApplicationType.Crm),
      ...this.forApplication((this.mainMenuDocumentManagementService as iMainMenuService).Pages4Support ?? [], ApplicationType.DocumentManagement),
      ...this.forApplication((this.mainMenuHumanResourcesService as iMainMenuService).Pages4Support ?? [], ApplicationType.HumanResources),
      ...this.forApplication((this.mainMenuComplianceService as iMainMenuService).Pages4Support ?? [], ApplicationType.Compliance),
      ...this.forApplication((this.mainMenuAssetsService as iMainMenuService).Pages4Support ?? [], ApplicationType.Assets),
    ];
  }

  public get GetMode(): WorkingMode {

    return Math.max(
      this.mainMenuInfrastructureService.GetWorkingMode,
      this.mainMenuAttendanceTrackingService.GetWorkingMode,
      this.mainMenuDocumentManagementService.GetWorkingMode,
      this.mainMenuCrmService.GetWorkingMode,
      this.mainMenuHumanResourcesService.GetWorkingMode,
      this.mainMenuComplianceService.GetWorkingMode,
      this.mainMenuAssetsService.GetWorkingMode
    );

  }

  // ---------------------------------------------------------------------------
  // Voci di menu nascoste ai ruoli CompanyAdmin e User (pagina "Menu utenti").
  // Le voci si leggono dagli elenchi uniti degli applicativi attivi, quindi le voci aggiunte
  // in un ramo applicativo (es. presenze) sono configurabili senza toccare Infrastructure.
  // Si puo' solo togliere: una voce e' configurabile per un ruolo solo se il codice gliela concede.
  // ---------------------------------------------------------------------------

  /** Ruoli per cui il codice prevede la voce, nell'elenco in cui e' dichiarata. */
  private ruoliDaCodice(item: MainMenuItem, lista: ListaMenu): string[] {
    if (item.roles?.length)
      return item.roles;
    return lista === 'user' ? ['User'] : ['CompanyPowerAdmin', 'CompanyAdmin'];
  }

  /** Ruoli dell'utente che vedono la voce per codice. */
  private ruoliChePrevedono(item: MainMenuItem, lista: ListaMenu, ruoliUtente: string[]): string[] {
    return this.ruoliDaCodice(item, lista).filter(r => ruoliUtente.includes(r));
  }

  /**
   * La voce resta nel menu per l'utente con questi ruoli: si toglie solo se tutti i suoi ruoli che la
   * prevedono l'hanno esclusa. Intestazioni, voci non configurabili e ruoli non configurabili
   * (es. CompanyPowerAdmin) non sono mai toccati; gli altri filtri per ruolo restano quelli di sempre.
   */
  public VoceVisibile(item: MainMenuItem, lista: ListaMenu, ruoliUtente: string[]): boolean {
    if (item.menuType !== MenuType.MenuItem || item.nonConfigurabile || !item.url)
      return true;
    // chi configura il menu vede sempre tutto, anche con altri ruoli (es. CompanyPowerAdmin + User)
    if (ruoliUtente.includes(RUOLO_CONFIGURATORE_MENU))
      return true;
    const ruoli = this.ruoliChePrevedono(item, lista, ruoliUtente);
    if (ruoli.length === 0 || ruoli.some(r => !RUOLI_MENU_CONFIGURABILI.includes(r)))
      return true;
    return ruoli.some(r => !this.authService.isMenuRestricted(item.url, r));
  }

  /** Navigazione verso un url: bloccata solo se e' una voce di menu nascosta a tutti i ruoli dell'utente che la prevedono. */
  public UrlVisibile(url: string): boolean {
    const key = AuthService.normalizeMenuUrl(url);
    const ruoliUtente = this.authService.RoleNames;
    const voci = this.vociPerLista()
      .filter(v => v.item.menuType === MenuType.MenuItem && v.item.url && AuthService.normalizeMenuUrl(v.item.url) === key)
      .filter(v => this.ruoliChePrevedono(v.item, v.lista, ruoliUtente).length > 0);
    return voci.length === 0 || voci.some(v => this.VoceVisibile(v.item, v.lista, ruoliUtente));
  }

  /** Titolo (chiave di traduzione) della voce di menu con questo url; null se la pagina non e' nel menu. */
  public TitoloPagina(url: string): string | null {
    const key = AuthService.normalizeMenuUrl(url);
    const elenchi = [this.Pages4CompanyAdmin, this.Pages4User, this.Pages4Admin, this.Pages4SuperUser,
                     this.Pages4DealerAdmin, this.Pages4FinancialAdvisorAdmin, this.Pages4Support];
    for (const elenco of elenchi) {
      const voce = elenco.find(i => i.menuType === MenuType.MenuItem && i.url && AuthService.normalizeMenuUrl(i.url) === key);
      if (voce) return voce.title.trim();
    }
    return null;
  }

  /** Voci configurabili dal CompanyPowerAdmin, una per url, con i ruoli a cui si possono togliere. */
  public get VociMenuConfigurabili(): VoceMenuConfigurabile[] {
    const voci: VoceMenuConfigurabile[] = [];
    for (const { item, lista, elenco } of this.vociPerLista()) {
      if (item.menuType !== MenuType.MenuItem || item.nonConfigurabile || !item.url)
        continue;
      const ruoli = this.ruoliDaCodice(item, lista).filter(r => RUOLI_MENU_CONFIGURABILI.includes(r));
      if (ruoli.length === 0)
        continue;

      const url = AuthService.normalizeMenuUrl(item.url);
      const esistente = voci.find(v => v.url === url);
      if (esistente) {
        ruoli.filter(r => !esistente.ruoli.includes(r)).forEach(r => esistente.ruoli.push(r));
        continue;
      }
      const sezione = elenco.find(x => x.menuType === MenuType.MenuHeader && x.group === item.group)?.title ?? '';
      voci.push({ url, title: item.title.trim(), icon: item.icon, sezione, zorder: item.zorder, ruoli: [...ruoli] });
    }
    return voci;
  }

  // voci degli elenchi dei ruoli dell'azienda (CompanyAdmin e User), con l'elenco di provenienza
  private vociPerLista(): { item: MainMenuItem, lista: ListaMenu, elenco: MainMenuItem[] }[] {
    const company = this.Pages4CompanyAdmin;
    const user = this.Pages4User;
    return [
      ...company.map(item => ({ item, lista: 'company' as ListaMenu, elenco: company })),
      ...user.map(item => ({ item, lista: 'user' as ListaMenu, elenco: user })),
    ];
  }

  /**
   * Dialog che un applicativo puo' sostituire (vedi dialog-redefinition.ts): si interrogano le ridefinizioni
   * con tutti gli applicativi attivi per l'azienda, dalla priorita' piu' alta; senza ridefinizioni si apre quello indicato
   * (null: dialog che esiste solo se un applicativo lo fornisce).
   */
  public RedefineDialog(dialogName: string, defaultDialog: Type<any>): Promise<Type<any>>;
  public RedefineDialog(dialogName: string, defaultDialog: null): Promise<Type<any> | null>;
  public async RedefineDialog(dialogName: string, defaultDialog: Type<any> | null): Promise<Type<any> | null> {
    const candidate = this.dialogRedefinitions
      .filter(r => r.applications.length > 0 && r.applications.every(a => this.authService.hasApplication(a)))
      .sort((a, b) => b.priority - a.priority);
    for (const redefinition of candidate) {
      const component = await redefinition.redefineDialog(dialogName);
      if (component)
        return component;
    }
    return defaultDialog;
  }

  public RedefineNameOfPages(pageName: string): string {

    if (this.GetMode == WorkingMode.Infrastructure) {
      return pageName;
    }
    else {
      switch (pageName) {
        case 'usercompanyedit':
          return 'userdepartmentedit';
          break;
        case 'usercompanywizard':
          return 'userdepartmentwizard';
          break;
        case 'companywizard':
          return 'companyattendancewizard';
          break;
        case 'xx3':
          return 'xx3';
          break;
        case 'xx4':
          return 'xx4';
          break;


        default:
          return pageName;
          break;
      }
    }



  }

}

export interface iMainMenuService {

  get Pages4SuperUser(): MainMenuItem[];
  get Pages4Admin(): MainMenuItem[];
  get Pages4DealerAdmin(): MainMenuItem[];
  get Pages4FinancialAdvisorAdmin(): MainMenuItem[];
  get Pages4CompanyAdmin(): MainMenuItem[];
  get Pages4User(): MainMenuItem[];
  // voci della sezione "Assistenza" del ramo (es. il manuale dell'applicativo); facoltative
  readonly Pages4Support?: MainMenuItem[];
  
}



export class MainMenuItem {

  menuType: MenuType;
  zorder: number;
  group: number; 

  title: string;
  component: string;
  url: string;
  icon: string;
  roles?: string[]; // aggiunta proprietà opzionale per i ruoli
  nonConfigurabile?: boolean; // voce di sistema: il CompanyPowerAdmin non puo' nasconderla (pagina "Menu utenti")
  badge?: () => number; // numero mostrato accanto alla voce (es. un signal degli applicativi), 0 = nessuno
  application?: ApplicationType; // applicativo della voce (lo imposta MainMenuService); assente = Infrastructure
  anyApplication?: ApplicationType[]; // voce di Infrastructure visibile solo se l'azienda ha almeno uno di questi applicativi
  minLicense?: LivelloLicenza; // livello di licenza minimo dell'applicativo della voce: sotto quel livello la voce resta nel menu ma disattivata

  constructor(menuType: MenuType, zorder: number, group: number,title: string, component: string, url: string, icon: string, roles?: string[]) {
    this.menuType = menuType;
    this.zorder = zorder;
    this.group = zorder;
    this.title = title;
    this.component = component;
    this.url = url;
    this.icon = icon;
    this.roles = roles;
  }
}


/** Voce del menu visibile all'utente (MainMenuService.VociNavigabili): titolo e sezione sono chiavi di traduzione. */
export interface VoceNavigabile {
  title: string;
  url: string;
  section: string;
  /** icona della voce (collegamenti nella dashboard) */
  icon?: string;
}

/** Ruoli dell'azienda a cui il CompanyPowerAdmin puo' nascondere le voci di menu (lui vede sempre tutto). */
export const RUOLI_MENU_CONFIGURABILI = ['CompanyAdmin', 'User'];

/** Ruolo che configura il menu dell'azienda: vede sempre tutte le voci. */
export const RUOLO_CONFIGURATORE_MENU = 'CompanyPowerAdmin';

/** Elenco di menu in cui e' dichiarata una voce: Pages4CompanyAdmin o Pages4User. */
export type ListaMenu = 'company' | 'user';

/** Voce di menu configurabile nella pagina "Menu utenti". */
export interface VoceMenuConfigurabile {
  url: string;
  title: string;
  icon: string;
  sezione: string;
  zorder: number;
  /** ruoli configurabili a cui il codice concede la voce */
  ruoli: string[];
}

export enum MenuType {

  MenuHeader = 1,
  MenuNote = 2,
  MenuItem = 0,
  

}


export enum WorkingMode {

  Infrastructure = 0,
  AttendanceTracking = 1,
  DocumentManagement = 2,
  Crm = 3,
  HumanResources = 4,
  Compliance = 5,
  Assets = 6

}
