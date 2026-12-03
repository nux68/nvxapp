import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { GenericRequest } from '../../ModelsBase/generic-request';
import { GenericResult } from '../../ModelsBase/generic-result';
import { LicenseForcingGetInModel, LicenseForcingGetOutModel, LicenseForcingPutInModel, LicenseForcingPutOutModel } from './Models/license-forcing-model';

// Forzatura del piano delle licenze (pagina "Forzatura piano", SuperUser)
@Injectable({
  providedIn: 'root'
})
export class LicenseForcingService {

  constructor(private http: HttpClient) { }

  LicenseForcingGet(model: GenericRequest<LicenseForcingGetInModel>): Observable<GenericResult<LicenseForcingGetOutModel>> {
    return this.http.post<GenericResult<LicenseForcingGetOutModel>>(environment.remoteData.apiUri + 'LicenseForcing/LicenseForcingGet', model);
  }

  LicenseForcingPut(model: GenericRequest<LicenseForcingPutInModel>): Observable<GenericResult<LicenseForcingPutOutModel>> {
    return this.http.post<GenericResult<LicenseForcingPutOutModel>>(environment.remoteData.apiUri + 'LicenseForcing/LicenseForcingPut', model);
  }
}
