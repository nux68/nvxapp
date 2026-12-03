import { Injectable } from '@angular/core';
import { GenericRequest } from '../../ClientServer-Service/ModelsBase/generic-request';
import { Par_Festivita_GetAllInModel, Par_FestivitaModel, TipoFestivita } from '../../ClientServer-Service/GestionePresenze/Par_Festivita/Models/par-festivita-model';
import { ParFestivitaService } from '../../ClientServer-Service/GestionePresenze/Par_Festivita/par-festivita.service';
import { AuthService } from '../infrastructure/auth.service';

/*
 Festivita' del calendario dell'azienda (Par_Festivita) per evidenziarle nei calendari delle presenze
 (cartellino dell'utente, dell'amministratore e calendario HR): stesse regole del server
 (GestionePresenzeFestivita.IsFestivita): data ricorrente (giorno e mese), data singola, Pasquetta.
 Le festivita' si leggono una volta e restano in memoria finche' non cambiano utente o azienda (login, "lavora come"):
 il token si rinnova a ogni risposta del server, quindi si confrontano utente e azienda scritti nel token, non il token.
*/
@Injectable({
  providedIn: 'root'
})
export class FestivitaCalendarioService {

  private festivita: Par_FestivitaModel[] = [];
  private caricate = false;
  private inCaricamento = false;
  private chiaveCaricata: string | null = null;

  constructor(private parFestivitaService: ParFestivitaService,
              private authService: AuthService) {
    this.authService.Token$.subscribe(token => {
      // altra persona o altra azienda (o uscita): si rileggono
      if (FestivitaCalendarioService.Chiave(token) !== this.chiaveCaricata) {
        this.caricate = false;
        this.festivita = [];
      }
    });
  }

  /** legge le festivita' dell'azienda (una volta); al termine chiama dopo(), se indicato */
  public Carica(dopo?: () => void): void {
    if (this.caricate || this.inCaricamento || !this.authService.Token) {
      if (this.caricate) dopo?.();
      return;
    }
    this.inCaricamento = true;
    const chiave = FestivitaCalendarioService.Chiave(this.authService.Token);
    this.parFestivitaService.GetAll(new GenericRequest<Par_Festivita_GetAllInModel>(Par_Festivita_GetAllInModel)).subscribe({
      next: res => {
        this.festivita = res.success && res.data ? res.data.par_Festivita ?? [] : [];
        this.caricate = true;
        this.chiaveCaricata = chiave;
        this.inCaricamento = false;
        dopo?.();
      },
      error: () => { this.inCaricamento = false; }
    });
  }

  /** utente e azienda del token (JWT: claim "sub" e "company"); null senza token */
  private static Chiave(token: string | null): string | null {
    if (!token) return null;
    try {
      const parte = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
      const dati = JSON.parse(atob(parte + '='.repeat((4 - parte.length % 4) % 4)));
      return `${dati.sub ?? ''}|${dati.company ?? ''}`;
    } catch {
      return token;
    }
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
