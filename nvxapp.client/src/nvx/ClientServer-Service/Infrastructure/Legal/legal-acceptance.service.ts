import { Injectable, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { GenericRequest } from '../../ModelsBase/generic-request';
import { GenericResult } from '../../ModelsBase/generic-result';
import {
  LegalAcceptPutInModel, LegalAcceptPutOutModel, LegalDocumentVersionModel, LegalVersionsGetInModel, LegalVersionsGetOutModel
} from './Models/legal-acceptance-model';

/*
 Accettazioni dei documenti legali (BETA64, BETA65).
 - LegalVersionsGet (anonimo): versioni correnti di condizioni, informativa e DPA. La versione la decide il SERVER (LegalDocumentCatalog):
   il client la mostra in testa alle pagine legali e la rimanda alla registrazione o all'accettazione, ma il server salva sempre la sua.
   Letta una sola volta alla prima richiesta; finche' non arriva (o se fallisce) resta vuota e le pagine usano quella predefinita.
 - LegalAcceptPut (con login): conferma dei documenti ancora da accettare.
*/
@Injectable({
  providedIn: 'root'
})
export class LegalAcceptanceService {

  private readonly versioni = signal<LegalDocumentVersionModel[]>([]);
  private richiesta = false;

  /** versioni correnti decise dal server (vuoto finche' non arrivano) */
  public readonly versions = this.versioni.asReadonly();

  constructor(private http: HttpClient) { }

  /** legge (una volta sola) le versioni correnti dei documenti da accettare */
  public loadVersions(): void {
    if (this.richiesta)
      return;
    this.richiesta = true;
    this.LegalVersionsGet(new GenericRequest<LegalVersionsGetInModel>(LegalVersionsGetInModel)).subscribe({
      next: res => { if (res.success && res.data?.documents) this.versioni.set(res.data.documents); else this.richiesta = false; },
      error: () => { this.richiesta = false; }
    });
  }

  /** versione corrente di un documento (null se non letta o se il documento non si accetta) */
  public versionOf(id: string): LegalDocumentVersionModel | null {
    return this.versioni().find(x => x.id === id) ?? null;
  }

  LegalVersionsGet(model: GenericRequest<LegalVersionsGetInModel>): Observable<GenericResult<LegalVersionsGetOutModel>> {
    return this.http.post<GenericResult<LegalVersionsGetOutModel>>(environment.remoteData.apiUri + 'LegalAcceptance/LegalVersionsGet', model);
  }

  LegalAcceptPut(model: GenericRequest<LegalAcceptPutInModel>): Observable<GenericResult<LegalAcceptPutOutModel>> {
    return this.http.post<GenericResult<LegalAcceptPutOutModel>>(environment.remoteData.apiUri + 'LegalAcceptance/LegalAcceptPut', model);
  }
}
