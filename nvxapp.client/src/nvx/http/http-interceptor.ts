import { Injectable } from '@angular/core';
import { MONITOR_DISPLAY_HEADER, MonitorTrackerService } from '../Utility/infrastructure/monitor-tracker.service';
import { HttpClient, HttpContextToken, HttpInterceptor, HttpHandler, HttpEvent, HttpRequest, HttpErrorResponse, HttpResponse } from '@angular/common/http';
import { BehaviorSubject, Observable, throwError } from 'rxjs';
import { catchError, finalize, tap } from 'rxjs/operators';
import { environment } from '../../environments/environment';
import { AuthService } from '../Utility/infrastructure/auth.service';
import { NavController } from '@ionic/angular';
import { UserNavigationService } from '../Utility/infrastructure/user-navigation.service';
import { GenericResult } from '../ClientServer-Service/ModelsBase/generic-result';
import { LanguageService } from '../Utility/infrastructure/language.service';
import { OfflineStoreService } from '../Utility/infrastructure/offline-store.service';


/**
 * Chiamata che mostra da se' l'esito negativo (es. kiosk o terminali a schermo intero): una risposta con success=false non
 * apre il dialog comune degli errori, che alla chiusura torna indietro di una pagina.
 * Uso: this.http.post(url, model, { context: new HttpContext().set(NVX_SENZA_DIALOG_ERRORI, true) })
 */
export const NVX_SENZA_DIALOG_ERRORI = new HttpContextToken<boolean>(() => false);

/**
 * Chiamata fatta con la credenziale offline del dispositivo (lavoro senza rete, ANALISI_INFRASTRUCTURE_OFFLINE.md) invece che
 * con il login: la credenziale va nell'intestazione "X-Offline-Credential", NON si manda l'intestazione Authorization e un 401
 * non fa uscire l'utente (la credenziale si segna come non valida: OfflineStoreService.Invalidate).
 * Di norma si usa tramite OfflineHttpService; chi usa HttpClient direttamente:
 *   this.http.post(url, model, { context: new HttpContext().set(NVX_OFFLINE_CREDENTIAL, credenziale) })
 */
export const NVX_OFFLINE_CREDENTIAL = new HttpContextToken<string | null>(() => null);

/** intestazione che porta la credenziale offline (stesso nome dell'intestazione letta dal server) */
export const OFFLINE_CREDENTIAL_HEADER = 'X-Offline-Credential';

@Injectable()
export class NvxHttpInterceptor implements HttpInterceptor {

  constructor(
              private authService: AuthService,
              private userNavigationService:UserNavigationService,
              private nvxHttpInterceptorService: NvxHttpInterceptorService,
              private navCtrl: NavController,
              private languageService: LanguageService,
              private offlineStore: OfflineStoreService,
             )
  {
  }



  intercept(req: HttpRequest<any>,
            next: HttpHandler): Observable<HttpEvent<any>> {
    // chiamata con la credenziale offline: niente login, nessun effetto su sessione, token e dialog degli errori
    const credenziale = req.context.get(NVX_OFFLINE_CREDENTIAL);
    if (credenziale) {
      const offlineReq = req.clone({
        setHeaders: { [OFFLINE_CREDENTIAL_HEADER]: credenziale, 'Accept-Language': this.languageService.current }
      });
      return next.handle(offlineReq).pipe(
        tap((event: HttpEvent<any>) => {
          const body = event instanceof HttpResponse ? event.body : null;
          if (body && typeof body.success === 'boolean' && body.success === false && !req.context.get(NVX_SENZA_DIALOG_ERRORI))
            this.nvxHttpInterceptorService.HttpError_Add(body);
        }),
        catchError((error: HttpErrorResponse) => {
          // credenziale rifiutata (revocata, scaduta, password cambiata): non vale piu', ma la sessione normale non si tocca
          if (error.status === 401)
            this.offlineStore.Invalidate(credenziale);
          return throwError(() => error);
        })
      );
    }

    // Clona la richiesta per aggiungere il nuovo header
    const authReq = req.clone({
      setHeaders: {
        //UserName: this.authService.UserName != null ? this.authService.UserName : ``,  //`NVX` //SookaUser
        Authorization: `Bearer ${this.authService.Token}`,
        // lingua dell'interfaccia: il server risponde con i messaggi in questa lingua
        'Accept-Language': this.languageService.current,
        // monitoraggio: app installata o browser (ANALISI_INFRASTRUCTURE_MONITORAGGIO.md)
        [MONITOR_DISPLAY_HEADER]: MonitorTrackerService.Display()
      }
    });

    this.nvxHttpInterceptorService.HttpCal_Start(req.url);

    // Passa la richiesta al prossimo handler nella catena
    return next.handle(authReq).pipe(
      tap((event: HttpEvent<any>) => {
        if (event instanceof HttpResponse) {
          const body = event.body;

          if (body && typeof body.success === 'boolean' && 'data' in body && Array.isArray(body.messages) && 'token' in body) {
            if (body.success === false && !req.context.get(NVX_SENZA_DIALOG_ERRORI)) {
              this.nvxHttpInterceptorService.HttpError_Add(body);
            }
          }


          // Se la risposta contiene un nuovo token, aggiorna quello salvato
          const newToken = body?.token;
          if (newToken) {
            this.authService.Token = newToken;
          }
        }
      }),
      catchError((error: HttpErrorResponse) => {
        if (error.status === 401) {
          console.warn('Errore 401: Token scaduto o non valido.');

          this.userNavigationService.LogOut();  
          this.navCtrl.navigateForward('/home');
        }

        return throwError(() => error);
      }),
      finalize(() => {
        //console.log('Fine della chiamata HTTP');

        this.nvxHttpInterceptorService.HttpCal_End(req.url);

        // Aggiungi il tuo codice di manipolazione della risposta qui, se necessario
      })
      
    );
  }

}


@Injectable({
  providedIn: 'root'
})
export class NvxHttpInterceptorService {

  private _activeCall: string[] = [];

  private _isActiveCall: boolean  = false;
  private _isActiveCall$: BehaviorSubject<boolean> = new BehaviorSubject<boolean>(false);

  constructor() { }


  public get isActiveCall(): boolean {
    return this._isActiveCall ;
  }

  public get isActiveCall$(): Observable<boolean> {
    return this._isActiveCall$.asObservable();
  }


  HttpCal_Start(requestUrl:string): void {
    this._activeCall.push('');

    this._isActiveCall = true;
    this._isActiveCall$.next(this._isActiveCall);

  }

  HttpCal_End(requestUrl: string): void {
    this._activeCall.pop();

    if (this._activeCall.length == 0) {
      this._isActiveCall = false;
      this._isActiveCall$.next(this._isActiveCall);
    }

  }



  public get isHttpErr(): boolean {
    return this._isHttpActiveErr;
  }

  public get isHttpErr$(): Observable<boolean> {
    return this._isActiveHttpErr$.asObservable();
  }

  public get activeHttpErr(): GenericResult<any>[] {
    return this._activeHttpErr;
  }


  private _activeHttpErr: GenericResult<any>[] = [];

  private _isHttpActiveErr: boolean = false;
  private _isActiveHttpErr$: BehaviorSubject<boolean> = new BehaviorSubject<boolean>(false);

  HttpError_Add(err: GenericResult<any>): void {
    this._activeHttpErr.push(err);

    this._isHttpActiveErr = true;
    this._isActiveHttpErr$.next(this._isHttpActiveErr);

  }

  HttpError_Clear(): void {
    this._activeHttpErr = [];

    this._isHttpActiveErr = false;
    this._isActiveHttpErr$.next(this._isHttpActiveErr);

  }

}
