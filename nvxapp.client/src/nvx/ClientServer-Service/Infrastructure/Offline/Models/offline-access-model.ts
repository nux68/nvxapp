import { ModelResult } from "../../../ModelsBase/model-result";


// Lavoro senza rete (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_OFFLINE.md): credenziale offline del dispositivo,
// "I miei dispositivi", revoca dell'HR, impostazione dell'azienda.

/** credenziale offline nell'elenco: il valore del token non c'e' mai (si vede una volta sola, alla registrazione) */
export class OfflineDeviceModel {
  public id = 0;
  public name = '';
  /** primi caratteri del token, per riconoscerlo */
  public tokenPrefix = '';
  /** utente a cui appartiene */
  public userName = '';
  public deviceId = '';
  public idCompany = 0;
  public createdAt: string | null = null;
  public expiresAt: string | null = null;
  public revokedAt: string | null = null;
  public lastUsedAt: string | null = null;
  /** "active", "expired" o "revoked" */
  public state = '';
}


export class OfflineDeviceRegisterInModel {
  /** identificativo del dispositivo generato dal client */
  public deviceId = '';
  public name = '';
}

export class OfflineDeviceRegisterOutModel extends ModelResult {
  /** falso = lavoro senza rete spento per l'azienda (o non ammesso): nessuna credenziale */
  public enabled = false;
  /** l'azienda chiede il PIN locale: lo sceglie l'utente sul dispositivo (il server non lo conosce) */
  public pinRequired = false;
  /** valore della credenziale: restituito solo qui */
  public token = '';
  public offlineDevice: OfflineDeviceModel | null = null;
}


export class OfflineDeviceListInModel {
  /** anche le credenziali revocate o scadute */
  public showAll = false;
}

export class OfflineDeviceListOutModel extends ModelResult {
  public offlineDevice: OfflineDeviceModel[] = [];
}


export class OfflineDeviceRevokeInModel {
  /** id della credenziale (elenco "I miei dispositivi") */
  public id = 0;
  /** in alternativa all'id: il dispositivo da cui si esce (logout) */
  public deviceId: string | null = null;
}

export class OfflineDeviceRevokeOutModel extends ModelResult {
}


export class OfflineDeviceUserListInModel {
  public idAspNetUsers = '';
}

export class OfflineDeviceUserListOutModel extends ModelResult {
  public offlineDevice: OfflineDeviceModel[] = [];
}

export class OfflineDeviceUserRevokeInModel {
  public idAspNetUsers = '';
  /** 0 = tutte le credenziali attive dell'utente nell'azienda corrente */
  public id = 0;
}

export class OfflineDeviceUserRevokeOutModel extends ModelResult {
  public revoked = 0;
}


export class OfflineDevicePingInModel {
}

export class OfflineDevicePingOutModel extends ModelResult {
  public valid = true;
  public expiresAt: string | null = null;
}


export class OfflineCompanySettingModel {
  public enabled = true;
  /** PIN locale per aprire le pagine del lavoro senza rete (spento di default) */
  public pinRequired = false;
}

export class OfflineCompanySettingGetInModel {
}

export class OfflineCompanySettingGetOutModel extends ModelResult {
  public offlineCompanySetting: OfflineCompanySettingModel = new OfflineCompanySettingModel();
}

export class OfflineCompanySettingPutInModel {
  public offlineCompanySetting: OfflineCompanySettingModel = new OfflineCompanySettingModel();
}

export class OfflineCompanySettingPutOutModel extends ModelResult {
  public offlineCompanySetting: OfflineCompanySettingModel = new OfflineCompanySettingModel();
}
