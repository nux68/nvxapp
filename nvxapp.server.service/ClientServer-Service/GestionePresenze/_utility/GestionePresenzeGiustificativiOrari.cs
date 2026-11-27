using nvxapp.server.data.Entities.Tenant;

namespace nvxapp.server.service.ClientServer_Service.GestionePresenze._utility
{
    /// <summary>
    /// Regole sull'ora di inizio ("dalle") dei giustificativi a ore (ANALISI_ATTENDANCETRACKING_GIUSTIFICATIVI_ORARI.md).
    /// Funzioni pure.
    /// </summary>
    public static class GestionePresenzeGiustificativiOrari
    {
        /// <summary>
        /// Un giustificativo a ore (non a giornata intera) ha un intervallo [dalle, dalle + ore] nel giorno: l'ora di inizio e'
        /// obbligatoria. Non ce l'hanno i giustificativi a importo, le autorizzazioni alle ore in piu' e la pausa non fruita
        /// (nessuna collocazione nel giorno); la giornata intera la decide chi chiama.
        /// </summary>
        public static bool RichiedeDalle(TipoValore tipo, bool autorizzaStraordinario, bool annullaPausa) =>
            tipo != TipoValore.Importo && !autorizzaStraordinario && !annullaPausa;

        /// <summary>"HH:mm" (o "H:mm") -> ora di inizio nel giorno; false se vuota o fuori dalle 24 ore.</summary>
        public static bool TryParseDalle(string? valore, out TimeSpan dalle)
        {
            dalle = TimeSpan.Zero;
            if (string.IsNullOrWhiteSpace(valore))
                return false;
            return (TimeSpan.TryParseExact(valore.Trim(), @"h\:mm", null, out dalle) ||
                    TimeSpan.TryParseExact(valore.Trim(), @"hh\:mm", null, out dalle)) &&
                   dalle >= TimeSpan.Zero && dalle < TimeSpan.FromHours(24);
        }

        public static string Formatta(TimeSpan dalle) => $"{(int)dalle.TotalHours:D2}:{dalle.Minutes:D2}";
    }
}
