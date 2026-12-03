import { ModelResult } from '../../../ModelsBase/model-result';

// come si mostrano i piani delle licenze: tutti (Free, Standard, Pro) oppure solo Free (PlansMode del server)
export enum PlansMode {
  AllPlans = 0,
  FreeOnly = 1
}

// configurazione di base dell'installazione, decisa dal SuperUser (una sola riga sul server): nuove configurazioni = nuovi campi
export class BaseConfigurationModel {
  public plansMode: number = PlansMode.AllPlans;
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
