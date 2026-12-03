import { Injectable } from '@angular/core';
import { GenericRequest } from '../../ClientServer-Service/ModelsBase/generic-request';
import { Par_Festivita_GetAllInModel, Par_FestivitaModel, TipoFestivita } from '../../ClientServer-Service/GestionePresenze/Par_Festivita/Models/par-festivita-model';
import { ParFestivitaService } from '../../ClientServer-Service/GestionePresenze/Par_Festivita/par-festivita.service';
import { AuthService } from '../infrastructure/auth.service';

/*
 Festivita' del calendario dell'azienda (Par_Festivita) per evidenziarle nei calendari delle presenze
 (cartellino dell'utente, dell'amministratore e calendario HR): stesse regole del server
 (GestionePresenzeFestivita.IsFestivita): data ricorrente (giorno e mese), data singola, Pasquetta.
 Si rileggono ogni volta che si entra in un calendario (poche righe): niente memoria legata al token, che si rinnova a
 ogni risposta e cambia con il login e con "lavora come" (una lettura fatta con il token del login, ancora senza
 azienda, restava vuota per sempre).
*/
@Injectable({
  providedIn: 'root'
})
export class FestivitaCalendarioService {

  private festivita: Par_FestivitaModel[] = [];
  private richiesta = 0;

  constructor(private parFestivitaService: ParFestivitaService,
              private authService: AuthService) { }

  /** rilegge le festivita' dell'azienda corrente; al termine chiama dopo(), se indicato */
  public Carica(dopo?: () => void): void {
    if (!this.authService.Token)
      return;
    const n = ++this.richiesta;
    this.parFestivitaService.GetAll(new GenericRequest<Par_Festivita_GetAllInModel>(Par_Festivita_GetAllInModel)).subscribe({
      next: res => {
        // vale solo l'ultima lettura (si puo' entrare e uscire in fretta, o cambiare utente)
        if (n !== this.richiesta) return;
        this.festivita = res.success && res.data ? res.data.par_Festivita ?? [] : [];
        dopo?.();
      }
    });
  }

  /** il giorno e' festivo per il calendario dell'azienda */
  public IsFestivo(giorno: Date | null | undefined): boolean {
    return !!this.Festivita(giorno);
  }

  /** festivita' del giorno (per il titolo al passaggio del mouse), null se non e' festivo */
  public Festivita(giorno: Date | null | undefined): Par_FestivitaModel | null {
    if (!giorno || this.festivita.length === 0) return null;
    const g = new Date(giorno.getFullYear(), giorno.getMonth(), giorno.getDate());
    for (const f of this.festivita) {
      const d = f.data ? new Date(f.data.substring(0, 10) + 'T00:00:00') : null;
      switch (f.tipoFestivita) {
        case TipoFestivita.DataRicorrente:
          if (d && d.getMonth() === g.getMonth() && d.getDate() === g.getDate()) return f;
          break;
        case TipoFestivita.DataSingola:
          if (d && d.getFullYear() === g.getFullYear() && d.getMonth() === g.getMonth() && d.getDate() === g.getDate()) return f;
          break;
        case TipoFestivita.Pasquetta: {
          const p = FestivitaCalendarioService.Pasqua(g.getFullYear());
          p.setDate(p.getDate() + 1);
          if (p.getMonth() === g.getMonth() && p.getDate() === g.getDate()) return f;
          break;
        }
      }
    }
    return null;
  }

  /** domenica di Pasqua (algoritmo di Meeus/Jones/Butcher, come il server) */
  public static Pasqua(anno: number): Date {
    const a = anno % 19, b = Math.floor(anno / 100), c = anno % 100;
    const d = Math.floor(b / 4), e = b % 4, f = Math.floor((b + 8) / 25), g = Math.floor((b - f + 1) / 3);
    const h = (19 * a + b - d - g + 15) % 30;
    const i = Math.floor(c / 4), k = c % 4;
    const l = (32 + 2 * e + 2 * i - h - k) % 7;
    const m = Math.floor((a + 11 * h + 22 * l) / 451);
    const mese = Math.floor((h + l - 7 * m + 114) / 31);
    const giorno = ((h + l - 7 * m + 114) % 31) + 1;
    return new Date(anno, mese - 1, giorno);
  }
}
