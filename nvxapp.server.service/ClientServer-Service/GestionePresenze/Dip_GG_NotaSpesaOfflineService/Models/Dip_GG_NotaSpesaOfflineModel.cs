using nvxapp.server.service.Helpers;
using nvxapp.server.service.ClientServer_Service.ModelsBase;

namespace nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_NotaSpesaOfflineService.Models
{
    // nota spese compilata senza rete e inviata al ritorno della rete (ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OFFLINE.md)
    public class Dip_GG_NotaSpesaOffline_InviaInModel
    {
        // id univoco generato dal dispositivo (anti-doppione)
        public string IdDispositivo { get; set; } = string.Empty;
        // corpo della nota (Dip_GG_Richiesta_Body_NotaSpesa in JSON) con spese e allegati in base64, come nell'invio normale
        [LogSensitive] // contiene i giustificativi (file) in base64: mai nel log
        public string Dati { get; set; } = string.Empty;
        // ora del dispositivo alla compilazione (ISO locale): solo informativa
        public string? DataDispositivo { get; set; }
    }

    public class Dip_GG_NotaSpesaOffline_InviaOutModel : ModelResult
    {
        // l'id del dispositivo era gia' stato ricevuto: la nota esiste gia', non ne e' stata creata un'altra
        public bool Duplicato { get; set; }
        // lo stesso id e' in elaborazione adesso (invio contemporaneo): la nota non e' stata scartata, il client riprova piu' tardi
        public bool InCorso { get; set; }
        /// <summary>rifiuto definitivo del server (errore di regola, motivo nei messaggi); ogni altro errore e' temporaneo e la coda riprova</summary>
        public bool Scartata { get; set; }
        public int? IdDip_GG_Richiesta { get; set; }
    }
}
