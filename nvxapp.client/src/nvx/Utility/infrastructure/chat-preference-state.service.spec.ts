import { TestBed } from '@angular/core/testing';
import { BehaviorSubject, Subject, of } from 'rxjs';
import { ChatPreferenceStateService } from './chat-preference-state.service';
import { AuthService } from './auth.service';
import { ChatPreferenceService } from '../../ClientServer-Service/Infrastructure/ChatPreference/chat-preference.service';
import { ModalitaChatVoce } from '../../ClientServer-Service/Infrastructure/ChatPreference/Models/chat-preference-model';

// JWT finto: serve solo il payload (utente "sub" e azienda "company")
function jwt(sub: string, company = ''): string {
  return 'x.' + btoa(JSON.stringify({ sub, company })) + '.y';
}

function risposta(modalita: ModalitaChatVoce) {
  return { success: true, data: { chatPreference: { modalita } } } as any;
}

describe('ChatPreferenceStateService', () => {
  let token$: BehaviorSubject<string | null>;
  let auth: { Token$: any, Token: string | null };
  let api: { ChatPreferenceGet: jasmine.Spy };
  let service: ChatPreferenceStateService;

  function crea(get: () => any) {
    token$ = new BehaviorSubject<string | null>(null);
    auth = { Token$: token$.asObservable(), get Token() { return token$.getValue(); } } as any;
    api = { ChatPreferenceGet: jasmine.createSpy('get').and.callFake(get) };
    TestBed.configureTestingModule({
      providers: [
        { provide: AuthService, useValue: auth },
        { provide: ChatPreferenceService, useValue: api },
      ]
    });
    service = TestBed.inject(ChatPreferenceStateService);
  }

  it('senza scelta salvata vale Chat + vocale: chat e microfono visibili, assistente spento', () => {
    crea(() => of(risposta(ModalitaChatVoce.ChatVocale)));
    expect(service.mode).toBe(ModalitaChatVoce.ChatVocale);
    expect(service.showChat).toBeTrue();
    expect(service.showMicrophone).toBeTrue();
    expect(service.showAssistantToggle).toBeFalse();
    expect(service.assistantActive).toBeFalse();
  });

  it('mostra i pulsanti secondo la modalita', () => {
    crea(() => of(risposta(ModalitaChatVoce.ChatVocale)));
    const attesi: [ModalitaChatVoce, boolean, boolean, boolean][] = [
      [ModalitaChatVoce.Nessuna, false, false, false],
      [ModalitaChatVoce.Chat, true, false, false],
      [ModalitaChatVoce.ChatVocale, true, true, false],
      [ModalitaChatVoce.Assistente, false, false, true],
    ];
    for (const [m, chat, mic, assistente] of attesi) {
      service.setMode(m);
      expect(service.showChat).withContext('chat ' + m).toBe(chat);
      expect(service.showMicrophone).withContext('mic ' + m).toBe(mic);
      expect(service.showAssistantToggle).withContext('assistente ' + m).toBe(assistente);
    }
  });

  it('il pulsante di configurazione dipende dal login', () => {
    crea(() => of(risposta(ModalitaChatVoce.Nessuna)));
    expect(service.showConfig).toBeFalse();
    token$.next(jwt('u1'));
    expect(service.showConfig).toBeTrue();
    service.setMode(ModalitaChatVoce.Nessuna);
    expect(service.showConfig).toBeTrue();
  });

  it('al login legge la preferenza dal server', () => {
    crea(() => of(risposta(ModalitaChatVoce.Chat)));
    token$.next(jwt('u1'));
    expect(api.ChatPreferenceGet).toHaveBeenCalledTimes(1);
    expect(service.mode).toBe(ModalitaChatVoce.Chat);
  });

  it('assistente: parte spento, si accende solo in modalita Assistente', () => {
    crea(() => of(risposta(ModalitaChatVoce.ChatVocale)));
    service.setAssistantActive(true);
    expect(service.assistantActive).toBeFalse();
    service.setMode(ModalitaChatVoce.Assistente);
    expect(service.assistantActive).toBeFalse();
    service.toggleAssistant();
    expect(service.assistantActive).toBeTrue();
    service.toggleAssistant();
    expect(service.assistantActive).toBeFalse();
  });

  it('assistente: cambiando modalita torna spento', () => {
    crea(() => of(risposta(ModalitaChatVoce.ChatVocale)));
    service.setMode(ModalitaChatVoce.Assistente);
    service.setAssistantActive(true);
    service.setMode(ModalitaChatVoce.Chat);
    expect(service.assistantActive).toBeFalse();
    service.setMode(ModalitaChatVoce.Assistente);
    expect(service.assistantActive).toBeFalse();
  });

  it('assistente: logout e cambio di utente o azienda lo spengono; il token che cambia soltanto no', () => {
    crea(() => of(risposta(ModalitaChatVoce.Assistente)));
    token$.next(jwt('u1'));
    service.setAssistantActive(true);
    expect(service.assistantActive).toBeTrue();

    token$.next(jwt('u1') + ''); // stesso utente e azienda: nessun reset
    expect(service.assistantActive).toBeTrue();

    token$.next(jwt('u1', '5')); // arriva l'azienda (UserLoad): nuova lettura e spento
    expect(service.assistantActive).toBeFalse();
    expect(api.ChatPreferenceGet).toHaveBeenCalledTimes(2);

    service.setAssistantActive(true);
    token$.next(jwt('u2', '5')); // altro utente
    expect(service.assistantActive).toBeFalse();

    service.setAssistantActive(true);
    token$.next(null); // logout
    expect(service.assistantActive).toBeFalse();
    expect(service.mode).toBe(ModalitaChatVoce.ChatVocale);
  });

  it('vale solo l ultima risposta', () => {
    const prima = new Subject<any>();
    const seconda = new Subject<any>();
    const code = [prima, seconda];
    crea(() => code.shift()!.asObservable());
    token$.next(jwt('u1'));
    token$.next(jwt('u1', '5'));
    prima.next(risposta(ModalitaChatVoce.Nessuna)); // in ritardo, superata
    expect(service.mode).toBe(ModalitaChatVoce.ChatVocale);
    seconda.next(risposta(ModalitaChatVoce.Chat));
    expect(service.mode).toBe(ModalitaChatVoce.Chat);
  });
});
