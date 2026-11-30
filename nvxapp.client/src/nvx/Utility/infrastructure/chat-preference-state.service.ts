import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable, Subscription } from 'rxjs';
import { GenericRequest } from '../../ClientServer-Service/ModelsBase/generic-request';
import { ChatPreferenceService } from '../../ClientServer-Service/Infrastructure/ChatPreference/chat-preference.service';
import { ChatPreferenceGetInModel, MODALITA_CHAT_VOCE_DEFAULT, ModalitaChatVoce } from '../../ClientServer-Service/Infrastructure/ChatPreference/Models/chat-preference-model';
import { AuthService } from './auth.service';

/*
 Stato "Chat e voce" dell'utente collegato (ANALISI_INFRASTRUCTURE_CHAT_AI_ASSISTENTE.md, piano passo passo, passo 1).
   - modalita: preferenza salvata sul server (valore assente = Chat + vocale). Decide cosa mostra il FAB
     (showChat, showMicrophone, showAssistantToggle). Si rilegge quando cambiano utente o azienda del token: il primo token
     dopo il login non ha ancora l'azienda (arriva con UserLoad) e le risposte in ritardo di una richiesta superata si ignorano.
   - assistantActive: acceso/spento dell'assistente, NON e' una preferenza salvata: vale per la sessione, parte sempre
     spento (login, ricarica della pagina, cambio utente o azienda) e torna spento se la modalita' non e' "Assistente".
     I passi successivi dell'assistente si agganciano a assistantActive$.
*/
@Injectable({
  providedIn: 'root'
})
export class ChatPreferenceStateService {

  private readonly _mode$ = new BehaviorSubject<ModalitaChatVoce>(MODALITA_CHAT_VOCE_DEFAULT);
  private readonly _assistantActive$ = new BehaviorSubject<boolean>(false);

  /** chiave "utente|azienda" del token a cui si riferisce lo stato corrente */
  private currentKey: string | null = null;
  /** numero della richiesta di lettura piu' recente: vale solo l'ultima risposta */
  private requestSeq = 0;
  private requestSub: Subscription | null = null;

  constructor(private chatPreferenceService: ChatPreferenceService,
              private authService: AuthService) {
    this.authService.Token$.subscribe(token => this.onTokenChanged(token));
  }

  public get mode$(): Observable<ModalitaChatVoce> { return this._mode$.asObservable(); }
  public get mode(): ModalitaChatVoce { return this._mode$.getValue(); }

  public get assistantActive$(): Observable<boolean> { return this._assistantActive$.asObservable(); }
  public get assistantActive(): boolean { return this._assistantActive$.getValue(); }

  /** pulsante chat nel FAB: modalita' Chat o Chat + vocale */
  public get showChat(): boolean { return this.mode === ModalitaChatVoce.Chat || this.mode === ModalitaChatVoce.ChatVocale; }

  /** pulsante microfono nel FAB: solo Chat + vocale */
  public get showMicrophone(): boolean { return this.mode === ModalitaChatVoce.ChatVocale; }

  /** pulsante acceso/spento dell'assistente nel FAB: solo modalita' Assistente */
  public get showAssistantToggle(): boolean { return this.mode === ModalitaChatVoce.Assistente; }

  /** il pulsante di configurazione "Chat e voce" c'e' sempre, per gli utenti con login */
  public get showConfig(): boolean { return !!this.authService.Token; }

  /** nuova modalita' (dopo il salvataggio o la lettura): fuori da "Assistente" l'assistente si spegne */
  public setMode(mode: ModalitaChatVoce): void {
    this._mode$.next(mode);
    if (mode !== ModalitaChatVoce.Assistente)
      this._assistantActive$.next(false);
  }

  /** accende/spegne l'assistente; senza la modalita' "Assistente" resta spento */
  public setAssistantActive(active: boolean): void {
    this._assistantActive$.next(active && this.mode === ModalitaChatVoce.Assistente);
  }

  public toggleAssistant(): void {
    this.setAssistantActive(!this.assistantActive);
  }

  // ---------------------------------------------------------------------------

  private onTokenChanged(token: string | null): void {
    const key = this.keyOf(token);
    if (key === this.currentKey)
      return; // il token cambia a ogni risposta del server: utente e azienda no
    this.currentKey = key;

    // cambio di utente o azienda (o logout): l'assistente riparte spento
    this._assistantActive$.next(false);
    this.requestSeq++;
    this.requestSub?.unsubscribe();
    this.requestSub = null;

    if (key == null) {
      this._mode$.next(MODALITA_CHAT_VOCE_DEFAULT);
      return;
    }
    this.load();
  }

  private load(): void {
    const seq = ++this.requestSeq;
    this.requestSub?.unsubscribe();
    this.requestSub = this.chatPreferenceService.ChatPreferenceGet(new GenericRequest<ChatPreferenceGetInModel>(ChatPreferenceGetInModel)).subscribe({
      next: res => {
        if (seq !== this.requestSeq)
          return; // risposta di una richiesta superata
        this.setMode(res.success && res.data?.chatPreference ? res.data.chatPreference.modalita : MODALITA_CHAT_VOCE_DEFAULT);
      },
      error: () => {
        if (seq === this.requestSeq)
          this.setMode(MODALITA_CHAT_VOCE_DEFAULT);
      }
    });
  }

  // utente (claim "sub") e azienda (claim "company") letti dal payload del JWT, senza verificarlo: serve solo a capire se sono cambiati
  private keyOf(token: string | null): string | null {
    try {
      const payload = token?.split('.')[1];
      if (!payload)
        return null;
      const json = JSON.parse(atob(payload.replace(/-/g, '+').replace(/_/g, '/')));
      return json.sub ? `${json.sub}|${json.company ?? ''}` : null;
    }
    catch {
      return null;
    }
  }
}
