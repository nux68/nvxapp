import { BehaviorSubject } from 'rxjs';
import { ASSISTANT_AUTO_SEND_MS, AutoSendConditions, AutoSendController, autoSendEnabled, connectAssistantToVoice, isManualSend } from './assistant-voice-sync';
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

describe('invio automatico a tempo (assistente acceso)', () => {
  const pronto: AutoSendConditions = { enabled: true, hasText: true, modalOpen: false, assistantSpeaking: false, waitingReply: false, userSpeaking: false, hold: false };
  let inviati: number;
  let ticks: (number | null)[];
  let ctrl: AutoSendController;

  beforeEach(() => {
    jasmine.clock().install();
    inviati = 0;
    ticks = [];
    ctrl = new AutoSendController(() => inviati++, t => ticks.push(t));
  });
  afterEach(() => { ctrl.stop(false); jasmine.clock().uninstall(); });

  it('l attesa predefinita e di 4 secondi', () => {
    expect(ASSISTANT_AUTO_SEND_MS).toBe(4000);
  });

  it('dopo l attesa il comando parte da solo, con il conto alla rovescia 4, 3, 2, 1', () => {
    ctrl.update(pronto, true);
    expect(ticks).toEqual([4]);
    jasmine.clock().tick(3999);
    expect(inviati).toBe(0);
    expect(ticks).toEqual([4, 3, 2, 1]);
    jasmine.clock().tick(1);
    expect(inviati).toBe(1);
    expect(ticks[ticks.length - 1]).toBeNull();
    jasmine.clock().tick(10000);
    expect(inviati).toBe(1);                       // una volta sola
  });

  it('Annulla (stop) ferma l invio', () => {
    ctrl.update(pronto, true);
    jasmine.clock().tick(2000);
    ctrl.stop();
    jasmine.clock().tick(10000);
    expect(inviati).toBe(0);
    expect(ticks[ticks.length - 1]).toBeNull();
  });

  it('nuovo parlato: l attesa riparte da capo', () => {
    ctrl.update(pronto, true);
    jasmine.clock().tick(3000);
    ctrl.update(pronto, true);                     // altra frase aggiunta alla bozza
    jasmine.clock().tick(3999);
    expect(inviati).toBe(0);
    jasmine.clock().tick(1);
    expect(inviati).toBe(1);
  });

  it('l utente sta parlando: si ferma, riparte con la frase definitiva', () => {
    ctrl.update(pronto, true);
    jasmine.clock().tick(2000);
    ctrl.update({ ...pronto, userSpeaking: true });
    jasmine.clock().tick(10000);
    expect(inviati).toBe(0);
    ctrl.update(pronto, true);
    jasmine.clock().tick(4000);
    expect(inviati).toBe(1);
  });

  it('niente conto alla rovescia mentre l assistente parla o si attende la risposta', () => {
    ctrl.update({ ...pronto, assistantSpeaking: true }, true);
    ctrl.update({ ...pronto, waitingReply: true });
    expect(ctrl.running).toBeFalse();
    jasmine.clock().tick(10000);
    expect(inviati).toBe(0);
  });

  it('testo toccato (hold), modale aperta, bozza vuota: resta manuale', () => {
    for (const c of [{ ...pronto, hold: true }, { ...pronto, modalOpen: true }, { ...pronto, hasText: false }]) {
      ctrl.update(c, true);
      expect(ctrl.running).toBeFalse();
    }
    jasmine.clock().tick(10000);
    expect(inviati).toBe(0);
  });

  it('modalita vocale standard (Chat + vocale): nessun invio automatico, resta l impostazione dell utente', () => {
    ctrl.update({ ...pronto, enabled: autoSendEnabled({ showAssistantToggle: false, assistantActive: true }) }, true);
    expect(ctrl.running).toBeFalse();
    jasmine.clock().tick(10000);
    expect(inviati).toBe(0);
    expect(isManualSend({ showAssistantToggle: false }, { manualSend: false })).toBeFalse();   // automatico come prima
    expect(isManualSend({ showAssistantToggle: false }, { manualSend: true })).toBeTrue();     // manuale come prima
    expect(autoSendEnabled({ showAssistantToggle: true, assistantActive: false })).toBeFalse(); // assistente spento: niente
    expect(autoSendEnabled({ showAssistantToggle: true, assistantActive: true })).toBeTrue();
  });
});
