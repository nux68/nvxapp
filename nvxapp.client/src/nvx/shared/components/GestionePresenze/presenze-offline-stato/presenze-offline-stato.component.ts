import { ChangeDetectionStrategy, ChangeDetectorRef, Component, Input, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { IonButton, IonCard, IonCardContent, IonIcon, IonItem, IonLabel, IonNote } from '@ionic/angular';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { Subscription, combineLatest } from 'rxjs';
import { TimbraturaInCoda, TimbraturaOfflineService } from '../../../../Utility/GestionePresenze/timbratura-offline.service';
import { NotaSpesaInCoda, NotaSpesaOfflineService } from '../../../../Utility/GestionePresenze/nota-spesa-offline.service';
import { AuthService } from '../../../../Utility/infrastructure/auth.service';
import { OfflineService } from '../../../../Utility/infrastructure/offline.service';

/**
 Stato del lavoro senza rete delle Presenze, visibile all'utente (ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md OFF.1, ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OFFLINE.md):
 elementi in coda, inviati e scartati (con il motivo) dell'utente che sta lavorando; di un altro utente solo quanti sono ("verranno inviati al suo
 prossimo collegamento"); le timbrature della versione precedente, senza utente, con "Invia come utente attuale" / "Elimina".
 `mostra`: quale coda elencare (le pagine di timbratura mostrano le timbrature, quella delle note spese le note).
*/
@Component({
  selector: 'app-presenze-offline-stato',
  templateUrl: './presenze-offline-stato.component.html',
  styleUrls: ['./presenze-offline-stato.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
  imports: [CommonModule, IonButton, IonCard, IonCardContent, IonIcon, IonItem, IonLabel, IonNote, TranslocoPipe]
})
export class PresenzeOfflineStatoComponent implements OnInit, OnDestroy {

  @Input() mostra: 'timbrature' | 'noteSpese' = 'timbrature';

  public timbrature: TimbraturaInCoda[] = [];
  public timbratureAltri = 0;
  public timbratureSenzaUtente: TimbraturaInCoda[] = [];
  public note: NotaSpesaInCoda[] = [];
  public noteAltri = 0;
  public online = true;
  public inInvio = false;
  private sub?: Subscription;

  constructor(private timbratureOffline: TimbraturaOfflineService,
              private noteSpeseOffline: NotaSpesaOfflineService,
              private offlineService: OfflineService,
              private authService: AuthService,
              private transloco: TranslocoService,
              private cdr: ChangeDetectorRef) { }

  ngOnInit(): void {
    this.sub = combineLatest([this.timbratureOffline.coda$, this.noteSpeseOffline.coda$, this.offlineService.Online$]).subscribe(([t, n, online]) => {
      this.online = online;
      this.timbrature = this.timbratureOffline.Miei(t).sort((a, b) => b.dataDispositivo.localeCompare(a.dataDispositivo));
      this.timbratureAltri = this.timbratureOffline.DiAltri(t).filter(x => x.stato === 'inCoda').length;
      this.timbratureSenzaUtente = this.timbratureOffline.SenzaUtente(t);
      this.note = this.noteSpeseOffline.Miei(n).sort((a, b) => b.dataDispositivo.localeCompare(a.dataDispositivo));
      this.noteAltri = this.noteSpeseOffline.DiAltri(n).filter(x => x.stato === 'inCoda').length;
      this.cdr.markForCheck();
    });
    void this.noteSpeseOffline.carica();
  }

  ngOnDestroy(): void {
    this.sub?.unsubscribe();
  }

  public get visibile(): boolean {
    return this.righe > 0 || this.altri > 0 || (this.mostra === 'timbrature' && this.timbratureSenzaUtente.length > 0);
  }

  public get righe(): number {
    return this.mostra === 'timbrature' ? this.timbrature.length : this.note.length;
  }

  public get altri(): number {
    return this.mostra === 'timbrature' ? this.timbratureAltri : this.noteAltri;
  }

  public get daInviare(): number {
    return (this.mostra === 'timbrature' ? this.timbrature : this.note).filter(x => x.stato === 'inCoda').length;
  }

  public statoTesto(stato: string): string {
    return this.transloco.translate('attendance.offline.stato.' + stato);
  }

  public iconaStato(stato: string): string {
    return stato === 'scartata' ? 'close-circle' : stato === 'inviata' ? 'checkmark-circle' : 'cloud-offline-outline';
  }

  public coloreStato(stato: string): string {
    return stato === 'scartata' ? 'danger' : stato === 'inviata' ? 'success' : 'medium';
  }

  public async inviaOra(): Promise<void> {
    this.inInvio = true;
    try {
      if (this.authService.Token != null) {
        await this.timbratureOffline.inviaCoda();
        await this.noteSpeseOffline.inviaCoda();
      } else
        await this.offlineService.SendAll();
    } finally {
      this.inInvio = false;
      this.cdr.markForCheck();
    }
  }

  public togliTimbratura(item: TimbraturaInCoda): void { this.timbratureOffline.togli(item.id); }
  public riprovaTimbratura(item: TimbraturaInCoda): void { this.timbratureOffline.riprova(item.id); }
  public inviaComeUtenteAttuale(item: TimbraturaInCoda): void { this.timbratureOffline.assegnaAUtenteAttuale(item.id); }
  public async togliNota(item: NotaSpesaInCoda): Promise<void> { await this.noteSpeseOffline.togli(item.id); }
  public async riprovaNota(item: NotaSpesaInCoda): Promise<void> { await this.noteSpeseOffline.riprova(item.id); }

  public tipoTimbratura(item: TimbraturaInCoda): string {
    return this.transloco.translate(item.tipo === 'normale' ? 'attendance.offline.tipoNormale' : 'attendance.offline.tipoSede');
  }
}
