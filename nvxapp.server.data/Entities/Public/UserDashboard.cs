using System.ComponentModel.DataAnnotations;

namespace nvxapp.server.data.Entities.Public
{
    /*
     Dashboard di un utente (ANALISI_INFRASTRUCTURE_WIDGET.md, ANALISI_INFRASTRUCTURE_DASHBOARD.md §6c): i widget e i
     collegamenti scelti, nell'ordine in cui compaiono. Una sola per utente, per tutti i ruoli: non dipende dall'azienda
     (i widget mostrano i dati dell'azienda in cui l'utente sta lavorando).
        - IdAspNetUsers: utente (unico)
        - Widgets      : chiavi dei widget in formato JSON (es. ["infrastructure.askAssistant","documents.storage"])
     Il server non conosce il catalogo dei widget (lo dichiara il client di ogni ramo): salva le chiavi cosi' come
     arrivano, dopo il controllo del formato. Nessuna riga = l'utente non ha ancora configurato: valgono i widget
     predefiniti del catalogo. Una riga con elenco vuoto = dashboard volutamente vuota.
     Senza navigation: i contesti degli applicativi mappano AspNetUsers e non devono scoprire la tabella.
    */
    public class UserDashboard : BaseEntity
    {
        [Required]
        [MaxLength(450)]
        public string IdAspNetUsers { get; set; } = string.Empty;

        [Required]
        [MaxLength(4000)]
        public string Widgets { get; set; } = "[]";
    }
}
