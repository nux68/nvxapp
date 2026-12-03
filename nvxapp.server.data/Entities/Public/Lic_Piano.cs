using System.ComponentModel.DataAnnotations;

namespace nvxapp.server.data.Entities.Public
{
    /*
     Piano di un listino (ANALISI_INFRASTRUCTURE_LICENZE.md §3.1, §5): uno per livello (Free, Standard, Pro).
        - Codice, Descrizione: etichette modificabili da chi gestisce il listino
        - PrezzoMensile, PrezzoAnnuale: Free sempre 0
        - limiti del piano, null = illimitati (§5.1): MaxUtenti (Presenze), MaxClienti (CRM), MaxSpazioMB (Documentale);
          il Cumulativo li usa tutti e tre, un listino di una sola funzione solo il suo
        - limiti non legati a una funzione (ANALISI_INFRASTRUCTURE_LICENZE.md §5.2), valgono per l'azienda: MaxDomandeAIMese (domande
          alla chat AI al mese, null = illimitate) ed EmailNotifiche (false = le notifiche non partono via email)
        - limiti del Documentale (§5.2), solo per il Documentale e il Cumulativo: MaxFileMB (dimensione massima di un file) e
          MaxVersioni (versioni massime per documento), null = illimitati
        - altri limiti dell'azienda (§5.2, offerta Free), ogni listino li ha: MaxSedi, MaxReparti, MaxDipendentiSenzaAccesso (dipendenti in
          anagrafica senza utente collegato), null = illimitati; GiorniExport = dopo quanti giorni si cancellano i file degli export
          generati (null = non si cancellano in automatico per questo piano)
    */
    public class Lic_Piano : BaseEntity
    {
        public int IdListino { get; set; }
        public Lic_Listino? ListinoNavigation { get; set; }

        public LivelloLicenza Livello { get; set; }

        [Required]
        [MaxLength(20)]
        public string Codice { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? Descrizione { get; set; }

        public int Ordine { get; set; }

        public decimal PrezzoMensile { get; set; }

        public decimal PrezzoAnnuale { get; set; }

        public int? MaxUtenti { get; set; }

        public int? MaxClienti { get; set; }

        public int? MaxSpazioMB { get; set; }

        public int? MaxDomandeAIMese { get; set; }

        public bool EmailNotifiche { get; set; } = true;

        public int? MaxFileMB { get; set; }

        public int? MaxVersioni { get; set; }

        // lunghezza massima delle risposte AI in token, per ogni chiamata al fornitore (null = predefinito del fornitore)
        public int? MaxTokenRisposta { get; set; }

        public int? MaxSedi { get; set; }

        public int? MaxReparti { get; set; }

        public int? MaxDipendentiSenzaAccesso { get; set; }

        public int? GiorniExport { get; set; }

        public bool Attivo { get; set; } = true;
    }
}
