import { Observable, Subscription } from 'rxjs';

/** quello che serve del riconoscimento vocale (SpeechService) */
export interface EchoGuardRecognizer {
  /** ferma il riconoscimento (abort) senza cambiare l'intenzione dell'utente (ascolto continuo acceso) */
  suspend(): void;
  /** riapre il riconoscimento se era in ascolto continuo */
  resume(): void;
}

/** quello che serve della sintesi vocale (SpeechOutputService) */
export interface EchoGuardSynthesizer {
  readonly isSpeaking: boolean;
  /** testo in pronuncia (pulito) */
  readonly spokenText: string;
  /** inizio e fine (anche errore o interruzione) della voce */
  readonly Events$: Observable<{ type: 'start' | 'end' | 'error' }>;
}

/*
 Protezione dall'eco: con i comandi vocali accesi il microfono sente la voce dell'assistente e la tratterebbe come
 un comando dell'utente.
 1. Mentre la sintesi parla (da "start" a "end", errore o cancel) il riconoscimento e' FERMO (abort) e i risultati
    che arrivassero lo stesso si scartano; riprende dopo la fine piu' un margine (ResumeMarginMs) e solo se
    l'utente era in ascolto continuo.
 2. Rete di sicurezza (accept): si scarta un risultato molto simile al testo pronunciato negli ultimi secondi.
 3. Interruzione: la voce del browser non si distingue dall'eco, quindi si interrompe col pulsante "premi per parlare":
    release() riapre subito il microfono.
*/
export class EchoGuard {

  /** attesa dopo la fine della voce prima di riaprire il microfono */
  public static ResumeMarginMs = 500;
  /** per quanto tempo il testo pronunciato conta per la somiglianza */
  public static RecentMs = 8000;

  private blocked = false;
  private resumeTimer: ReturnType<typeof setTimeout> | null = null;
  private recent: { words: string[], at: number }[] = [];
  private sub: Subscription;

  constructor(private stt: EchoGuardRecognizer,
              private tts: EchoGuardSynthesizer,
              public resumeMarginMs: number = EchoGuard.ResumeMarginMs) {
    this.sub = tts.Events$.subscribe(e => {
      if (e.type === 'start') this.block();
      else if (e.type === 'end' || e.type === 'error') this.scheduleResume();
    });
  }

  public dispose(): void {
    this.sub.unsubscribe();
    if (this.resumeTimer) clearTimeout(this.resumeTimer);
  }

  /** l'assistente sta parlando (o e' appena finito, entro il margine) */
  public get isBlocking(): boolean {
    return this.blocked || this.tts.isSpeaking;
  }

  /** la frase riconosciuta e' dell'utente (non eco) e si puo' trattare come comando */
  public accept(heard: string): boolean {
    if (this.isBlocking) return false;
    return !this.looksLikeEcho(heard);
  }

  /** riapre subito il microfono (interruzione voluta dall'utente con il pulsante) */
  public release(): void {
    if (this.resumeTimer) { clearTimeout(this.resumeTimer); this.resumeTimer = null; }
    this.blocked = false;
    this.stt.resume();
  }

  private block(): void {
    if (this.resumeTimer) { clearTimeout(this.resumeTimer); this.resumeTimer = null; }
    this.blocked = true;
    const words = EchoGuard.words(this.tts.spokenText);
    if (words.length) this.recent.push({ words, at: Date.now() });
    this.stt.suspend();
  }

  private scheduleResume(): void {
    if (this.resumeTimer) clearTimeout(this.resumeTimer);
    this.resumeTimer = setTimeout(() => {
      this.resumeTimer = null;
      this.blocked = false;
      this.stt.resume();
    }, this.resumeMarginMs);
  }

  // molto simile (minuscole, senza punteggiatura) a una parte del testo detto di recente; una risposta
  // brevissima ("si", "no", "alle 9") e' sempre dell'utente
  private looksLikeEcho(heard: string): boolean {
    const now = Date.now();
    this.recent = this.recent.filter(r => now - r.at < EchoGuard.RecentMs);
    const words = EchoGuard.words(heard);
    if (words.length <= 2) return false;
    return this.recent.some(r => {
      const spoken = ` ${r.words.join(' ')} `;
      if (spoken.includes(` ${words.join(' ')} `)) return true;
      const set = new Set(r.words);
      return words.filter(w => set.has(w)).length / words.length >= 0.8;
    });
  }

  public static words(text: string): string[] {
    return (text ?? '').toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g, '')
      .split(/[^a-z0-9]+/).filter(w => w.length > 1);
  }
}
