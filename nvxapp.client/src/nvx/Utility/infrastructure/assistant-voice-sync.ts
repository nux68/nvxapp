import { Subscription } from 'rxjs';
import { ChatPreferenceStateService } from './chat-preference-state.service';
import { SpeechService } from './speech.service';

/*
 Assistente e comandi vocali (passo 2 del percorso "Chat e voce"): l'assistente non ha un microfono suo, usa i comandi
 vocali del FAB (SpeechService, bozza con il pulsante Invia, protezione dall'eco). Accendere l'assistente = accendere i
 comandi vocali; la sincronia vale nei due sensi:
   - assistente acceso/spento (tasto del FAB o clic sul personaggio) -> microfono acceso/spento
   - microfono spento dai comandi vocali (inattivita', errore, ...) o riacceso con "Riattiva" -> assistente spento/acceso
     (solo in modalita' Assistente)
   - fuori dalla modalita' Assistente, senza microfono nel FAB, i comandi vocali si spengono.
*/
export function connectAssistantToVoice(chatPreference: ChatPreferenceStateService,
                                        speech: Pick<SpeechService, 'VoiceCommandActive' | 'VoiceCommandActive$' | 'stop'>): Subscription {
  const subs = new Subscription();

  subs.add(chatPreference.assistantActive$.subscribe(active => {
    if (speech.VoiceCommandActive !== active)
      speech.VoiceCommandActive = active;
  }));

  subs.add(speech.VoiceCommandActive$.subscribe(active => {
    if (chatPreference.showAssistantToggle && chatPreference.assistantActive !== active)
      chatPreference.setAssistantActive(active);
  }));

  subs.add(chatPreference.mode$.subscribe(() => {
    if (!chatPreference.showMicrophone && !(chatPreference.showAssistantToggle && chatPreference.assistantActive) && speech.VoiceCommandActive)
      speech.stop();
  }));

  return subs;
}

/**
 * invio manuale dei comandi vocali (il testo resta in bozza nel riquadro con il pulsante Invia): in modalita' Assistente e'
 * SEMPRE manuale, indipendentemente dalla scelta salvata nel browser (che non viene modificata); fuori dall'assistente vale quella scelta.
 */
export function isManualSend(chatPreference: Pick<ChatPreferenceStateService, 'showAssistantToggle'>, speech: Pick<SpeechService, 'manualSend'>): boolean {
  return chatPreference.showAssistantToggle || speech.manualSend;
}
