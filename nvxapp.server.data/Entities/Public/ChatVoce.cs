using System.ComponentModel.DataAnnotations;

namespace nvxapp.server.data.Entities.Public
{
    /*
     Preferenze "Chat e voce" del singolo utente (ANALISI_INFRASTRUCTURE_CHAT_AI_ASSISTENTE.md, piano passo passo, passo 1).
     Tabella in public, una riga per utente (valore uguale su ogni dispositivo e in ogni azienda). Nessuna riga = valgono
     i predefiniti (ModalitaChatVoce.ChatVocale). Gli enum si salvano come interi: i valori non vanno rinumerati.
    */

    /// <summary>cosa compare nel pulsante flottante (FAB) per la chat e la voce</summary>
    public enum ModalitaChatVoce
    {
        /// <summary>ne' chat ne' microfono nel FAB</summary>
        Nessuna = 0,
        /// <summary>solo la chat a finestra, senza microfono</summary>
        Chat = 1,
        /// <summary>chat e microfono (predefinito)</summary>
        ChatVocale = 2,
        /// <summary>assistente: nel FAB ne' chat ne' microfono (l'assistente arriva nei passi successivi)</summary>
        Assistente = 3,
    }

    public class ChatVocePreferenza : BaseEntity
    {
        [Required]
        [MaxLength(450)]
        public string IdAspNetUsers { get; set; } = string.Empty;

        public ModalitaChatVoce Modalita { get; set; } = ModalitaChatVoce.ChatVocale;
    }
}
