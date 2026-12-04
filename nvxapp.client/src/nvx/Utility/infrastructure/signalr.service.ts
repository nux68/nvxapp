import { Injectable, NgZone } from '@angular/core';
import { IS_BROWSER } from './platform';
import * as signalR from '@microsoft/signalr';
import { Observable, ReplaySubject, Subject } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';


@Injectable({
  providedIn: 'root'
})
export class SignalrService {

  // ReplaySubject(1): gli subscriber tardivi ricevono l'ultimo stato,
  // ma al contrario di BehaviorSubject non ri-emette ai subscriber già attivi
  // quando SignalR riconnette (evita handler duplicati in app.component.ts).
  private _isConnect$ = new ReplaySubject<boolean>(1);
  private _alreadySubscribed = false;
  public get IsConnect$(): Observable<boolean> {
    return this._isConnect$.asObservable();
  }


  private hubConnection!: signalR.HubConnection;
  private eventSubjects: Map<string, Subject<any>> = new Map();

  // utente del token con cui e' aperta la connessione (claim "sub"): le notifiche mirate (Clients.User) vanno a lui
  private connectedUserId: string | null = null;

  /*
   Ricollegamento: se la connessione cade e i tentativi automatici di SignalR non bastano (server riavviato, telefono in
   standby, rete assente) si riprova a intervalli crescenti (2, 5, 10, 20, 30 secondi, poi ogni 30) finche' c'e' un
   utente collegato; al ritorno in primo piano e al ritorno della rete si riprova subito. Prima un avvio fallito non
   riprovava piu': fine dei job, notifiche e ricarica delle pagine non arrivavano fino al login successivo.
  */
  private static readonly AttesaTentativi = [2000, 5000, 10000, 20000, 30000];
  private tentativo = 0;
  private timerTentativo: any = null;

  constructor(private authService: AuthService,
              private ngZone: NgZone) {
    this.authService.Token$.subscribe(token => this.onTokenChanged(token));
    if (!IS_BROWSER) return; // prerender (fase F3 SEO): niente eventi del browser
    document.addEventListener('visibilitychange', () => { if (document.visibilityState === 'visible') this.ricollegaSubito(); });
    window.addEventListener('online', () => this.ricollegaSubito());
  }

  /** connessione caduta (o mai partita) con un utente collegato: nuovo tentativo subito */
  private ricollegaSubito(): void {
    if (this.authService.Token == null || !this.hubConnection)
      return;
    if (this.hubConnection.state !== signalR.HubConnectionState.Disconnected)
      return;
    clearTimeout(this.timerTentativo);
    this.timerTentativo = null;
    this.startConnection();
  }

  private programmaTentativo(): void {
    if (this.timerTentativo || this.authService.Token == null)
      return;
    const attesa = SignalrService.AttesaTentativi[Math.min(this.tentativo, SignalrService.AttesaTentativi.length - 1)];
    this.tentativo++;
    this.timerTentativo = setTimeout(() => {
      this.timerTentativo = null;
      if (this.authService.Token != null)
        this.startConnection();
    }, attesa);
  }

  public startConnection() {
    if (this.hubConnection && (this.hubConnection.state === signalR.HubConnectionState.Connected ||
                               this.hubConnection.state === signalR.HubConnectionState.Connecting ||
                               this.hubConnection.state === signalR.HubConnectionState.Reconnecting)) {
      return; // Connessione già attiva (o in corso): non se ne apre una seconda
    }
    

    var hubUrl = environment.remoteData.signalrUri + 'chathub';

    this.hubConnection = new signalR.HubConnectionBuilder()
      //.withUrl(hubUrl)
      .withUrl(hubUrl, {
        accessTokenFactory: async () => {
          const token = this.authService.Token;
          console.log("Token inviato a SignalR:", token);
          return token;
        }
      })
      .configureLogging(signalR.LogLevel.Warning)  // Trace genera log per ogni frame WebSocket (inclusi ping) causando change-detection inattesi
      .withAutomaticReconnect()
      .build();

    // ogni connessione e' un oggetto nuovo (dopo disconnessione, nuovo login o aggiornamento del token):
    // gli eventi gia' sottoscritti con on() vanno riattaccati, altrimenti le notifiche non arrivano piu'
    this.eventSubjects.forEach((_, eventName) => this.attachHandler(eventName));

    // l'avvio parte dopo 100 ms: se nel frattempo e' stata creata un'altra connessione (due cambi di utente o due
    // tentativi ravvicinati) parte solo l'ultima. Prima entrambi i timer avviavano la stessa connessione e il secondo
    // falliva con "Cannot start a HubConnection that is not in the 'Disconnected' state"
    const daAvviare = this.hubConnection;
    setTimeout(() => {
      if (daAvviare !== this.hubConnection || daAvviare.state !== signalR.HubConnectionState.Disconnected)
        return;

      daAvviare.start()
        .then(res => {
          this.tentativo = 0;
          this.ngZone.run(() => {
            if (!this._alreadySubscribed) {
              this._alreadySubscribed = true;
              this._isConnect$.next(true);
            }
          });
          console.log('✅ SignalR connesso');
        })
        .catch(err => {
          console.error('❌ Errore connessione SignalR:', err);
          this.programmaTentativo();
        });

    }, 100); // Ritardo di 5 secondi

    

    // dopo i tentativi automatici falliti: si continua a riprovare (programmaTentativo)
    const connessione = this.hubConnection;
    this.hubConnection.onclose(() => {
      if (connessione !== this.hubConnection)
        return;   // connessione gia' sostituita (restartConnection)
      console.log('? Connessione persa, tentando riconnessione...');
      this.programmaTentativo();
    });


  }

  public restartConnection() {
    if (this.hubConnection) {
      this.hubConnection.stop()
        .then(() => {
          console.log('⚠️ Connessione interrotta per aggiornare il token.');
          this.startConnection(); // Avvia nuovamente la connessione
        })
        .catch(err => console.error('❌ Errore durante la disconnessione:', err));
    }
  }

  // ?? Metodo per iscriversi a un evento generico
  on(eventName: string) {
    if (!this.eventSubjects.has(eventName)) {
      this.eventSubjects.set(eventName, new Subject<any>());
      this.attachHandler(eventName);
    }
    return this.eventSubjects.get(eventName)!.asObservable();
  }

  // collega l'evento alla connessione corrente (una sola volta per connessione)
  private attachHandler(eventName: string) {
    if (!this.hubConnection) return; // si collega quando la connessione viene creata
    this.hubConnection.off(eventName);
    this.hubConnection.on(eventName, (data: any) => {
      // Esegui il callback dentro NgZone: SignalR gira fuori dalla zona Angular
      // e senza questo ogni messaggio causa una change-detection spuria che può
      // far ripartire la pagina corrente dall'inizio.
      this.ngZone.run(() => {
        this.eventSubjects.get(eventName)?.next(data);
      });
    });
  }

  // ?? Metodo per inviare un messaggio/evento generico
  send(eventName: string, data: any) {

    const token = this.authService.Token

    this.hubConnection.invoke(eventName, token,data)
      .catch(err => console.error(`? Errore invio evento ${eventName}:`, err));
  }

  /*
   Il token cambia a ogni risposta del server, ma cambia utente solo con l'impersonificazione (o tornando indietro).
   L'hub conosce l'utente dal token usato all'apertura della connessione: se l'utente cambia si riapre la connessione,
   altrimenti le notifiche mirate all'utente impersonato (ticket, job) arriverebbero ancora a quello del login.
  */
  private onTokenChanged(token: string | null): void {
    const userId = this.userIdOf(token);
    // al logout il token si svuota: si tiene l'ultimo utente, cosi' un nuovo login con un altro utente riapre la connessione
    if (userId == null)
      return;

    const cambiato = this.connectedUserId != null && userId !== this.connectedUserId;
    this.connectedUserId = userId;

    if (cambiato && this.hubConnection && this.hubConnection.state !== signalR.HubConnectionState.Disconnected)
      this.restartConnection();
  }

  // id dell'utente (claim "sub") letto dal payload del JWT, senza verificarlo: serve solo a capire se e' cambiato
  private userIdOf(token: string | null): string | null {
    try {
      const payload = token?.split('.')[1];
      if (!payload) return null;
      const json = atob(payload.replace(/-/g, '+').replace(/_/g, '/'));
      return JSON.parse(json).sub ?? null;
    }
    catch {
      return null;
    }
  }

}
