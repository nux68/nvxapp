import { ModelResult } from '../../../ModelsBase/model-result';

// Preferenze "Chat e voce" dell'utente corrente (ANALISI_INFRASTRUCTURE_CHAT_AI_ASSISTENTE.md, piano passo passo, passo 1)

/** cosa compare nel FAB (stessi valori di ModalitaChatVoce sul server: non vanno rinumerati) */
export enum ModalitaChatVoce {
  Nessuna = 0,
  Chat = 1,
  ChatVocale = 2,
  Assistente = 3,
}

/** modalita' predefinita: chat e microfono come prima dell'introduzione della preferenza */
export const MODALITA_CHAT_VOCE_DEFAULT = ModalitaChatVoce.ChatVocale;

export class ChatPreferenceModel {
  public modalita: ModalitaChatVoce = MODALITA_CHAT_VOCE_DEFAULT;
}

export class ChatPreferenceGetInModel {
}

export class ChatPreferenceGetOutModel extends ModelResult {
  public chatPreference: ChatPreferenceModel = new ChatPreferenceModel();
}

export class ChatPreferencePutInModel {
  public chatPreference: ChatPreferenceModel = new ChatPreferenceModel();
}

export class ChatPreferencePutOutModel extends ModelResult {
  public chatPreference: ChatPreferenceModel = new ChatPreferenceModel();
}
