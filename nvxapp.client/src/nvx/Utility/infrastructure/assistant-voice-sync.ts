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

/** attesa predefinita (ms) prima che, con l'assistente acceso, il comando dettato parta da solo come se si premesse Invia */
export const ASSISTANT_AUTO_SEND_MS = 4000;

/** invio automatico a tempo: solo con l'assistente acceso (modalita' Assistente); nei comandi vocali standard non esiste */
export function autoSendEnabled(chatPreference: Pick<ChatPreferenceStateService, 'showAssistantToggle' | 'assistantActive'>): boolean {
  return chatPreference.showAssistantToggle && chatPreference.assistantActive;
}

/**
 * conto alla rovescia dell'invio automatico: start() lo (ri)fa partire da capo, stop() lo ferma senza inviare;
 * onTick riceve i secondi rimasti (mostrati nel pulsante Invia), onFire scatta alla fine.
 */
export class AutoSendCountdown {
  private timer: ReturnType<typeof setInterval> | null = null;
  private left = 0;

  constructor(private onFire: () => void,
              private onTick: (secondsLeft: number | null) => void = () => { },
              public totalMs: number = ASSISTANT_AUTO_SEND_MS,
              private tickMs: number = 1000) { }

  public get running(): boolean { return this.timer != null; }

  public start(): void {
    this.stop(false);
    this.left = Math.max(1, Math.ceil(this.totalMs / this.tickMs));
    this.onTick(this.left);
    this.timer = setInterval(() => {
      this.left--;
      if (this.left <= 0) {
        this.stop(false);
        this.onTick(null);
        this.onFire();
      } else
        this.onTick(this.left);
    }, this.tickMs);
  }

  public stop(notify: boolean = true): void {
    if (this.timer) { clearInterval(this.timer); this.timer = null; }
    if (notify) this.onTick(null);
  }
}

/** condizioni in cui l'invio automatico puo' girare */
export interface AutoSendConditions {
  /** assistente acceso (modalita' Assistente) */
  enabled: boolean;
  /** c'e' del testo dettato nella bozza */
  hasText: boolean;
  /** la modale della chat e' aperta (c'e' il composer: si manda a mano) */
  modalOpen: boolean;
  /** l'assistente sta parlando (coerente con EchoGuard: niente conto alla rovescia) */
  assistantSpeaking: boolean;
  /** si attende la risposta del motore */
  waitingReply: boolean;
  /** l'utente sta ancora parlando (anteprima in corso) */
  userSpeaking: boolean;
  /** l'utente ha toccato il testo: resta manuale */
  hold: boolean;
}

/**
 * invio automatico a tempo con l'assistente acceso: il conto alla rovescia gira solo se tutte le condizioni valgono;
 * update(..., true) lo fa ripartire da capo (nuovo testo dettato), stop() lo ferma senza inviare (Annulla).
 */
export class AutoSendController {
  private countdown: AutoSendCountdown;

  constructor(onFire: () => void, onTick: (secondsLeft: number | null) => void = () => { },
              totalMs: number = ASSISTANT_AUTO_SEND_MS, tickMs: number = 1000) {
    this.countdown = new AutoSendCountdown(onFire, onTick, totalMs, tickMs);
  }

  public get running(): boolean { return this.countdown.running; }

  public update(c: AutoSendConditions, restart: boolean = false): void {
    if (restart) this.countdown.stop(false);
    const dovrebbe = c.enabled && c.hasText && !c.modalOpen && !c.assistantSpeaking && !c.waitingReply && !c.userSpeaking && !c.hold;
    if (dovrebbe && !this.countdown.running) this.countdown.start();
    else if (!dovrebbe && this.countdown.running) this.countdown.stop();
  }

  public stop(notify: boolean = true): void { this.countdown.stop(notify); }
}

/**
 * invio manuale dei comandi vocali (il testo resta in bozza nel riquadro con il pulsante Invia): in modalita' Assistente e'
 * SEMPRE manuale, indipendentemente dalla scelta salvata nel browser (che non viene modificata); fuori dall'assistente vale quella scelta.
 */
export function isManualSend(chatPreference: Pick<ChatPreferenceStateService, 'showAssistantToggle'>, speech: Pick<SpeechService, 'manualSend'>): boolean {
  return chatPreference.showAssistantToggle || speech.manualSend;
}
