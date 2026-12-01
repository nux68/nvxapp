import { Component, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { IonSelect, IonSelectOption } from '@ionic/angular';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { PeriodoElaborazioneService } from '../../../../../Utility/infrastructure/periodo-elaborazione.service';

/*
 Widget "Periodo di elaborazione" (funzioni base): mese e anno con cui le pagine degli applicativi si aprono
 (PeriodoElaborazioneService). Ogni scelta si salva subito nel local storage; aggiungendo il widget il periodo parte
 dal mese corrente, togliendolo dalla dashboard torna nullo e le pagine tornano a partire dal mese corrente.
*/
@Component({
  selector: 'app-infrastructure-processing-period-widget',
  templateUrl: './processing-period-widget.component.html',
  styleUrls: ['./processing-period-widget.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  imports: [FormsModule, IonSelect, IonSelectOption, TranslocoPipe]
})
export class ProcessingPeriodWidgetComponent {

  public readonly mesi: { value: number, name: string }[];
  public readonly anni: number[] = [];

  constructor(public periodoService: PeriodoElaborazioneService,
              transloco: TranslocoService) {
    const oggi = new Date();
    // widget presente = periodo impostato: senza un valore salvato parte dal mese corrente
    if (!periodoService.periodo())
      periodoService.Imposta(oggi.getFullYear(), oggi.getMonth() + 1);

    const lingua = transloco.getActiveLang();
    this.mesi = Array.from({ length: 12 }, (_, i) => {
      const nome = new Date(2000, i, 1).toLocaleDateString(lingua, { month: 'long' });
      return { value: i + 1, name: nome.charAt(0).toUpperCase() + nome.slice(1) };
    });
    // come la scelta del periodo delle presenze: cinque anni indietro e uno avanti (piu' quello salvato, se fuori)
    for (let a = oggi.getFullYear() - 5; a <= oggi.getFullYear() + 1; a++)
      this.anni.push(a);
    const salvato = periodoService.periodo()?.anno;
    if (salvato && !this.anni.includes(salvato))
      this.anni.push(salvato), this.anni.sort((x, y) => x - y);
  }

  public get mese(): number | null { return this.periodoService.periodo()?.mese ?? null; }
  public get anno(): number | null { return this.periodoService.periodo()?.anno ?? null; }

  public cambiaMese(mese: number): void {
    const anno = this.anno ?? new Date().getFullYear();
    if (mese && mese !== this.mese)
      this.periodoService.Imposta(anno, mese);
  }

  public cambiaAnno(anno: number): void {
    const mese = this.mese ?? new Date().getMonth() + 1;
    if (anno && anno !== this.anno)
      this.periodoService.Imposta(anno, mese);
  }

  /** torna al mese corrente */
  public meseCorrente(): void {
    const oggi = new Date();
    this.periodoService.Imposta(oggi.getFullYear(), oggi.getMonth() + 1);
  }

  public get eMeseCorrente(): boolean {
    const oggi = new Date();
    return this.anno === oggi.getFullYear() && this.mese === oggi.getMonth() + 1;
  }
}
