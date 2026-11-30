import { Component, ChangeDetectionStrategy, HostListener } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { TranslocoService } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { TimbraturaEvolutaService } from '../../../ClientServer-Service/GestionePresenze/TimbraturaEvoluta/timbratura-evoluta.service';
import {
  Az_SediTimbraturaModel, TimbraturaEvoluta_KioskIdentificaInModel, TimbraturaEvoluta_KioskRegistraInModel, TimbraturaEvoluta_KioskStampInModel,
  TimbraturaEvoluta_SediInModel, TimbraturaOpzioneModel
} from '../../../ClientServer-Service/GestionePresenze/TimbraturaEvoluta/Models/timbratura-evoluta-model';
import { TerminaleService } from '../../../Utility/GestionePresenze/terminale.service';
import { KioskOfflineService } from '../../../Utility/GestionePresenze/kiosk-offline.service';
import { PresenzeOfflineDatiService } from '../../../Utility/GestionePresenze/presenze-offline-dati.service';
import { TimbraturaOfflineService } from '../../../Utility/GestionePresenze/timbratura-offline.service';
import { AttesaOfflineService } from '../../../Utility/GestionePresenze/attesa-offline.service';

/*
 Kiosk (AT-TIMB.3): dispositivo condiviso in sede, collegato con un amministratore dell'azienda e registrato sulla sede
 (token salvato nel dispositivo). Il dipendente digita il PIN o passa il badge (lettore che scrive come una tastiera).
 Le chiamate del kiosk non aprono il dialog degli errori: PIN/badge errati, blocco e altri esiti negativi solo nella
 segnalazione in rosso.
 Riconosciuto il dipendente (KioskIdentifica) si sceglie reparto - attivita' tra quelli della sede compatibili con lui
 (AT-TIMB.7): con una sola opzione non si chiede nulla, senza scelta entro 10 secondi si timbra quella di default.
 Tastiera fisica: le cifre come il tastierino, Invio = OK, Tab e Canc = C, Backspace toglie l'ultima cifra (non quando si
 scrive nel campo del badge, che ha il suo Invio). Nella scelta di reparto - attivita': frecce su e giu' spostano
 l'evidenziata (il conto alla rovescia riparte), Invio la conferma, Canc annulla.
 La registrazione e "Schermo intero" avviano il terminale (TerminaleService): menu e barra nascosti, uscita solo con la
 password di un CompanyPowerAdmin.
 Senza rete (variante B, "fiducia differita"): PIN e badge si accettano senza verificarli e la timbratura va in coda sul dispositivo
 (KioskOfflineService) con l'ora del dispositivo; con piu' attivita' si sceglie dall'elenco della sede salvato quando c'era la rete, altrimenti
 vale quella di default del dipendente. Il dipendente vede "registrata, verra' verificata al ritorno della rete"; il server verifica PIN e
 badge all'invio (nessun dato dei dipendenti sul dispositivo).
*/
@Component({
  selector: 'app-timbratura-kiosk-page',
  templateUrl: './timbratura-kiosk-page.component.html',
  styleUrls: ['./timbratura-kiosk-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class TimbraturaKioskPageComponent {

  private static readonly Chiave = KioskOfflineService.ChiaveRegistrazione;
  private static readonly SecondiScelta = 10;
  private static readonly AggiornaOpzioniMs = 30 * 60 * 1000;
  public title: string;
  public sedi: Az_SediTimbraturaModel[] = [];
  public idAz_Sedi: number | null = null;
  public token: string | null = null;
  public pin = '';
  public badge = '';
  public esito: { ok: boolean, testo: string } | null = null;
  public ora = new Date();
  public readonly tasti = ['1', '2', '3', '4', '5', '6', '7', '8', '9', 'C', '0', 'OK'];
  private timer: any;
  private timerEsito: any;
  private timerScelta: any;
  private timerOpzioni: any;
  // senza rete: PIN e badge si accodano senza verifica
  public inRete = typeof navigator === 'undefined' || navigator.onLine;
  private readonly onRete = () => { this.inRete = navigator.onLine; if (this.inRete) { void this.kioskOffline.inviaConSessione(); void this.kioskOffline.AggiornaOpzioni(true); } };
  // dipendente riconosciuto in attesa della scelta di reparto - attivita' (PIN/badge ripetuti nel KioskStamp);
  // indiceDefault = riga evidenziata (all'inizio quella proposta dal server, poi spostata con le frecce)
  // offline = elenco della sede salvato sul dispositivo (nessun dipendente riconosciuto, nessuna riga evidenziata)
  public scelta: { nominativo: string, opzioni: TimbraturaOpzioneModel[], indiceDefault: number, pin: string | null, badge: string | null, offline?: boolean } | null = null;
  public secondi = 0;

  constructor(private timbraturaEvolutaService: TimbraturaEvolutaService,
              private transloco: TranslocoService,
              public terminale: TerminaleService,
              public kioskOffline: KioskOfflineService,
              private datiOffline: PresenzeOfflineDatiService,
              private attesa: AttesaOfflineService) {
    this.title = this.transloco.translate('attendance.pages.timbraturaKiosk.title');
  }

  ionViewWillEnter() {
    const salvato = this.kioskOffline.Registrazione();
    this.idAz_Sedi = salvato?.idAz_Sedi ?? null;
    this.token = salvato?.token ?? null;
    // registrazione fatta prima del kiosk senza rete: si aggiunge l'amministratore con cui il kiosk e' collegato (la sua credenziale invia la coda)
    if (salvato && !salvato.idUtente && this.datiOffline.IdUtente())
      this.salvaRegistrazione(salvato.idAz_Sedi, salvato.token);
    this.inRete = navigator.onLine;
    window.addEventListener('online', this.onRete);
    window.addEventListener('offline', this.onRete);
    // sedi con la rete: se l'elenco non arriva (rete assente) la registrazione resta com'e'; si dimentica solo con una risposta del server
    this.timbraturaEvolutaService.Sedi(new GenericRequest<TimbraturaEvoluta_SediInModel>(TimbraturaEvoluta_SediInModel), true).subscribe({
      next: res => {
        if (!res.success)
          return;
        this.sedi = (res.data?.sedi ?? []).filter(s => s.kioskAttivo);
        const sede = this.sedi.find(s => s.idAz_Sedi === this.idAz_Sedi);
        if (!sede) {
          this.idAz_Sedi = this.sedi[0]?.idAz_Sedi ?? null;
          this.dimenticaRegistrazione();
        }
        // registrazione annullata dalla pagina Timbratura della sede: si torna a "Registra il dispositivo"
        else if (this.token && !sede.kioskRegistrato)
          this.dimenticaRegistrazione();
      },
      error: () => { }
    });
    this.timer = setInterval(() => { this.ora = new Date(); }, 1000);
    // elenco reparto - attivita' per quando manchera' la rete, e coda eventualmente rimasta
    void this.kioskOffline.AggiornaOpzioni(true);
    void this.kioskOffline.inviaConSessione();
    this.timerOpzioni = setInterval(() => { void this.kioskOffline.AggiornaOpzioni(); void this.kioskOffline.inviaConSessione(); }, TimbraturaKioskPageComponent.AggiornaOpzioniMs);
  }

  ionViewWillLeave() {
    clearInterval(this.timer);
    clearInterval(this.timerOpzioni);
    window.removeEventListener('online', this.onRete);
    window.removeEventListener('offline', this.onRete);
    this.annullaScelta();
    // pagina lasciata col terminale attivo solo a sessione finita (altrimenti terminaleGuard chiede la password)
    this.terminale.disattiva();
  }

  get sedeNome(): string { return this.sedi.find(s => s.idAz_Sedi === this.idAz_Sedi)?.sede ?? ''; }

  async registra() {
    if (!this.idAz_Sedi)
      return;
    const request = new GenericRequest<TimbraturaEvoluta_KioskRegistraInModel>(TimbraturaEvoluta_KioskRegistraInModel);
    request.data.idAz_Sedi = this.idAz_Sedi;
    const res = await firstValueFrom(this.timbraturaEvolutaService.KioskRegistra(request));
    if (res.success && res.data?.kioskToken) {
      this.token = res.data.kioskToken;
      this.salvaRegistrazione(this.idAz_Sedi, this.token);
      void this.kioskOffline.AggiornaOpzioni(true);
      await this.terminale.attiva();
    }
  }

  // registrazione sul dispositivo: sede, token e amministratore collegato (la sua credenziale offline invia la coda del kiosk senza rete)
  private salvaRegistrazione(idAz_Sedi: number, token: string) {
    try { localStorage.setItem(TimbraturaKioskPageComponent.Chiave, JSON.stringify({ idAz_Sedi, token, idUtente: this.datiOffline.IdUtente() })); } catch { }
  }

  @HostListener('document:keydown', ['$event'])
  tastiera(ev: KeyboardEvent) {
    if (!this.token || ev.ctrlKey || ev.altKey || ev.metaKey)
      return;
    if (this.scelta) {
      this.tastieraScelta(ev);
      return;
    }
    // nel campo del badge (o in un altro campo, es. la password di uscita) la tastiera e' del campo
    const el = ev.target as HTMLElement | null;
    if (el?.closest('input, textarea, ion-input, ion-alert'))
      return;
    if (/^[0-9]$/.test(ev.key))
      this.tasto(ev.key);
    else if (ev.key === 'Enter')
      this.tasto('OK');
    else if (ev.key === 'Tab' || ev.key === 'Delete')
      this.tasto('C');
    else if (ev.key === 'Backspace')
      this.pin = this.pin.slice(0, -1);
    else
      return;
    ev.preventDefault();
  }

  private tastieraScelta(ev: KeyboardEvent) {
    const scelta = this.scelta!;
    const n = scelta.opzioni.length;
    if (ev.key === 'ArrowDown' || ev.key === 'ArrowUp') {
      scelta.indiceDefault = ev.key === 'ArrowUp' && scelta.indiceDefault < 0 ? n - 1 : (scelta.indiceDefault + (ev.key === 'ArrowDown' ? 1 : n - 1)) % n;
      this.secondi = TimbraturaKioskPageComponent.SecondiScelta;
      setTimeout(() => document.querySelectorAll('.nvx-scelta ion-button')[scelta.indiceDefault]?.scrollIntoView({ block: 'nearest' }));
    }
    else if (ev.key === 'Enter')
      this.scegli(scelta.opzioni[scelta.indiceDefault] ?? null);
    else if (ev.key === 'Delete' || ev.key === 'Escape')
      this.annullaScelta();
    else
      return;
    ev.preventDefault();
  }

  tasto(t: string) {
    if (t === 'C') this.pin = '';
    else if (t === 'OK') this.invia();
    else if (this.pin.length < 8) this.pin += t;
  }

  async invia() {
    if (!this.idAz_Sedi || !this.token || (!this.pin && !this.badge) || this.scelta)
      return;
    const pin = this.pin || null;
    const badge = this.badge || null;
    this.pin = '';
    this.badge = '';
    // senza rete: PIN e badge non si possono verificare, si accettano e si accodano
    if (!navigator.onLine) {
      await this.accodaOffline(pin, badge);
      return;
    }
    const request = new GenericRequest<TimbraturaEvoluta_KioskIdentificaInModel>(TimbraturaEvoluta_KioskIdentificaInModel);
    request.data.idAz_Sedi = this.idAz_Sedi;
    request.data.kioskToken = this.token;
    request.data.pin = pin;
    request.data.badge = badge;
    // riscontro subito al tocco; il riconoscimento non scrive nulla: se il server non risponde in tempo si accoda come senza rete
    this.attesa.mostra('verificaDipendente');
    try {
      const esito = await this.attesa.conLimite(firstValueFrom(this.timbraturaEvolutaService.KioskIdentifica(request, true)));
      if (esito.scaduto) {
        this.attesa.messaggio('serverNonRisponde');
        await this.accodaOffline(pin, badge, 'serverNonRisponde');
        return;
      }
      const res = esito.valore;
      if (!res.success || !res.data) {
        this.mostraEsito({ ok: false, testo: res.messages?.map(m => m.text).join(' ') ?? '' });
        this.verificaRegistrazione();
        return;
      }
      // una sola opzione (o nessuna): non si chiede nulla
      if (res.data.opzioni.length <= 1) {
        await this.timbra(pin, badge, null);
        return;
      }
      this.esito = null;
      await this.attesa.nascondi();
      this.scelta = { nominativo: res.data.nominativo ?? '', opzioni: res.data.opzioni, indiceDefault: res.data.indiceDefault, pin, badge };
      this.secondi = TimbraturaKioskPageComponent.SecondiScelta;
      this.timerScelta = setInterval(() => {
        if (--this.secondi <= 0)
          this.scegli(null);
      }, 1000);
    }
    catch {
      // server non raggiungibile (nessuna timbratura ancora fatta): come senza rete
      this.attesa.messaggio('serverNonRisponde');
      await this.accodaOffline(pin, badge, 'serverNonRisponde');
    }
    finally {
      await this.attesa.nascondi();
    }
  }

  /** Senza rete: con un elenco della sede salvato si sceglie reparto - attivita', altrimenti si accoda con l'attivita' di default del dipendente. */
  private async accodaOffline(pin: string | null, badge: string | null, messaggio = 'senzaRete') {
    const opzioni = this.kioskOffline.Opzioni();
    if (!opzioni) {
      await this.metti(pin, badge, null, messaggio);
      return;
    }
    // la scelta di reparto - attivita' e' a vista: l'indicatore di attesa non serve
    void this.attesa.nascondi();
    this.esito = null;
    this.scelta = { nominativo: '', opzioni, indiceDefault: -1, pin, badge, offline: true };
    this.secondi = TimbraturaKioskPageComponent.SecondiScelta;
    this.timerScelta = setInterval(() => {
      if (--this.secondi <= 0)
        this.scegli(null);
    }, 1000);
  }

  // mette in coda e dice al dipendente che la timbratura e' registrata ma ancora da verificare
  // `tardiva` = tentativo diretto ancora in corso: se il server lo registra, la copia in coda non serve piu'
  private async metti(pin: string | null, badge: string | null, opzione: TimbraturaOpzioneModel | null, messaggio = 'salvataggio',
                      tardiva?: Promise<{ success?: boolean, data?: { nominativo?: string | null, ora?: string } | null }>, idDispositivo?: string) {
    this.attesa.mostra(messaggio);
    try {
      const item = await this.kioskOffline.accoda(pin, badge, opzione, new Date(), idDispositivo);
      this.mostraEsito(item
        ? { ok: true, testo: this.transloco.translate('attendance.pages.timbraturaKiosk.queued', { time: item.dataDispositivo.substring(11, 16) }) }
        : { ok: false, testo: this.transloco.translate('attendance.pages.timbraturaKiosk.queuedNotSaved') });
      if (item && tardiva) {
        tardiva.then(res => {
          if (res?.success) {
            this.kioskOffline.togliSeInCoda(item.id);
            this.mostraEsito({ ok: true, testo: this.transloco.translate('attendance.pages.timbraturaKiosk.done', { name: res.data?.nominativo ?? '', time: (res.data?.ora ?? '').substring(11, 16) }) });
          }
        }).catch((): void => undefined);
      }
    }
    finally {
      await this.attesa.nascondi();
    }
  }

  /** Riga toccata (null: tempo scaduto, si timbra l'opzione di default). */
  async scegli(opzione: TimbraturaOpzioneModel | null) {
    const scelta = this.scelta;
    if (!scelta)
      return;
    this.annullaScelta();
    // senza rete: nessuna riga di default (dipende dal dipendente, ancora sconosciuto); senza scelta vale quella del dipendente
    if (scelta.offline) {
      await this.metti(scelta.pin, scelta.badge, opzione);
      return;
    }
    await this.timbra(scelta.pin, scelta.badge, opzione ?? scelta.opzioni[scelta.indiceDefault] ?? null);
  }

  annullaScelta() {
    clearInterval(this.timerScelta);
    this.scelta = null;
  }

  private async timbra(pin: string | null, badge: string | null, opzione: TimbraturaOpzioneModel | null) {
    const request = new GenericRequest<TimbraturaEvoluta_KioskStampInModel>(TimbraturaEvoluta_KioskStampInModel);
    request.data.idAz_Sedi = this.idAz_Sedi!;
    request.data.kioskToken = this.token;
    request.data.pin = pin;
    request.data.badge = badge;
    request.data.idAz_SubCommessaAttivita = opzione?.idAz_SubCommessaAttivita ?? 0;
    request.data.idAz_SediReparto = opzione?.idAz_SediReparto ?? null;
    // id univoco del dispositivo: lo stesso va al server nel tentativo diretto e nella coda (KioskOfflineStamp lo riconosce prima del PIN)
    request.data.idDispositivo = TimbraturaOfflineService.nuovoId();
    this.attesa.mostra('registrazione');
    try {
      await this.timbraConAttesa(request, pin, badge, opzione);
    }
    finally {
      await this.attesa.nascondi();
    }
  }

  private async timbraConAttesa(request: GenericRequest<TimbraturaEvoluta_KioskStampInModel>, pin: string | null, badge: string | null, opzione: TimbraturaOpzioneModel | null) {
    try {
      const chiamata = firstValueFrom(this.timbraturaEvolutaService.KioskStamp(request, true));
      const esito = await this.attesa.conLimite(chiamata);
      if (esito.scaduto) {
        // il server non risponde in tempo: si accoda (il server verifica all'invio). La chiamata resta viva: se il server la registra in
        // ritardo la copia in coda si toglie (e comunque, con lo stesso id, il server riconosce il doppione)
        this.attesa.messaggio('serverNonRisponde');
        await this.metti(pin, badge, opzione, 'serverNonRisponde', esito.tardiva, request.data.idDispositivo);
        return;
      }
      const res = esito.valore;
      this.esito = res.success
        ? { ok: true, testo: this.transloco.translate('attendance.pages.timbraturaKiosk.done', { name: res.data?.nominativo ?? '', time: (res.data?.ora ?? '').substring(11, 16) }) }
        : { ok: false, testo: res.messages?.map(m => m.text).join(' ') ?? '' };
    }
    catch (e) {
      // rete caduta tra il riconoscimento e la timbratura (nessuna risposta del server): si accoda, il server verifica all'invio;
      // con altri errori (server in difficolta') non si accoda, per non rischiare una timbratura doppia
      if (!navigator.onLine || (e instanceof HttpErrorResponse && e.status === 0)) {
        await this.metti(pin, badge, opzione, 'serverNonRisponde', undefined, request.data.idDispositivo);
        return;
      }
      this.esito = { ok: false, testo: this.transloco.translate('attendance.pages.timbraturaKiosk.offline') };
    }
    this.mostraEsito(this.esito);
  }

  private mostraEsito(esito: { ok: boolean, testo: string } | null) {
    this.esito = esito;
    clearTimeout(this.timerEsito);
    this.timerEsito = setTimeout(() => { this.esito = null; }, 5000);
  }

  schermoIntero() {
    this.terminale.attiva();
  }

  esci() {
    this.terminale.esci();
  }

  // dopo un esito negativo: se la registrazione della sede e' stata annullata il dispositivo la dimentica
  private verificaRegistrazione() {
    this.timbraturaEvolutaService.Sedi(new GenericRequest<TimbraturaEvoluta_SediInModel>(TimbraturaEvoluta_SediInModel), true).subscribe({
      next: res => {
        const sede = (res.data?.sedi ?? []).find(s => s.idAz_Sedi === this.idAz_Sedi);
        if (res.success && this.token && (!sede?.kioskAttivo || !sede.kioskRegistrato))
          this.dimenticaRegistrazione();
      },
      error: () => { }
    });
  }

  /** registrazione dimenticata: la pagina torna a "Registra il dispositivo" (il terminale resta com'e') */
  private dimenticaRegistrazione() {
    this.token = null;
    this.pin = '';
    this.badge = '';
    try { localStorage.removeItem(TimbraturaKioskPageComponent.Chiave); } catch { }
    this.kioskOffline.CancellaOpzioni();
  }
}
