import { ModelResult } from "../../../ModelsBase/model-result";
import { AmbitoLicenza, StatoAbbonamento } from "./license-model";

// Forzatura del piano (SuperUser, ANALISI_INFRASTRUCTURE_LICENZE.md §5.4)

/** licenza di un soggetto con lo stato della forzatura; delloStudio = licenza dello studio che copre l'azienda (sola lettura) */
export class LicenseForcingItemModel {
  public idAbbonamento: number = 0;
  public ambito: AmbitoLicenza = AmbitoLicenza.AttendanceTracking;
  /** piano reale: 1 Free, 2 Standard, 3 Pro */
  public livello: number = 1;
  public descrizionePiano: string | null = null;
  public stato: StatoAbbonamento = StatoAbbonamento.Attivo;
  public dataScadenza: string = '';
  /** l'abbonamento vale oggi (attivo, anche nella grace): solo allora la forzatura agisce */
  public valida: boolean = false;
  public inGrace: boolean = false;
  public forzaturaPro: boolean = false;
  public nota: string | null = null;
  public forzaturaDal: string | null = null;
  public forzaturaUtente: string | null = null;
  public forzabile: boolean = false;
  public delloStudio: boolean = false;
  public studio: string | null = null;
}

// idCompany oppure idFinancialAdvisor
export class LicenseForcingGetInModel {
  public idCompany: number | null = null;
  public idFinancialAdvisor: number | null = null;
}
export class LicenseForcingGetOutModel extends ModelResult {
  public soggetto: string = '';
  public licenza: LicenseForcingItemModel[] = [];
}

export class LicenseForcingPutItemModel {
  public idAbbonamento: number = 0;
  public forzaturaPro: boolean = false;
  public nota: string | null = null;
}
export class LicenseForcingPutInModel {
  public licenza: LicenseForcingPutItemModel[] = [];
}
export class LicenseForcingPutOutModel extends ModelResult {
  public modificate: number = 0;
}
