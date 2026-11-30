import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { GenericRequest } from '../../ModelsBase/generic-request';
import { GenericResult } from '../../ModelsBase/generic-result';
import { ChatPreferenceGetInModel, ChatPreferenceGetOutModel, ChatPreferencePutInModel, ChatPreferencePutOutModel } from './Models/chat-preference-model';

// Preferenze "Chat e voce" dell'utente corrente (utente solo dal token)
@Injectable({
  providedIn: 'root'
})
export class ChatPreferenceService {

  constructor(private http: HttpClient) { }

  ChatPreferenceGet(model: GenericRequest<ChatPreferenceGetInModel>): Observable<GenericResult<ChatPreferenceGetOutModel>> {
    return this.http.post<GenericResult<ChatPreferenceGetOutModel>>(environment.remoteData.apiUri + 'ChatPreference/ChatPreferenceGet', model);
  }

  ChatPreferencePut(model: GenericRequest<ChatPreferencePutInModel>): Observable<GenericResult<ChatPreferencePutOutModel>> {
    return this.http.post<GenericResult<ChatPreferencePutOutModel>>(environment.remoteData.apiUri + 'ChatPreference/ChatPreferencePut', model);
  }
}
