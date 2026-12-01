import { Injectable, signal } from '@angular/core';

/** periodo di elaborazione: mese (1-12) e anno */
export interface PeriodoElaborazione {
  anno: number;
  mese: number;
}

/*
 Periodo di elaborazione (widget "Periodo di elaborazione" della dashboard, funzioni base).
   - si imposta dal widget e si salva nel local storage del browser
   - togliendo il widget dalla dashboard torna nullo (WidgetService)
   - le pagine degli applicativi che aprono un periodo (es. presenze: calendario, anomalie, quadratura) partono da
     questo periodo se c'e', altrimenti dal mese corrente come sempre
 Tutto il local storage puo' mancare (navigazione privata, dati del sito bloccati): in quel caso il periodo e' nullo.
*/
@Injectable({
  providedIn: 'root'
})
export class PeriodoElaborazioneService {

  private static readonly Chiave = 'nvx-periodo-elaborazione';

  /** periodo corrente (null = non impostato), per chi lo mostra */
  public readonly periodo = signal<PeriodoElaborazione | null>(PeriodoElaborazioneService.Leggi());

  /** periodo salvato, null se non impostato o non leggibile */
  public static Leggi(): PeriodoElaborazione | null {
    try {
      const testo = localStorage.getItem(PeriodoElaborazioneService.Chiave);
      if (!testo)
        return null;
      const p = JSON.parse(testo) as PeriodoElaborazione;
      return Number.isInteger(p?.anno) && Number.isInteger(p?.mese) && p.mese >= 1 && p.mese <= 12 && p.anno >= 1900 && p.anno <= 2999
        ? { anno: p.anno, mese: p.mese }
        : null;
    } catch {
      return null;
    }
  }

  public Imposta(anno: number, mese: number): void {
    try {
      localStorage.setItem(PeriodoElaborazioneService.Chiave, JSON.stringify({ anno, mese }));
    } catch { /* storage non disponibile */ }
    this.periodo.set(PeriodoElaborazioneService.Leggi());
  }

  /** il periodo torna nullo (es. widget tolto dalla dashboard) */
  public Azzera(): void {
    try {
      localStorage.removeItem(PeriodoElaborazioneService.Chiave);
    } catch { /* storage non disponibile */ }
    this.periodo.set(null);
  }
}
