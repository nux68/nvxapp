import { Injectable } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { GenericRequest } from '../../ModelsBase/generic-request';
import { GenericResult } from '../../ModelsBase/generic-result';
import { NVX_OFFLINE_CREDENTIAL, NVX_SENZA_DIALOG_ERRORI } from '../../../http/http-interceptor';
import {
  OfflineCompanySettingGetInModel, OfflineCompanySettingGetOutModel, OfflineCompanySettingPutInModel, OfflineCompanySettingPutOutModel,
  OfflineDeviceListInModel, OfflineDeviceListOutModel, OfflineDevicePingInModel, OfflineDevicePingOutModel,
  OfflineDeviceRegisterInModel, OfflineDeviceRegisterOutModel, OfflineDeviceRevokeInModel, OfflineDeviceRevokeOutModel,
  OfflineDeviceUserListInModel, OfflineDeviceUserListOutModel, OfflineDeviceUserRevokeInModel, OfflineDeviceUserRevokeOutModel
} from './Models/offline-access-model';


// Lavoro senza rete (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_OFFLINE.md): API delle pagine e della registrazione
@Injectable({
  providedIn: 'root'
})
export class OfflineAccessService {

  constructor(private http: HttpClient) { }

  private url(action: string): string {
    return environment.remoteData.apiUri + 'OfflineAccess/' + action;
  }

  OfflineDeviceRegister(model: GenericRequest<OfflineDeviceRegisterInModel>): Observable<GenericResult<OfflineDeviceRegisterOutModel>> {
    // dopo il login: un errore non deve disturbare l'utente con il dialog degli errori
    return this.http.post<GenericResult<OfflineDeviceRegisterOutModel>>(this.url('OfflineDeviceRegister'), model,
      { context: new HttpContext().set(NVX_SENZA_DIALOG_ERRORI, true) });
  }

  OfflineDeviceList(model: GenericRequest<OfflineDeviceListInModel>): Observable<GenericResult<OfflineDeviceListOutModel>> {
    return this.http.post<GenericResult<OfflineDeviceListOutModel>>(this.url('OfflineDeviceList'), model);
  }

  OfflineDeviceRevoke(model: GenericRequest<OfflineDeviceRevokeInModel>, senzaDialog = false): Observable<GenericResult<OfflineDeviceRevokeOutModel>> {
    return this.http.post<GenericResult<OfflineDeviceRevokeOutModel>>(this.url('OfflineDeviceRevoke'), model,
      { context: new HttpContext().set(NVX_SENZA_DIALOG_ERRORI, senzaDialog) });
  }

  OfflineDeviceUserList(model: GenericRequest<OfflineDeviceUserListInModel>): Observable<GenericResult<OfflineDeviceUserListOutModel>> {
    return this.http.post<GenericResult<OfflineDeviceUserListOutModel>>(this.url('OfflineDeviceUserList'), model);
  }

  OfflineDeviceUserRevoke(model: GenericRequest<OfflineDeviceUserRevokeInModel>): Observable<GenericResult<OfflineDeviceUserRevokeOutModel>> {
    return this.http.post<GenericResult<OfflineDeviceUserRevokeOutModel>>(this.url('OfflineDeviceUserRevoke'), model);
  }

  OfflineCompanySettingGet(model: GenericRequest<OfflineCompanySettingGetInModel>): Observable<GenericResult<OfflineCompanySettingGetOutModel>> {
    return this.http.post<GenericResult<OfflineCompanySettingGetOutModel>>(this.url('OfflineCompanySettingGet'), model);
  }

  OfflineCompanySettingPut(model: GenericRequest<OfflineCompanySettingPutInModel>): Observable<GenericResult<OfflineCompanySettingPutOutModel>> {
    return this.http.post<GenericResult<OfflineCompanySettingPutOutModel>>(this.url('OfflineCompanySettingPut'), model);
  }

  /** verifica la credenziale offline (la manda nell'intestazione dedicata, non il login) */
  OfflineDevicePing(credential: string): Observable<GenericResult<OfflineDevicePingOutModel>> {
    return this.http.post<GenericResult<OfflineDevicePingOutModel>>(this.url('OfflineDevicePing'), new GenericRequest<OfflineDevicePingInModel>(OfflineDevicePingInModel),
      { context: new HttpContext().set(NVX_OFFLINE_CREDENTIAL, credential).set(NVX_SENZA_DIALOG_ERRORI, true) });
  }
}
