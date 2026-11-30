import { TranslocoService } from '@jsverse/transloco';
import { Par_FestivitaModel, TipoFestivita } from '../../ClientServer-Service/GestionePresenze/Par_Festivita/Models/par-festivita-model';

/* Ordine e testo della data delle festivita', comuni alla pagina elenco e alla navigazione della pagina di modifica. */

/** Ordine dell'elenco: ricorrenti per mese/giorno, poi Pasquetta, poi le date singole in ordine cronologico. */
export function chiaveOrdineFestivita(f: Par_FestivitaModel): string {
  return f.tipoFestivita === TipoFestivita.DataRicorrente ? '0' + (f.data ?? '').substring(5, 10)
    : f.tipoFestivita === TipoFestivita.Pasquetta ? '1'
      : '2' + (f.data ?? '');
}

/** Testo della data: giorno e mese per le ricorrenti, data intera per le singole, "Pasqua + 1" per Pasquetta. */
export function quandoFestivita(item: Par_FestivitaModel, transloco: TranslocoService): string {
  if (item.tipoFestivita === TipoFestivita.Pasquetta)
    return transloco.translate('attendance.pages.festivitaList.easterMonday');
  if (!item.data)
    return '';
  const [anno, mese, giorno] = item.data.substring(0, 10).split('-');
  return item.tipoFestivita === TipoFestivita.DataRicorrente
    ? transloco.translate('attendance.pages.festivitaList.everyYear', { date: `${giorno}/${mese}` })
    : `${giorno}/${mese}/${anno}`;
}
