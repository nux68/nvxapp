import { AfterViewInit, Component, OnDestroy, OnInit, ViewChild, ElementRef, ChangeDetectorRef, ChangeDetectionStrategy, NgZone } from '@angular/core';
import { IonContent, IonModal, NavController, ToastController } from '@ionic/angular';
import { SpeechService } from '../../../../Utility/infrastructure/speech.service';
import { SpeechOutputService } from '../../../../Utility/infrastructure/speech-output.service';
import { ChatAIService } from '../../../../ClientServer-Service/Infrastructure/ChatAI/chat-ai.service';
import { GenericRequest } from '../../../../ClientServer-Service/ModelsBase/generic-request';
import { ChatAIInModel, ClientActionPayload, MenuPageModel } from '../../../../ClientServer-Service/Infrastructure/ChatAI/Models/chat-AI-model';
import { FabMenuService } from '../../../../Utility/infrastructure/fab-menu.service';
import { ThemeService } from '../../../../Utility/infrastructure/theme.service';
import { Language, LanguageService, SUPPORTED_LANGUAGES } from '../../../../Utility/infrastructure/language.service';
import { Router } from '@angular/router';
import { IonFab } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { MainMenuService } from '../../../../Utility/infrastructure/main-menu.service';
import { EchoGuard } from '../../../../Utility/infrastructure/echo-guard';
import { ChatPreferenceStateService } from '../../../../Utility/infrastructure/chat-preference-state.service';
import { noticePlacement, NoticePlacement } from '../../../../Utility/infrastructure/assistant-drag';
import { ASSISTANT_AUTO_SEND_MS, AutoSendController, autoSendEnabled, connectAssistantToVoice, isManualSend } from '../../../../Utility/infrastructure/assistant-voice-sync';
import { AccountService } from '../../../../ClientServer-Service/Infrastructure/Account/account.service';
import { UserLoadInModel } from '../../../../ClientServer-Service/Infrastructure/Account/Models/user-load-model';
import { UserDataAdditionalModel, UserNavigationService } from '../../../../Utility/infrastructure/user-navigation.service';
import { PeriodoElaborazioneService } from '../../../../Utility/infrastructure/periodo-elaborazione.service';

@Component({
  selector: 'app-fab-menu',
  templateUrl: './fab-menu.component.html',
  styleUrls: ['./fab-menu.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class FabMenuComponent implements OnInit, AfterViewInit, OnDestroy {

  // protezione dall'eco (unica, per i comandi vocali del FAB e per l'assistente, che li usa): mentre la voce
  // parla il microfono e' fermo e le frasi simili alla sua voce si scartano
  private echoGuard: EchoGuard | null = null;

  // -------------------------------------------------------------------------
  // Stato chat
  // -------------------------------------------------------------------------

  public messages: Array<{ sender: string; text: string; type?: string }> = [];
  public newMessage:    string  = '';
  public isChatLoading: boolean = false;
  public suggestions:   string[] = [];   // chip suggeriti dal server (es. "Sì", "No")

  // SessionId della conversazione corrente — null = nessuna sessione attiva
  private currentSessionId: string | null = null;

  // l'ultimo messaggio e' arrivato a voce: la risposta si pronuncia
  private lastInputVoice = false;

  // l'assistente ha fatto una domanda o chiede conferma: "annulla" detto a bozza vuota e' una risposta
  private pendingQuestion = false;

  // -------------------------------------------------------------------------
  // Bozza vocale (invio manuale): le frasi dettate si accodano e partono quando lo decide l'utente
  // (pulsante Invia o parola chiave "invia" alla fine della frase). Vedi ANALISI_INFRASTRUCTURE_INVIO_VOCALE_MANUALE
  // -------------------------------------------------------------------------

  public voiceDraft   = '';   // testo accumulato (modificabile a mano nel composer vocale)
  public voiceInterim = '';   // anteprima della frase in corso, solo da mostrare

  // -------------------------------------------------------------------------
  // Stato modale
  // -------------------------------------------------------------------------

  public isModalOpen = false;
  public modalType: string | null = null;

  // -------------------------------------------------------------------------
  // Avviso "comandi vocali disattivati" (disattivazione automatica per inattivita')
  // -------------------------------------------------------------------------

  public voiceOffNotice = false;   // avviso presente
  public voiceOffLeaving = false;  // dissolvenza in uscita in corso
  private voiceOffTimers: ReturnType<typeof setTimeout>[] = [];
  private audioCtx: AudioContext | null = null;

  // -------------------------------------------------------------------------
  // ViewChild
  // -------------------------------------------------------------------------

  @ViewChild('chatContainer', { static: false }) chatContainer!: ElementRef;
  @ViewChild(IonContent,      { static: false }) chatContent!: IonContent;
  @ViewChild('chatModal',     { static: true  }) chatModal!: IonModal;
  @ViewChild('fab',           { static: false }) fab: IonFab;

  // campo di testo della chat: il testo si legge fuori da Angular. Con ngModel ogni tasto aggiornava
  // tutta l'app, compresa la pagina sotto la chat (pesante su griglie come il piano ferie)
  private chatInputEl: (HTMLElement & { value?: string | null }) | null = null;

  @ViewChild('chatInput', { static: false, read: ElementRef })
  set chatInput(ref: ElementRef | undefined) {
    const el = ref?.nativeElement ?? null;
    if (el === this.chatInputEl) return;
    this.chatInputEl = el;
    if (el) {
      el.value = this.newMessage;
      this.zone.runOutsideAngular(() =>
        el.addEventListener('ionInput', (e: any) => this.onChatInput(e.detail?.value ?? el.value ?? '')));
    }
  }

  // campo della bozza vocale: come la chat, il testo modificato a mano si legge fuori da Angular
  private draftInputEl: (HTMLElement & { value?: string | null }) | null = null;

  @ViewChild('draftInput', { static: false, read: ElementRef })
  set draftInput(ref: ElementRef | undefined) {
    const el = ref?.nativeElement ?? null;
    if (el === this.draftInputEl) return;
    this.draftInputEl = el;
    if (el) {
      el.value = this.voiceDraft;
      this.zone.runOutsideAngular(() =>
        el.addEventListener('ionInput', (e: any) => this.onDraftInput(e.detail?.value ?? el.value ?? '')));
    }
  }

  // -------------------------------------------------------------------------
  // Constructor / lifecycle
  // -------------------------------------------------------------------------

  constructor(
    public  speechService: SpeechService,
    public  speechOutput:  SpeechOutputService,
    private chatAIService: ChatAIService,
    private cdRef:         ChangeDetectorRef,
    public  fabMenuService: FabMenuService,
    public  themeService:  ThemeService,
    public  languageService: LanguageService,
    private toastCtrl:     ToastController,
    private navCtrl:       NavController,
    private router:        Router,
    private transloco:     TranslocoService,
    private mainMenuService: MainMenuService,
    private zone:          NgZone,
    public  chatPreference: ChatPreferenceStateService,
    private accountService: AccountService,
    private userNavigationService: UserNavigationService,
    private periodoElaborazioneService: PeriodoElaborazioneService
  ) {
    this.fabMenuService.fabMenuItem$.subscribe(() => {
      if (this.fab) this.fab.close();
    });

    // apertura della chat richiesta da altre pagine (es. home)
    this.fabMenuService.openChat$.subscribe(() => {
      this.openModal('text');
      this.cdRef.markForCheck();
    });
  }

  ngOnInit() {
    // preferenza "Chat e voce" cambiata (o utente/azienda diversi): il FAB si aggiorna subito;
    // se il microfono sparisce mentre e' acceso, si spegne
    this.echoGuard = new EchoGuard(this.speechService, this.speechOutput);

    // assistente acceso = comandi vocali accesi (stessi oggetti: SpeechService, bozza con Invia, protezione dall'eco)
    connectAssistantToVoice(this.chatPreference, this.speechService);
    this.chatPreference.mode$.subscribe(() => this.cdRef.markForCheck());
    this.chatPreference.assistantActive$.subscribe(() => { this.updateAutoSend(); this.cdRef.markForCheck(); });

    this.speechService.Phrase$.subscribe(phrase => {
      // la voce dell'assistente captata dal microfono non e' un messaggio dell'utente
      if (!this.echoGuard!.accept(phrase)) return;
      // l'utente parla: la voce dell'assistente si interrompe
      this.speechOutput.cancel();
      this.onVoicePhrase(phrase);
      this.cdRef.detectChanges();
    });

    // anteprima della frase in corso (mentre l'assistente parla e' quasi sempre la sua eco: non si mostra)
    this.speechService.Interim$.subscribe(text => {
      const interim = this.speechOutput.isSpeaking ? '' : text;
      if (interim === this.voiceInterim) return;
      this.voiceInterim = interim;
      this.updateAutoSend();   // l'utente sta parlando: l'attesa si ferma, riparte con la frase definitiva
      this.cdRef.detectChanges();
    });

    this.speechService.VoiceCommandActive$.subscribe(active => {
      // comandi vocali spenti: anche la voce dell'assistente tace
      if (!active && !this.speechService.isPushToTalk) this.speechOutput.cancel();
      this.cdRef.detectChanges();
    });

    this.speechService.PushToTalk$.subscribe(() => this.cdRef.detectChanges());
    this.speechOutput.Speaking$.subscribe(() => { this.updateAutoSend(); this.cdRef.detectChanges(); });

    // il browser ha chiuso il riconoscimento vocale (inattivita'/errore): avviso con suono
    this.speechService.AutoDeactivated$.subscribe(() => {
      this.showVoiceOffNotice();
    });

    // icona del pulsante tema aggiornata anche quando il tema segue il sistema operativo
    this.themeService.isDark$.subscribe(() => {
      this.cdRef.markForCheck();
    });
  }

  ngOnDestroy() {
    this.autoSend.stop(false);
    this.echoGuard?.dispose();
  }

  ngAfterViewInit() {
    if (this.chatContainer) this.scrollToBottom();
  }

  // -------------------------------------------------------------------------
  // Invio messaggio testo
  // -------------------------------------------------------------------------

  sendMessage(byVoice: boolean = false) {
    const text = this.newMessage.trim();
    if (!text) return;

    this.lastInputVoice = byVoice;
    this.speechOutput.cancel();

    this.pushMessage('You', text);
    this.newMessage  = '';
    if (this.chatInputEl) this.chatInputEl.value = '';
    this.suggestions = [];   // nasconde i chip mentre si aspetta la risposta
    this.scrollToBottom();

    this.callServer(text);
  }

  // testo digitato (fuori da Angular): si aggiorna solo questo componente, e solo quando il campo
  // passa da vuoto a pieno o viceversa (abilitazione del pulsante di invio)
  private onChatInput(value: string) {
    const eraVuoto = !this.newMessage.trim();
    this.newMessage = value;
    if (eraVuoto !== !value.trim()) this.cdRef.detectChanges();
  }

  // -------------------------------------------------------------------------
  // Invio messaggio vocale
  // -------------------------------------------------------------------------

  sendVoiceMessage(message: string) {
    const text = message.trim();
    if (!text) return;

    this.lastInputVoice = true;

    this.pushMessage('You', text);
    this.suggestions = [];
    this.scrollToBottom();

    this.callServer(text);
  }

  // -------------------------------------------------------------------------
  // Click su un chip suggerito (es. "Sì" / "No")
  // -------------------------------------------------------------------------

  // byVoice: conferma automatica di un dialogo vocale (la risposta si pronuncia ancora)
  sendSuggestion(suggestion: string, byVoice: boolean = false) {
    this.newMessage = suggestion;
    this.sendMessage(byVoice);
  }

  // -------------------------------------------------------------------------
  // Chiamata al server
  // -------------------------------------------------------------------------

  private callServer(text: string) {
    const request = new GenericRequest<ChatAIInModel>(ChatAIInModel);
    request.data.request   = text;
    request.data.sessionId = this.currentSessionId ?? '';  // stringa vuota = nuova sessione
    request.data.currentRoute = this.router.url;            // pagina corrente: help contestuale
    request.data.menuPages = this.menuPages();               // voci del menu: navigazione anche dal titolo
    request.data.channel = this.lastInputVoice ? 'voice' : 'text'; // monitoraggio: testo o voce

    this.isChatLoading = true;

    this.chatAIService.SendMessage(request).subscribe({
      next: (res) => {
        this.isChatLoading = false;
        this.updateAutoSend();

        // Salva il sessionId restituito dal server per i turni successivi.
        // La sessione continua anche dopo un risultato: il server ricorda le ultime azioni
        // ("anche per Bianchi") e decide lui quando ripartire (reset, scadenza).
        if (res.data?.sessionId) {
          this.currentSessionId = res.data.sessionId;
        }

        // Navigazione lato client se il server restituisce un payload navigate
        const navigatePayload = res.data?.navigate
          ?? res.data?.actionResults?.find(r => r.navigate != null)?.navigate
          ?? null;

        // nel testo della navigazione il server mette la route ("/requestlistadmin"): si mostra e si
        // pronuncia il nome della voce di menu ("Richieste")
        const responce = this.withPageTitle(res.data?.responce ?? '', navigatePayload?.route);
        const speechText = this.withPageTitle(res.data?.speechText ?? '', navigatePayload?.route);

        // Mostra la risposta dell'assistente solo se non è vuota
        if (responce.trim().length > 0) {
          this.pushMessage('Assistant', responce, res.data?.responseType);
        }
        // domande al mese quasi finite (limite del piano)
        if (res.data?.aiNotice) {
          this.pushMessage('Assistant', res.data.aiNotice, 'info');
        }

        // Mostra i chip di suggerimento se presenti
        this.suggestions = res.data?.suggestions ?? [];
        if (navigatePayload?.route) {
          const navOptions = navigatePayload.state ? { state: navigatePayload.state } : {};
          if (this.isModalOpen) {
            this.chatModal.dismiss(null, 'navigate').then(() =>
              this.navCtrl.navigateForward(navigatePayload.route, navOptions)
            );
          } else {
            this.navCtrl.navigateForward(navigatePayload.route, navOptions);
          }
        }

        // Azione da eseguire nel client (cambio tema o lingua)
        const clientAction = res.data?.clientAction
          ?? res.data?.actionResults?.find(r => r.clientAction != null)?.clientAction
          ?? null;
        if (clientAction) {
          this.runClientAction(clientAction);
        }

        const responseType = res.data?.responseType ?? '';
        this.pendingQuestion = responseType === 'question' || responseType === 'confirmation';
        const autoConfirm = responseType === 'confirmation' && !!res.data?.autoConfirm;

        // risposta vocale (se il messaggio e' arrivato a voce): domanda, riepilogo in forma di frase o risultato.
        // La conferma automatica della navigazione non si annuncia: segue subito il risultato.
        if (this.lastInputVoice && !autoConfirm) {
          this.speechOutput.speak(speechText || responce);
        }

        // comando eseguito (anche solo in parte): la pagina corrente rilegge i dati
        if (responseType === 'result' || res.data?.actionResults?.some(r => r.success)) {
          this.fabMenuService.commandExecuted();
        }

        if (this.speechService.VoiceCommandActive) {
          if (!this.isModalOpen) {
            if (responseType === 'result' || responseType === 'error') {
              // Comando completato: mostra toast con la risposta dell'assistente
              this.toastCtrl.create({
                message:  responce,
                duration: 3000,
                position: 'bottom'
              }).then(t => t.present());
            } else if (autoConfirm) {
              // Modal chiusa + vocale + piano di sola navigazione: auto-conferma senza aprire la modal.
              // Usa il primo chip del server (conferma, gia' nella lingua dell'utente: "Sì"/"Yes");
              // il server accetta comunque le parole di conferma italiane e inglesi.
              const confirmText = res.data?.suggestions?.[0] ?? 'Sì';
              setTimeout(() => this.sendSuggestion(confirmText, true), 600);
            } else if (this.speechOutput.enabled) {
              // domanda o riepilogo da confermare: l'assistente lo dice e si risponde a voce
              // ("alle 9", "sì"), senza aprire la modal; il testo resta visibile in un avviso
              this.toastCtrl.create({
                message:  responce,
                duration: 10000,
                position: 'bottom'
              }).then(t => t.present());
            } else {
              // browser senza sintesi vocale o risposte vocali spente: l'utente vede la domanda
              // o il riepilogo nella modal e risponde (anche a voce)
              this.openModal('vocal');
            }
          }
          // Modal aperta: l'utente vede il riepilogo e deve confermare manualmente
        }

        this.cdRef.detectChanges();
        this.scrollToBottom();
      },
      error: () => {
        this.isChatLoading = false;
        this.updateAutoSend();
        this.pushMessage('Assistant', this.transloco.translate('components.fabMenu.serverError'), 'error');
        this.currentSessionId = null;
        this.pendingQuestion  = false;
        this.cdRef.detectChanges();
        this.scrollToBottom();
      }
    });
  }

  // -------------------------------------------------------------------------
  // Helper messaggi
  // -------------------------------------------------------------------------

  private pushMessage(sender: string, text: string, type: string = '') {
    this.messages.push({ sender, text, type });
  }

  // voci del menu che l'utente vede, nella sua lingua ("vai a tabelle": il server trova /crmparlist dal titolo)
  private menuPages(): MenuPageModel[] {
    return this.mainMenuService.VociNavigabili.map(v => ({
      title:   this.transloco.translate(v.title.trim()),
      route:   v.url,
      section: v.section ? this.transloco.translate(v.section.trim()) : ''
    }));
  }

  // route della pagina nel testo -> nome della voce di menu nella lingua dell'utente (route non nel menu: invariato)
  private withPageTitle(text: string, route: string | null | undefined): string {
    if (!text || !route) return text;
    const title = this.mainMenuService.TitoloPagina(route);
    return title ? text.split(route).join(this.transloco.translate(title)) : text;
  }

  // Converte \n in <br> per la visualizzazione HTML nel template
  // testo dell'assistente: a capo e **grassetto** (titoli delle sezioni dell'help); l'HTML del testo non si interpreta
  formatText(text: string): string {
    return (text ?? '')
      .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
      .replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>')
      .replace(/\n/g, '<br>');
  }

  // -------------------------------------------------------------------------
  // Scroll
  // -------------------------------------------------------------------------

  scrollToBottom() {
    setTimeout(() => {
      this.chatContent?.scrollToBottom(300);
    }, 100);
  }

  // -------------------------------------------------------------------------
  // Modale
  // -------------------------------------------------------------------------

  openModal(type: string) {
    this.modalType   = type;
    this.isModalOpen = true;
    this.updateAutoSend();
    this.scrollToBottom();
  }

  cancelChat() {
    this.chatModal.dismiss(null, 'cancel');
  }

  onWillDismissChat(event: any) {
    this.isModalOpen      = false;
    this.updateAutoSend();
    this.modalType        = null;
    this.currentSessionId = null;   // reset sessione alla chiusura del modale
    this.suggestions      = [];
    this.pendingQuestion  = false;
    // chiusura decisa dall'utente: la bozza non inviata si scarta. Chiusura per navigazione (risposta del
    // server): si tiene quello che l'utente ha dettato nel frattempo
    if (event?.detail?.role !== 'navigate') this.setDraft('');
    // i comandi vocali rimangono attivi anche dopo la chiusura del modale
  }

  // -------------------------------------------------------------------------
  // Azioni client richieste dalla chat
  // -------------------------------------------------------------------------

  private runClientAction(action: ClientActionPayload) {
    if (action.action === 'theme') {
      // "dark" / "light" impostano il tema richiesto, "toggle" lo alterna
      const dark = action.value === 'dark' ? true : action.value === 'light' ? false : !this.themeService.isDark;
      if (dark !== this.themeService.isDark) {
        this.themeService.toggle();
      }
    } else if (action.action === 'language' && (SUPPORTED_LANGUAGES as readonly string[]).includes(action.value)) {
      // il cambio di lingua ricarica la pagina: si lascia il tempo di leggere la risposta
      setTimeout(() => this.languageService.setLanguage(action.value as Language), 1500);
    } else if (action.action === 'impersonate' && action.value) {
      this.impersona(action.value);
    } else if (action.action === 'returnToAdmin') {
      this.tornaAdAdmin();
    } else if (action.action === 'processingPeriod' && /^\d{4}-\d{2}$/.test(action.value)) {
      // "imposta il periodo di elaborazione a ...": come il widget della dashboard
      const [anno, mese] = action.value.split('-').map(Number);
      this.periodoElaborazioneService.Imposta(anno, mese);
    }
  }

  // "torna ad admin": come la barra "torna indietro" in alto, torna all'utente del login (il primo della cronologia)
  // e alla pagina da cui si era partiti
  private tornaAdAdmin() {
    const login = this.userNavigationService.userCronology?.[0]?.userData?.id;
    if (!login || !this.userNavigationService.UserCanGoBack)
      return;
    const vai = () => this.userNavigationService.UserGoTo(login);
    if (this.isModalOpen)
      this.chatModal.dismiss(null, 'navigate').then(vai);
    else
      vai();
  }

  // "impersona <dipendente>": come il pulsante "Impersona" delle liste utenti. Il server (UserLoad) controlla di nuovo
  // che l'utente del login possa lavorare come lui; "torna indietro" riporta alla pagina da cui si e' partiti
  private impersona(idUser: string) {
    const request = new GenericRequest<UserLoadInModel>(UserLoadInModel);
    request.data.id = idUser;
    const paginaDiPartenza = this.router.url || '/home';
    this.accountService.UserLoad(request).subscribe(usl => {
      if (!usl.success || !usl.data?.userData)
        return;
      const userDataAdditional = new UserDataAdditionalModel();
      userDataAdditional.gotoBackPage = paginaDiPartenza;
      this.userNavigationService.UserPush(usl.data.userData, userDataAdditional);
      const vai = () => this.navCtrl.navigateForward('/home');
      if (this.isModalOpen)
        this.chatModal.dismiss(null, 'navigate').then(vai);
      else
        vai();
    });
  }

  // -------------------------------------------------------------------------
  // Comandi vocali
  // -------------------------------------------------------------------------

  /** il FAB ha almeno una voce: chat, microfono, tasto dell'assistente o un'azione della pagina */
  get haVoci(): boolean {
    return this.chatPreference.showChat || this.chatPreference.showMicrophone || this.chatPreference.showAssistantToggle
      || (this.fabMenuService.fabMenuItem?.length ?? 0) > 0;
  }

  toggleVoiceCommand() {
    this.speechService.VoiceCommandActive = !this.speechService.VoiceCommandActive;
  }

  // "tieni premuto per parlare" (alternativa all'ascolto continuo)
  startPushToTalk(event: Event) {
    event.preventDefault();
    // interruzione con il pulsante (a voce non si distingue dall'eco): ferma la voce e riapre subito il microfono
    this.speechOutput.cancel();
    this.echoGuard?.release();
    this.speechService.startPushToTalk();
  }

  stopPushToTalk() {
    this.speechService.stopPushToTalk();
  }

  // invio manuale (bozza) / automatico (ogni frase parte da sola); scelta salvata nel browser
  // invio manuale (testo nel riquadro con il pulsante Invia): in modalita' Assistente sempre, altrimenti secondo la scelta
  // dell'utente (salvata nel browser, che l'assistente non modifica)
  get manualSendEffective(): boolean {
    return isManualSend(this.chatPreference, this.speechService);
  }

  toggleSendMode() {
    this.speechService.manualSend = !this.speechService.manualSend;
  }

  // -------------------------------------------------------------------------
  // Bozza vocale
  // -------------------------------------------------------------------------

  // frase riconosciuta: in automatico si invia; in manuale si accoda alla bozza o la invia/svuota
  private onVoicePhrase(phrase: string) {
    if (!this.manualSendEffective) {
      this.sendVoiceMessage(phrase);
      return;
    }

    const parsed = this.parseVoicePhrase(phrase);
    const draft = this.voiceDraft.trim();

    if (parsed.cancel) {
      if (draft) this.setDraft('');
      // bozza vuota e domanda in sospeso: "annulla" e' la risposta all'assistente
      else if (this.pendingQuestion) this.sendVoiceMessage(phrase);
      return;
    }

    // risposta breve a una domanda: uguale a un chip suggerito ("sì", "no") e nulla in bozza, parte subito
    if (!draft && parsed.text && this.matchesSuggestion(parsed.text)) {
      this.sendVoiceMessage(parsed.text);
      return;
    }

    const next = this.joinDraft(draft, parsed.text);
    if (parsed.send) {
      this.setDraft('');
      if (next) this.sendVoiceMessage(next);
      return;
    }
    this.setDraft(next);
  }

  // pulsante Invia (composer vocale o riquadro con la modale chiusa)
  sendVoiceDraft() {
    // la frase in attesa della pausa entra subito nella bozza (o la invia, se finisce con "invia")
    this.speechService.flushPending();
    const text = this.voiceDraft.trim();
    this.setDraft('');
    if (text) {
      this.speechOutput.cancel();
      this.sendVoiceMessage(text);
    }
    this.cdRef.detectChanges();
  }

  clearVoiceDraft() {
    this.speechService.flushPending();
    this.setDraft('');
    this.cdRef.detectChanges();
  }

  private setDraft(text: string) {
    this.voiceDraft = text;
    if (this.draftInputEl) this.draftInputEl.value = text;
    if (!text.trim()) this.autoSendHold = false;   // bozza vuota: si riparte da capo
    this.updateAutoSend(true);                     // nuovo testo: l'attesa riparte da capo
  }

  // -------------------------------------------------------------------------
  // Invio automatico a tempo (solo con l'assistente acceso)
  // -------------------------------------------------------------------------

  /** attesa (ms) prima dell'invio automatico: costante unica ASSISTANT_AUTO_SEND_MS (assistant-voice-sync.ts) */
  public readonly autoSendMs = ASSISTANT_AUTO_SEND_MS;
  /** secondi rimasti (null = nessun conto alla rovescia in corso) */
  public autoSendLeft: number | null = null;
  /** quota di attesa rimasta (1 -> 0) per la barra del riquadro e l'anello del personaggio; null = nessun conto alla rovescia */
  public autoSendProgress: number | null = null;
  /** l'utente ha toccato/modificato il testo: l'invio automatico si ferma e resta manuale finche' la bozza non si svuota */
  private autoSendHold = false;

  private readonly autoSend = new AutoSendController(
    () => { this.sendVoiceDraft(); },
    left => { this.autoSendLeft = left; this.cdRef.markForCheck(); },
    ASSISTANT_AUTO_SEND_MS, 1000,
    remaining => { this.autoSendProgress = remaining; this.cdRef.markForCheck(); },
    // movimento ridotto: la progressione avanza a scatti di un secondo, senza transizioni
    !(typeof window !== 'undefined' && window.matchMedia?.('(prefers-reduced-motion: reduce)').matches));

  private get autoSendSecondsMax(): number { return Math.ceil(ASSISTANT_AUTO_SEND_MS / 1000); }
  get autoSendSeconds(): number { return this.autoSendSecondsMax; }

  /** riquadro in modalita' assistente: Annulla e Invia con conto alla rovescia */
  get autoSendMode(): boolean { return autoSendEnabled(this.chatPreference); }

  // il conto alla rovescia gira solo se: assistente acceso, c'e' testo, il riquadro e' quello a modale chiusa, nessuno sta parlando
  // (ne' l'assistente, ne' l'utente), nessuna risposta in attesa, e l'utente non ha toccato il testo
  private updateAutoSend(restart: boolean = false): void {
    this.autoSend.update({
      enabled: this.autoSendMode, hasText: !!this.voiceDraft.trim(), modalOpen: this.isModalOpen,
      assistantSpeaking: this.speechOutput.isSpeaking, waitingReply: this.isChatLoading,
      userSpeaking: !!this.voiceInterim, hold: this.autoSendHold
    }, restart);
  }

  // bozza modificata a mano (fuori da Angular): si aggiorna solo quando passa da vuota a piena o viceversa
  private onDraftInput(value: string) {
    const eraVuota = !this.voiceDraft.trim();
    this.voiceDraft = value;
    this.autoSendHold = true;   // il testo e' stato modificato a mano: niente invio automatico
    this.updateAutoSend();
    if (eraVuota !== !value.trim()) this.cdRef.detectChanges();
  }

  // frasi separate da un punto: il server le legge come comandi distinti (piano con piu' azioni)
  private joinDraft(draft: string, text: string): string {
    if (!text) return draft;
    if (!draft) return text;
    return draft + (/[.!?;,]$/.test(draft) ? ' ' : '. ') + text;
  }

  // "annulla" / "cancella" detta da sola; "invia" / "esegui" / "vai" alla fine della frase (tolta dal testo)
  private parseVoicePhrase(phrase: string): { text: string; send: boolean; cancel: boolean } {
    const text = phrase.trim();
    if (this.voiceWords('components.fabMenu.voiceCancelWords').includes(this.normalizeVoice(text)))
      return { text: '', send: false, cancel: true };

    const words = text.split(/\s+/);
    if (this.voiceWords('components.fabMenu.voiceSendWords').includes(this.normalizeVoice(words[words.length - 1] ?? ''))) {
      words.pop();
      const rest = words.join(' ')
        .replace(/[\s.,;:!?]+$/, '')
        .replace(/\s+(e|ed|poi|and|then)$/i, '')   // congiunzione rimasta in fondo ("... e invia")
        .replace(/^(e|ed|poi|and|then)$/i, '');
      return { text: rest, send: true, cancel: false };
    }
    return { text, send: false, cancel: false };
  }

  private matchesSuggestion(text: string): boolean {
    const t = this.normalizeVoice(text);
    return !!t && this.suggestions.some(s => this.normalizeVoice(s) === t);
  }

  // parole chiave nella lingua dell'interfaccia (la stessa del riconoscimento), separate da "|"
  private voiceWords(key: string): string[] {
    return this.transloco.translate(key).split('|').map(w => this.normalizeVoice(w)).filter(w => !!w);
  }

  // minuscolo, senza accenti e punteggiatura: "Sì!" -> "si"
  private normalizeVoice(text: string): string {
    return (text ?? '').toLowerCase()
      .normalize('NFD').replace(/[\u0300-\u036f]/g, '')
      .replace(/[.,;:!?¡¿"«»“”]/g, ' ')
      .replace(/\s+/g, ' ')
      .trim();
  }

  // risposte vocali attive / disattivate (scelta salvata nel browser)
  toggleVoiceReply() {
    this.speechOutput.enabled = !this.speechOutput.enabled;
  }

  stopSpeaking() {
    this.speechOutput.cancel();
  }

  // Chiamato dal FAB mic: se voice attivo lo ferma, altrimenti apre la chat vocale (mic da avviare manualmente)
  // posizione del personaggio (null = non visibile): il riquadro del testo dettato si apre vicino a lui
  public assistantPos: { x: number; y: number; size: number } | null = null;

  onAssistantPosition(pos: { x: number; y: number; size: number } | null) {
    this.assistantPos = pos;
    this.cdRef.markForCheck();
  }

  get noticeNearAssistant(): boolean {
    return this.chatPreference.showAssistantToggle && this.assistantPos != null;
  }

  get noticeStyle(): NoticePlacement | null {
    return this.noticeNearAssistant && this.assistantPos
      ? noticePlacement(this.assistantPos, window.innerWidth, window.innerHeight)
      : null;
  }

  toggleVocalFromFab() {
    if (this.speechService.VoiceCommandActive) {
      this.speechService.stop();
    } else {
      this.openModal('vocal');
    }
  }

  // -------------------------------------------------------------------------
  // Avviso di disattivazione automatica dei comandi vocali
  // -------------------------------------------------------------------------

  private showVoiceOffNotice() {
    this.voiceOffTimers.forEach(t => clearTimeout(t));
    this.voiceOffNotice = true;
    this.voiceOffLeaving = false;
    this.cdRef.detectChanges();
    this.playVoiceOffSound();

    // dopo qualche secondo scompare in dissolvenza
    this.voiceOffTimers = [setTimeout(() => this.hideVoiceOffNotice(), 5000)];
  }

  hideVoiceOffNotice() {
    this.voiceOffTimers.forEach(t => clearTimeout(t));
    this.voiceOffLeaving = true;
    this.cdRef.detectChanges();
    this.voiceOffTimers = [setTimeout(() => {
      this.voiceOffNotice = false;
      this.voiceOffLeaving = false;
      this.cdRef.detectChanges();
    }, 400)];   // durata dell'animazione di uscita (fab-menu.component.scss)
  }

  reactivateVoiceCommand() {
    this.hideVoiceOffNotice();
    this.speechService.VoiceCommandActive = true;
  }

  // due note discendenti (Mi5 -> Si4) generate con Web Audio, senza file audio
  private playVoiceOffSound() {
    try {
      const Ctx = window.AudioContext || (window as any).webkitAudioContext;
      if (!Ctx) return;
      this.audioCtx ??= new Ctx();
      const ctx = this.audioCtx!;
      if (ctx.state === 'suspended') ctx.resume();

      const note = (freq: number, start: number, durata: number) => {
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();
        osc.type = 'sine';
        osc.frequency.value = freq;
        const t0 = ctx.currentTime + start;
        gain.gain.setValueAtTime(0.0001, t0);
        gain.gain.exponentialRampToValueAtTime(0.18, t0 + 0.02);
        gain.gain.exponentialRampToValueAtTime(0.0001, t0 + durata);
        osc.connect(gain).connect(ctx.destination);
        osc.start(t0);
        osc.stop(t0 + durata + 0.05);
      };
      note(659.25, 0, 0.22);     // Mi5
      note(493.88, 0.16, 0.35);  // Si4
    } catch {
      // audio non disponibile: resta l'avviso visivo
    }
  }

}
