import { ModelResult } from '../../../ModelsBase/model-result';

// come si mostrano i piani delle licenze: tutti (Free, Standard, Pro) oppure solo Free (PlansMode del server)
export enum PlansMode {
  AllPlans = 0,
  FreeOnly = 1
}

// configurazione di base dell'installazione, decisa dal SuperUser (una sola riga sul server): nuove configurazioni = nuovi campi
// dati del promotore (pagine legali pubbliche): vuoti = le pagine mostrano "in corso di definizione"
export class BaseConfigurationModel {
  public plansMode: number = PlansMode.AllPlans;
  public promoterName: string | null = null;
  public contactEmail: string | null = null;
  public pecEmail: string | null = null;
  public promoterAddress: string | null = null;
  /** data di inizio del progetto (ISO) */
  public projectStartDate: string | null = null;
  public serviceName: string | null = null;
  // protezioni del gestore (BETA53): iscrizioni chiuse e soglia (%) di disco occupato oltre la quale si avvisa il SuperUser
  public freeSignupsClosed: boolean = false;
  public diskAlertThresholdPercent: number = 80;
  // sola lettura (misurati dal server, mai salvati dal client): disco occupato in % (null = non misurabile) e avviso gia' mandato
  public diskUsedPercent: number | null = null;
  public diskAlertActive: boolean = false;
}

export class BaseConfigurationGetInModel { }
export class BaseConfigurationGetOutModel extends ModelResult {
  public configuration: BaseConfigurationModel = new BaseConfigurationModel();
}

export class BaseConfigurationPutInModel {
  public configuration: BaseConfigurationModel = new BaseConfigurationModel();
}
export class BaseConfigurationPutOutModel extends ModelResult {
  public configuration: BaseConfigurationModel = new BaseConfigurationModel();
}

// lettura anonima (sito, registrazione): solo la modalita' piani
export class PlansModeGetInModel { }
export class PlansModeGetOutModel extends ModelResult {
  public plansMode: number = PlansMode.AllPlans;
}

// lettura anonima (registrazione): solo se le nuove iscrizioni sono chiuse
export class SignupStatusGetInModel { }
export class SignupStatusGetOutModel extends ModelResult {
  public closed: boolean = false;
}

// lettura anonima (pagine legali): solo i dati pubblici del promotore
export class PublicInfoGetInModel { }
export class PublicInfoGetOutModel extends ModelResult {
  public promoterName: string | null = null;
  public contactEmail: string | null = null;
  public pecEmail: string | null = null;
  public promoterAddress: string | null = null;
  public projectStartDate: string | null = null;
  public serviceName: string | null = null;
}
