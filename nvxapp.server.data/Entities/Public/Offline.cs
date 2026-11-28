using System.ComponentModel.DataAnnotations;

namespace nvxapp.server.data.Entities.Public
{
    /*
     Lavoro senza rete (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_OFFLINE.md).
        - OfflineDevice        : credenziale "offline" di un dispositivo, con cui i moduli possono ricevere dati raccolti senza rete
        - OfflineCompanySetting: interruttore dell'azienda (attivo se non c'e' la riga)
    */

    /// <summary>
    /// Credenziale offline di un dispositivo: token personale e revocabile che appartiene a un utente (e alla sua azienda)
    /// e vale SOLO sugli endpoint che lo ammettono esplicitamente (schema "DeviceOffline"). Del token si salva
    /// solo l'impronta (SHA-256): il valore si vede una volta sola, alla registrazione.
    /// Un dispositivo (DeviceId) ha al massimo una credenziale attiva: una nuova registrazione sostituisce la precedente.
    /// </summary>
    public class OfflineDevice : BaseEntity
    {
        /// <summary>utente a cui appartiene la credenziale (e per cui i moduli ricevono i dati)</summary>
        [Required]
        [MaxLength(450)]
        public string IdAspNetUsers { get; set; } = string.Empty;

        [Required]
        public int IdCompany { get; set; }

        public int? IdDealer { get; set; }
        public int? IdFinancialAdvisor { get; set; }

        [MaxLength(64)]
        public string? Tenant { get; set; }

        /// <summary>identificativo del dispositivo, generato dal client e conservato sul dispositivo</summary>
        [Required]
        [MaxLength(64)]
        public string DeviceId { get; set; } = string.Empty;

        /// <summary>nome leggibile del dispositivo (es. "Telefono di Mario")</summary>
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        /// <summary>impronta SHA-256 del token, in esadecimale</summary>
        [Required]
        [MaxLength(64)]
        public string TokenHash { get; set; } = string.Empty;

        /// <summary>primi caratteri del token, per riconoscerlo nell'elenco</summary>
        [Required]
        [MaxLength(16)]
        public string TokenPrefix { get; set; } = string.Empty;

        /// <summary>impronta (SHA-256) del security stamp dell'utente alla registrazione: se l'utente cambia password la credenziale non vale piu'</summary>
        [Required]
        [MaxLength(64)]
        public string StampHash { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime? RevokedAt { get; set; }
        public DateTime? LastUsedAt { get; set; }
    }

    /// <summary>Lavoro senza rete dell'azienda: una riga per azienda; senza riga la funzione e' attiva (decisione OFF-D1, siamo in beta).</summary>
    public class OfflineCompanySetting : BaseEntity
    {
        [Required]
        public int IdCompany { get; set; }

        public bool Enabled { get; set; } = true;

        /// <summary>
        /// PIN locale: se attivo, chi registra il dispositivo sceglie un PIN (4-6 cifre) che sul dispositivo serve per aprire le pagine
        /// del lavoro senza rete. Il PIN resta solo sul dispositivo (impronta con sale): il server non lo conosce. Spento di default.
        /// </summary>
        public bool PinRequired { get; set; }
    }
}
