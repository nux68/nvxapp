import { EchoGuard } from './echo-guard';
import { Subject } from 'rxjs';

// riconoscimento e sintesi finti: nessun browser, nessun microfono
class FakeStt {
  readonly phrase$ = new Subject<string>();
  get Phrase$() { return this.phrase$.asObservable(); }
  suspended = false;
  suspendCalls = 0;
  resumeCalls = 0;
  suspend(): void { this.suspended = true; this.suspendCalls++; }
  resume(): void { this.suspended = false; this.resumeCalls++; }
  /** il browser sospeso non consegna nulla */
  hear(text: string): void { if (!this.suspended) this.phrase$.next(text); }
  /** frase consegnata comunque: la protezione dall'eco deve scartarla */
  hearEvenIfSuspended(text: string): void { this.phrase$.next(text); }
}

class FakeTts {
  isSpeaking = false;
  spokenText = '';
  readonly events$ = new Subject<{ type: 'start' | 'end' | 'error' }>();
  get Events$() { return this.events$.asObservable(); }
  speak(text: string): void { this.spokenText = text; }
  start(): void { this.isSpeaking = true; this.events$.next({ type: 'start' }); }
  end(): void { this.isSpeaking = false; this.events$.next({ type: 'end' }); }
}

describe('EchoGuard', () => {
  let stt: FakeStt;
  let tts: FakeTts;
  let guard: EchoGuard;
  let accepted: string[];

  beforeEach(() => {
    jasmine.clock().install();
    stt = new FakeStt();
    tts = new FakeTts();
    guard = new EchoGuard(stt, tts, 500);
    accepted = [];
    stt.Phrase$.subscribe(p => { if (guard.accept(p)) accepted.push(p); });
  });

  afterEach(() => {
    guard.dispose();
    jasmine.clock().uninstall();
  });

  it('ferma il riconoscimento (abort) mentre la voce parla e non consegna nessun comando', () => {
    tts.speak('Ho aperto la pagina delle richieste');
    tts.start();
    expect(stt.suspended).toBeTrue();
    expect(stt.suspendCalls).toBe(1);

    stt.hear('apri le ferie');                       // il browser sospeso non consegna
    stt.hearEvenIfSuspended('apri le ferie');        // consegna in ritardo: scartata dalla protezione
    expect(accepted).toEqual([]);
  });

  it('riprende solo dopo la fine della voce piu\' il margine', () => {
    tts.speak('Fatto');
    tts.start();
    tts.end();
    expect(stt.resumeCalls).toBe(0);

    jasmine.clock().tick(499);
    expect(stt.resumeCalls).toBe(0);
    stt.hearEvenIfSuspended('timbra Rossi alle nove');
    expect(accepted).toEqual([]);                    // ancora dentro il margine

    jasmine.clock().tick(2);
    expect(stt.resumeCalls).toBe(1);
    stt.hear('timbra Rossi alle nove');
    expect(accepted).toEqual(['timbra Rossi alle nove']);
  });

  it('un nuovo enunciato annulla la ripresa in attesa', () => {
    tts.speak('Prima frase');
    tts.start();
    tts.end();
    jasmine.clock().tick(300);
    tts.speak('Seconda frase');
    tts.start();
    jasmine.clock().tick(1000);
    expect(stt.resumeCalls).toBe(0);
    expect(stt.suspended).toBeTrue();
  });

  it('scarta per somiglianza un risultato che riprende le parole appena dette', () => {
    tts.speak('Hai dodici giorni di ferie residue, vuoi fare una richiesta?');
    tts.start();
    tts.end();
    jasmine.clock().tick(1000);                      // microfono di nuovo aperto

    stt.hear('hai dodici giorni di ferie residue');            // eco in ritardo
    stt.hear('Dodici giorni di FERIE residue vuoi fare');      // eco con altre maiuscole e un pezzo
    expect(accepted).toEqual([]);

    stt.hear('apri il cartellino di marzo');                   // comando vero
    expect(accepted).toEqual(['apri il cartellino di marzo']);
  });

  it('una risposta brevissima (si, no) non e\' mai eco', () => {
    tts.speak('Vuoi confermare? Si o no');
    tts.start();
    tts.end();
    jasmine.clock().tick(1000);
    stt.hear('sì');
    expect(accepted).toEqual(['sì']);
  });

  it('release riapre subito il microfono (interruzione da pulsante)', () => {
    tts.speak('Una risposta molto lunga');
    tts.start();
    guard.release();
    expect(stt.resumeCalls).toBe(1);
    expect(guard.isBlocking).toBeTrue();             // isSpeaking del fake e' ancora vero finche' non finisce
    tts.end();
    jasmine.clock().tick(600);
    expect(guard.isBlocking).toBeFalse();
  });
});
