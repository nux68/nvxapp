import { Injectable, computed, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, ReplaySubject, take } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { GenericRequest } from '../../ModelsBase/generic-request';
import { GenericResult } from '../../ModelsBase/generic-result';
import {
  BaseConfigurationGetInModel, BaseConfigurationGetOutModel, BaseConfigurationPutInModel, BaseConfigurationPutOutModel,
  PlansMode, PlansModeGetInModel, PlansModeGetOutModel, PublicInfoGetInModel, PublicInfoGetOutModel, SignupStatusGetInModel, SignupStatusGetOutModel
} from './Models/base-configuration-model';

/*
 Configurazione di base dell'installazione (ANALISI_INFRASTRUCTURE_LICENZE.md, "Configurazione di base e modalita' piani").
 - BaseConfigurationGet/Put: solo SuperUser (pagina SuperUser)
 - PublicInfoGet: dati pubblici del promotore, letti senza login dalle pagine legali (LegalService)
 - plansMode / freeOnly: modalita' piani letta senza login (PlansModeGet) una volta sola, alla prima iniezione del servizio;
   le pagine che cambiano con "Solo Free" (vetrina, registrazione, licenze) leggono freeOnly() nei template.
   Finche' la lettura non e' arrivata, o se fallisce, vale "Tutti i piani" (nulla cambia).
 - signupsClosed: le nuove iscrizioni sono chiuse dal SuperUser (SignupStatusGet, anonimo, BETA53): la pagina di registrazione mostra un messaggio;
   il rifiuto vero lo fa il server. Finche' la lettura non arriva, o se fallisce, vale "aperte".
*/
@Injectable({
  providedIn: 'root'
})
export class BaseConfigurationService {

  private readonly mode = signal<PlansMode>(PlansMode.AllPlans);
  private readonly isLoaded = signal(false);
  private readonly closed = signal(false);
  private readonly ready = new ReplaySubject<void>(1);

  /** modalita' piani corrente */
  public readonly plansMode = this.mode.asReadonly();
  /** true con la modalita' "Solo Free": Standard e Pro non si mostrano */
  public readonly freeOnly = computed(() => this.mode() === PlansMode.FreeOnly);
  /** true se le nuove iscrizioni dal sito sono chiuse (scelta del SuperUser) */
  public readonly signupsClosed = this.closed.asReadonly();
  /** la lettura della modalita' e' terminata (riuscita o no) */
  public readonly loaded = this.isLoaded.asReadonly();

  constructor(private http: HttpClient) {
    this.reload();
  }

  /** emette (una volta) appena la lettura della modalita' e' terminata: per le pagine che decidono i valori iniziali in base alla modalita' */
  public whenLoaded(): Observable<void> {
    return this.ready.pipe(take(1));
  }

  /** rilegge la modalita' piani dal server */
  public reload(): void {
    this.PlansModeGet(new GenericRequest<PlansModeGetInModel>(PlansModeGetInModel)).subscribe({
      next: res => {
        if (res.success && res.data)
          this.mode.set(res.data.plansMode === PlansMode.FreeOnly ? PlansMode.FreeOnly : PlansMode.AllPlans);
        this.fine();
      },
      error: () => this.fine()
    });
    this.SignupStatusGet(new GenericRequest<SignupStatusGetInModel>(SignupStatusGetInModel)).subscribe({
      next: res => { if (res.success && res.data) this.closed.set(res.data.closed === true); },
      error: () => { }
    });
  }

  private fine(): void {
    this.isLoaded.set(true);
    this.ready.next();
  }

  /** dopo il salvataggio del SuperUser: la modalita' vale subito anche sulle altre pagine */
  public apply(plansMode: number): void {
    this.mode.set(plansMode === PlansMode.FreeOnly ? PlansMode.FreeOnly : PlansMode.AllPlans);
  }

  /** dopo il salvataggio del SuperUser: lo stato delle iscrizioni vale subito anche sulle altre pagine */
  public applySignupsClosed(closed: boolean): void {
    this.closed.set(closed === true);
  }

  private post<I, O>(action: string, model: GenericRequest<I>): Observable<GenericResult<O>> {
    return this.http.post<GenericResult<O>>(environment.remoteData.apiUri + 'BaseConfiguration/' + action, model);
  }

  BaseConfigurationGet(model: GenericRequest<BaseConfigurationGetInModel>) { return this.post<BaseConfigurationGetInModel, BaseConfigurationGetOutModel>('BaseConfigurationGet', model); }
  BaseConfigurationPut(model: GenericRequest<BaseConfigurationPutInModel>) { return this.post<BaseConfigurationPutInModel, BaseConfigurationPutOutModel>('BaseConfigurationPut', model); }
  // anonimo
  PlansModeGet(model: GenericRequest<PlansModeGetInModel>) { return this.post<PlansModeGetInModel, PlansModeGetOutModel>('PlansModeGet', model); }
  // anonimo: solo se le nuove iscrizioni sono chiuse (registrazione)
  SignupStatusGet(model: GenericRequest<SignupStatusGetInModel>) { return this.post<SignupStatusGetInModel, SignupStatusGetOutModel>('SignupStatusGet', model); }
  // anonimo: dati pubblici del promotore (pagine legali)
  PublicInfoGet(model: GenericRequest<PublicInfoGetInModel>) { return this.post<PublicInfoGetInModel, PublicInfoGetOutModel>('PublicInfoGet', model); }
}
