import { Component, ChangeDetectionStrategy, ElementRef, ViewChild } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { TimbraturaEvolutaService } from '../../../ClientServer-Service/GestionePresenze/TimbraturaEvoluta/timbratura-evoluta.service';
import {
  Az_SediTimbraturaModel, Dip_GG_TimbraturaInfoModel, EsitoGeofence, TimbraturaEvoluta_OpzioniInModel, TimbraturaEvoluta_SediInModel,
  TimbraturaEvoluta_StampInModel, TimbraturaOpzioneModel
} from '../../../ClientServer-Service/GestionePresenze/TimbraturaEvoluta/Models/timbratura-evoluta-model';
import { TimbraturaOfflineService } from '../../../Utility/GestionePresenze/timbratura-offline.service';
import { PresenzeOfflineDatiService } from '../../../Utility/GestionePresenze/presenze-offline-dati.service';
import { AttesaOfflineService } from '../../../Utility/GestionePresenze/attesa-offline.service';

/*
 Timbratura in sede (AT-TIMB.1/2/4): con il QR della postazione (aperto dalla fotocamera: /timbraturaqr?c=<codice>, oppure
 letto qui con BarcodeDetector dove il browser lo offre), con la posizione per il geofence e senza rete (coda locale).
 L'ora e' quella del server; senza rete quella del dispositivo, accettata entro il limite della sede.
 Reparto - attivita' (AT-TIMB.7): letto il codice (o scelta la sede) si caricano le opzioni della sede compatibili con il
 dipendente; con piu' opzioni si sceglie (preselezionata quella di default), con una sola non si chiede nulla. Il codice
 verificato diventa un ticket (3 minuti) usato dallo Stamp: il tempo della scelta non fa scadere il QR.
 Senza rete (anche aprendo l'app senza login, route /timbraturaqroffline) sedi e opzioni vengono dalla copia salvata sul dispositivo
 (PresenzeOfflineDatiService, valida 7 giorni) e la timbratura va in coda, legata all'utente, con il codice del QR (non il ticket):
 il server rifa tutti i controlli all'invio (ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md). Senza copia valida si timbra lo
 stesso, senza scegliere l'attivita': il server la imposta a quella di default e segnala l'anomalia.
*/
@Component({
  selector: 'app-timbratura-qr-page',
  templateUrl: './timbratura-qr-page.component.html',
  styleUrls: ['./timbratura-qr-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class TimbraturaQrPageComponent {

  @ViewChild('video') video?: ElementRef<HTMLVideoElement>;

  public title: string;
  public codice: string | null = null;
  public sedi: Az_SediTimbraturaModel[] = [];
  public idAz_Sedi: number | null = null;
  public ultima: Dip_GG_TimbraturaInfoModel | null = null;
  public messaggio: string | null = null;
  public inCorso = false;
  public scansione = false;
  public readonly lettoreDisponibile = 'BarcodeDetector' in window;
  public opzioni: TimbraturaOpzioneModel[] = [];
  public sceltaIndice = 0;
  private ticket: string | null = null;
  private stream: MediaStream | null = null;

  constructor(private route: ActivatedRoute,
              private timbraturaEvolutaService: TimbraturaEvolutaService,
              private timbraturaOfflineService: TimbraturaOfflineService,
              private datiOffline: PresenzeOfflineDatiService,
              private attesa: AttesaOfflineService,
              private transloco: TranslocoService) {
    this.title = this.transloco.translate('attendance.pages.timbraturaQr.title');
  }

  ionViewWillEnter() {
    this.codice = this.route.snapshot.queryParamMap.get('c');
    void this.timbraturaOfflineService.inviaCoda();
    // con il login e la rete si aggiorna anche la copia dei dati per il lavoro senza rete (in secondo piano)
    void this.datiOffline.Aggiorna();
    if (this.datiOffline.UsaCopiaLocale) {
      this.caricaSediDaCopia();
      return;
    }
    this.timbraturaEvolutaService.Sedi(new GenericRequest<TimbraturaEvoluta_SediInModel>(TimbraturaEvoluta_SediInModel)).subscribe({
      next: res => {
        this.sedi = res.data?.sedi ?? [];
        this.idAz_Sedi = res.data?.idAz_Sedi_Proposta ?? this.sedi[0]?.idAz_Sedi ?? null;
        this.caricaOpzioni();
      },
      // rete caduta mentre si apre la pagina: si lavora con la copia locale
      error: () => this.caricaSediDaCopia()
    });
  }

  /** sedi e opzioni dalla copia salvata sul dispositivo (valida 7 giorni); senza copia valida la lista e' vuota e si timbra comunque */
  private caricaSediDaCopia() {
    const copia = this.datiOffline.CopiaValida();
    this.sedi = copia?.timbratura.sedi.map(s => s.sede) ?? [];
    this.idAz_Sedi = copia?.timbratura.idAz_Sedi_Proposta ?? this.sedi[0]?.idAz_Sedi ?? null;
    void this.caricaOpzioni();
  }

  /** sede del codice del QR (<idSede>.<slot>.<firma>): serve solo a scegliere le opzioni dalla copia; la verifica vera la fa il server */
  private sedeDelCodice(): number | null {
    const id = Number((this.codice ?? '').split('.')[0]);
    return Number.isInteger(id) && id > 0 ? id : null;
  }

  ionViewWillLeave() {
    this.fermaScansione();
  }

  private posizione(): Promise<GeolocationPosition | null> {
    return new Promise(resolve => {
      if (!navigator.geolocation)
        return resolve(null);
      navigator.geolocation.getCurrentPosition(p => resolve(p), () => resolve(null), { enableHighAccuracy: true, timeout: 10000, maximumAge: 30000 });
    });
  }

  /** Opzioni reparto - attivita' della sede del QR (verificandone il codice) o di quella scelta; senza rete dalla copia locale. */
  async caricaOpzioni() {
    this.opzioni = [];
    this.ticket = null;
    if (!this.codice && !this.idAz_Sedi)
      return;
    if (this.datiOffline.UsaCopiaLocale) {
      const sede = this.datiOffline.CopiaValida()?.timbratura.sedi.find(s => s.sede.idAz_Sedi === (this.sedeDelCodice() ?? this.idAz_Sedi));
      this.opzioni = sede?.opzioni ?? [];
      this.sceltaIndice = sede?.indiceDefault ?? 0;
      return;
    }
    const request = new GenericRequest<TimbraturaEvoluta_OpzioniInModel>(TimbraturaEvoluta_OpzioniInModel);
    request.data.codice = this.codice;
    request.data.idAz_Sedi = this.codice ? null : this.idAz_Sedi;
    try {
      const res = await firstValueFrom(this.timbraturaEvolutaService.Opzioni(request));
      if (res.success && res.data) {
        this.opzioni = res.data.opzioni ?? [];
        this.sceltaIndice = res.data.indiceDefault ?? 0;
        this.ticket = res.data.ticket;
      }
      else if (this.codice) {
        // codice non valido, scaduto o gia' usato: il messaggio lo mostra il dialog degli errori
        this.codice = null;
        this.caricaOpzioni();
      }
    }
    catch { }
  }

  async timbra() {
    if (this.inCorso)
      return;
    this.inCorso = true;
    this.messaggio = null;
    // riscontro subito al tocco: la posizione puo' richiedere alcuni secondi
    this.attesa.mostra(navigator.geolocation ? 'posizione' : 'registrazione');
    try {
      await this.eseguiTimbratura();
    }
    finally {
      this.inCorso = false;
      await this.attesa.nascondi();
    }
  }

  private async eseguiTimbratura() {
    const pos = await this.posizione();
    const request = new GenericRequest<TimbraturaEvoluta_StampInModel>(TimbraturaEvoluta_StampInModel);
    // id univoco del dispositivo: lo stesso va al server nel tentativo diretto e nella coda (se il tentativo va in timeout ma il server
    // aveva gia' registrato, l'invio dalla coda e' riconosciuto come doppione)
    request.data.idDispositivo = TimbraturaOfflineService.nuovoId();
    request.data.ticket = this.ticket;
    request.data.codice = this.ticket ? null : this.codice;
    request.data.idAz_Sedi = this.codice || this.ticket ? null : this.idAz_Sedi;
    // scelta solo con piu' opzioni: altrimenti il server usa quella di default
    const opzione = this.opzioni.length > 1 ? this.opzioni[this.sceltaIndice] : null;
    request.data.idAz_SubCommessaAttivita = opzione?.idAz_SubCommessaAttivita ?? 0;
    request.data.idAz_SediReparto = opzione?.idAz_SediReparto ?? null;
    request.data.latitudine = pos?.coords.latitude ?? null;
    request.data.longitudine = pos?.coords.longitude ?? null;
    request.data.precisioneMetri = pos?.coords.accuracy ?? null;

    if (this.datiOffline.UsaCopiaLocale) {
      this.attesa.mostra('senzaRete');
      this.accodaTimbratura(request.data);
      return;
    }
    this.attesa.mostra('registrazione');
    try {
      const esito = await this.attesa.conLimite(firstValueFrom(this.timbraturaEvolutaService.Stamp(request)));
      if (esito.scaduto) {
        // il server non risponde in tempo: in coda con lo stesso id (il tentativo resta vivo, il server riconosce il doppione)
        this.attesa.messaggio('serverNonRisponde');
        this.accodaTimbratura(request.data);
        return;
      }
      const res = esito.valore;
      if (res.success) {
        this.ultima = res.data?.info ?? null;
        this.messaggio = res.messages?.map(m => m.text).join(' ') || this.transloco.translate('attendance.pages.timbraturaQr.done');
        // il codice (e il suo ticket) vale una volta: si torna alle opzioni della sede scelta
        if (this.codice || this.ticket) {
          this.codice = null;
          this.caricaOpzioni();
        }
      }
    }
    catch {
      // rete assente o server non raggiungibile: in coda con l'ora del dispositivo
      this.attesa.messaggio('serverNonRisponde');
      this.accodaTimbratura(request.data);
    }
  }

  /**
   * Timbratura in coda sul dispositivo, legata all'utente: con il codice del QR (il ticket vale 3 minuti, il codice si verifica
   * all'invio sull'ora del dispositivo). Con la copia dei dati scaduta o mancante l'attivita' non si e' potuta scegliere.
   */
  private accodaTimbratura(dati: TimbraturaEvoluta_StampInModel) {
    const item = this.timbraturaOfflineService.accoda({
      ...dati,
      ticket: null,
      codice: this.codice,
      idAz_Sedi: this.codice ? null : this.idAz_Sedi,
      attivitaDaCompletare: this.datiOffline.CopiaValida() == null
    }, 'sede');
    if (!item) {
      this.messaggio = this.transloco.translate('attendance.offline.nessunUtente');
      return;
    }
    this.messaggio = this.transloco.translate('attendance.pages.timbraturaQr.queued');
    // il codice del QR vale una volta
    if (this.codice) {
      this.codice = null;
      void this.caricaOpzioni();
    }
  }

  /** voce della combo: commessa · reparto · attivita' (la commessa solo se c'e') */
  etichettaOpzione(o: TimbraturaOpzioneModel): string {
    const reparto = o.reparto || this.transloco.translate('attendance.pages.timbraturaKiosk.noDepartment');
    return [o.commessa, reparto, o.attivita].filter(x => !!x).join(' · ');
  }

  esitoTesto(e: EsitoGeofence): string {
    return this.transloco.translate('attendance.pages.timbraturaQr.geo' + e);
  }

  /** lettura del QR con la fotocamera (BarcodeDetector, Chrome/Edge su Android e desktop) */
  async scansiona() {
    try {
      this.stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } });
      this.scansione = true;
      setTimeout(async () => {
        const v = this.video?.nativeElement;
        if (!v || !this.stream) return;
        v.srcObject = this.stream;
        await v.play();
        const detector = new (window as any).BarcodeDetector({ formats: ['qr_code'] });
        const ciclo = async () => {
          if (!this.scansione) return;
          try {
            const trovati = await detector.detect(v);
            if (trovati.length > 0) {
              const testo: string = trovati[0].rawValue ?? '';
              const m = /[?&]c=([^&]+)/.exec(testo);
              this.codice = m ? decodeURIComponent(m[1]) : testo;
              this.fermaScansione();
              await this.caricaOpzioni();
              // con una sola opzione (o senza rete) si timbra subito, altrimenti si sceglie
              if (this.codice && this.opzioni.length <= 1)
                this.timbra();
              return;
            }
          } catch { }
          setTimeout(ciclo, 300);
        };
        ciclo();
      });
    }
    catch {
      this.messaggio = this.transloco.translate('attendance.pages.timbraturaQr.noCamera');
    }
  }

  fermaScansione() {
    this.scansione = false;
    this.stream?.getTracks().forEach(t => t.stop());
    this.stream = null;
  }
}
