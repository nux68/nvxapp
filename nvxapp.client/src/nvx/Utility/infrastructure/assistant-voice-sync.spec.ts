import { BehaviorSubject } from 'rxjs';
import { connectAssistantToVoice, isManualSend } from './assistant-voice-sync';
import { ChatPreferenceStateService } from './chat-preference-state.service';
import { ModalitaChatVoce } from '../../ClientServer-Service/Infrastructure/ChatPreference/Models/chat-preference-model';

// SpeechService finto con la stessa logica del setter reale: cambia stato solo se diverso, ed emette
class FakeSpeech {
  private active = false;
  private subject = new BehaviorSubject<boolean>(false);
  get VoiceCommandActive$() { return this.subject.asObservable(); }
  get VoiceCommandActive() { return this.active; }
  set VoiceCommandActive(v: boolean) { if (v !== this.active) { this.active = v; this.subject.next(v); } }
  stop() { this.VoiceCommandActive = false; }
}

describe('connectAssistantToVoice', () => {
  let mode$: BehaviorSubject<ModalitaChatVoce>;
  let active$: BehaviorSubject<boolean>;
  let pref: ChatPreferenceStateService;
  let speech: FakeSpeech;

  beforeEach(() => {
    // stato "Chat e voce" minimo con la stessa logica del servizio reale
    mode$ = new BehaviorSubject<ModalitaChatVoce>(ModalitaChatVoce.Assistente);
    active$ = new BehaviorSubject<boolean>(false);
    pref = {
      mode$: mode$.asObservable(), assistantActive$: active$.asObservable(),
      get mode() { return mode$.value; },
      get assistantActive() { return active$.value; },
      get showMicrophone() { return mode$.value === ModalitaChatVoce.ChatVocale; },
      get showAssistantToggle() { return mode$.value === ModalitaChatVoce.Assistente; },
      setAssistantActive: (a: boolean) => active$.next(a && mode$.value === ModalitaChatVoce.Assistente),
      setMode: (m: ModalitaChatVoce) => { mode$.next(m); if (m !== ModalitaChatVoce.Assistente) active$.next(false); },
    } as unknown as ChatPreferenceStateService;
    speech = new FakeSpeech();
    connectAssistantToVoice(pref, speech as any);
  });

  it('inizio sessione: assistente spento, microfono spento', () => {
    expect(speech.VoiceCommandActive).toBeFalse();
    expect(pref.assistantActive).toBeFalse();
  });

  it('accendere l assistente accende i comandi vocali, spegnerlo li spegne', () => {
    pref.setAssistantActive(true);
    expect(speech.VoiceCommandActive).toBeTrue();
    pref.setAssistantActive(false);
    expect(speech.VoiceCommandActive).toBeFalse();
  });

  it('il microfono spento dai comandi vocali (inattivita) spegne l assistente', () => {
    pref.setAssistantActive(true);
    speech.VoiceCommandActive = false;
    expect(pref.assistantActive).toBeFalse();
  });

  it('Riattiva dei comandi vocali riaccende l assistente', () => {
    speech.VoiceCommandActive = true;
    expect(pref.assistantActive).toBeTrue();
  });

  it('cambiando modalita (o al logout) assistente e microfono tornano spenti', () => {
    pref.setAssistantActive(true);
    pref.setMode(ModalitaChatVoce.Chat);
    expect(pref.assistantActive).toBeFalse();
    expect(speech.VoiceCommandActive).toBeFalse();
  });

  it('fuori dalla modalita Assistente il microfono acceso dei comandi vocali non accende l assistente', () => {
    pref.setMode(ModalitaChatVoce.ChatVocale);
    speech.VoiceCommandActive = true;
    expect(pref.assistantActive).toBeFalse();
    expect(speech.VoiceCommandActive).toBeTrue();
  });

  it('invio manuale: in modalita Assistente sempre, fuori da Assistente vale la scelta salvata (non modificata)', () => {
    const speechAuto = { manualSend: false };
    expect(isManualSend(pref, speechAuto)).toBeTrue();            // Assistente: manuale anche con invio automatico salvato
    expect(speechAuto.manualSend).toBeFalse();                    // la scelta salvata non cambia
    pref.setMode(ModalitaChatVoce.ChatVocale);
    expect(isManualSend(pref, speechAuto)).toBeFalse();           // fuori da Assistente: resta automatico
    expect(isManualSend(pref, { manualSend: true })).toBeTrue();
  });
});
