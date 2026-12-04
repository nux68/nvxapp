using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace nvxapp.server.data.Entities.Public
{
    /*
     Monitoraggio dell'utilizzo (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_MONITORAGGIO.md), schema "monitor".
        - Mon_AccessEvent    : login riusciti e falliti, logout, inizio e fine di "lavora come", rinnovi offline
        - Mon_UsageEvent     : pagine visitate e funzioni usate (solo per contare: le viste sono per azienda)
        - Mon_UsageDaily     : aggregato giornaliero di Mon_UsageEvent (resta dopo la scadenza degli eventi)
        - Mon_AssistantEvent : comandi dell'assistente (intento, esito, durata) e frasi non capite (mascherate)
        - Mon_ApiStat        : chiamate alle API aggregate per ora ed endpoint
        - Mon_ErrorGroup     : errori del server e del browser raggruppati per firma
        - Mon_JobRun         : esecuzioni dei job di manutenzione
        - Mon_AuditEvent     : operazioni delicate
        - Mon_AiCallEvent    : chiamate al LLM (provider, modello, tipo chat o visione, token in e out, esito, durata), per azienda
        - Mon_AiUsageDaily   : aggregato giornaliero di Mon_AiCallEvent (resta dopo la scadenza degli eventi)
     Nessun contenuto dei dati di lavoro: solo rotte, codici, esiti e tempi (decisione D3).
     Le righe non derivano da BaseEntity: si scrivono a gruppi dal servizio in background e non si modificano.
    */

    public enum MonAccessType
    {
        Login = 0,
        LoginFailed = 1,
        Logout = 2,
        ImpersonateStart = 3,
        ImpersonateEnd = 4,
        Offline = 5,
    }

    public enum MonUsageType
    {
        Page = 0,
        Function = 1,
    }

    public enum MonErrorSource
    {
        Server = 0,
        Client = 1,
    }

    /// <summary>tipo di modello usato da una chiamata AI</summary>
    public enum MonAiKind
    {
        Chat = 0,
        Vision = 1,
    }

    /// <summary>tipo di dispositivo ricavato dal user agent</summary>
    public enum MonDevice
    {
        Unknown = 0,
        Desktop = 1,
        Mobile = 2,
        Tablet = 3,
    }

    public class Mon_AccessEvent
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        public DateTime Data { get; set; }

        public MonAccessType Type { get; set; }

        /// <summary>utente con cui si lavora (null = login fallito di un nome utente inesistente)</summary>
        [MaxLength(450)]
        public string? IdAspNetUsers { get; set; }

        /// <summary>utente che ha fatto il login (diverso se "lavora come")</summary>
        [MaxLength(450)]
        public string? IdAspNetUsersLogin { get; set; }

        /// <summary>nome utente (copiato: leggibile anche dopo la cancellazione; per i falliti il nome digitato)</summary>
        [MaxLength(256)]
        public string? UserName { get; set; }

        public int? IdCompany { get; set; }

        [MaxLength(100)]
        public string? Reason { get; set; }

        [MaxLength(64)]
        public string? Ip { get; set; }

        public MonDevice Device { get; set; }

        [MaxLength(60)]
        public string? Browser { get; set; }

        /// <summary>web, app installata, offline, mcp</summary>
        [MaxLength(20)]
        public string? Channel { get; set; }
    }

    public class Mon_UsageEvent
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        public DateTime Data { get; set; }

        /// <summary>serve solo a contare gli utenti distinti (D7)</summary>
        [MaxLength(450)]
        public string? IdAspNetUsers { get; set; }

        public int? IdCompany { get; set; }

        [MaxLength(40)]
        public string? Role { get; set; }

        /// <summary>applicativo (ApplicationType) ricavato dalla rotta o dal codice funzione; null = funzioni base</summary>
        public int? Application { get; set; }

        public MonUsageType Type { get; set; }

        /// <summary>rotta senza parametri (es. /timesheetpoweradmin) o codice funzione (es. at.timbratura)</summary>
        [Required]
        [MaxLength(150)]
        public string Code { get; set; } = string.Empty;

        public MonDevice Device { get; set; }

        [MaxLength(20)]
        public string? Channel { get; set; }

        /// <summary>evento del SuperUser o in "lavora come": escluso dalle statistiche (D10)</summary>
        public bool Excluded { get; set; }
    }

    public class Mon_UsageDaily
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        public DateTime Day { get; set; }

        public int? IdCompany { get; set; }

        public int? Application { get; set; }

        public MonUsageType Type { get; set; }

        [Required]
        [MaxLength(150)]
        public string Code { get; set; } = string.Empty;

        [MaxLength(40)]
        public string? Role { get; set; }

        public MonDevice Device { get; set; }

        [MaxLength(20)]
        public string? Channel { get; set; }

        public int Events { get; set; }

        public int Users { get; set; }
    }

    public class Mon_AssistantEvent
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        public DateTime Data { get; set; }

        [MaxLength(450)]
        public string? IdAspNetUsers { get; set; }

        public int? IdCompany { get; set; }

        /// <summary>intento eseguito; null = frase non capita</summary>
        [MaxLength(100)]
        public string? Intent { get; set; }

        public bool Understood { get; set; }

        public bool Success { get; set; }

        /// <summary>testo o voce (se il client lo comunica)</summary>
        [MaxLength(20)]
        public string? Channel { get; set; }

        [MaxLength(150)]
        public string? Page { get; set; }

        public int DurationMs { get; set; }

        /// <summary>solo per le frasi non capite: testo mascherato (nomi, numeri, email), al massimo 300 caratteri</summary>
        [MaxLength(300)]
        public string? Phrase { get; set; }

        public bool Excluded { get; set; }
    }

    public class Mon_ApiStat
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        /// <summary>inizio dell'ora</summary>
        public DateTime Hour { get; set; }

        [Required]
        [MaxLength(150)]
        public string Endpoint { get; set; } = string.Empty;

        public int Calls { get; set; }

        public int Errors4xx { get; set; }

        /// <summary>risposte 5xx e chiamate terminate con un errore tecnico (GenericResult con errore)</summary>
        public int Errors5xx { get; set; }

        public long TotalMs { get; set; }

        public int MaxMs { get; set; }

        /// <summary>chiamate oltre 1 secondo</summary>
        public int Slow { get; set; }
    }

    public class Mon_ErrorGroup
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        public MonErrorSource Source { get; set; }

        /// <summary>firma del gruppo (es. "AccountService.Login|NullReferenceException")</summary>
        [Required]
        [MaxLength(300)]
        public string Signature { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Message { get; set; }

        [MaxLength(150)]
        public string? Page { get; set; }

        public DateTime FirstSeen { get; set; }

        public DateTime LastSeen { get; set; }

        public int Count { get; set; }

        /// <summary>codice dell'ultima chiamata (GUID del log, i primi 8 caratteri compaiono anche all'utente)</summary>
        [MaxLength(40)]
        public string? LastGuid { get; set; }

        public int? LastIdCompany { get; set; }

        [MaxLength(40)]
        public string? Version { get; set; }
    }

    public class Mon_JobRun
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Job { get; set; } = string.Empty;

        public DateTime Start { get; set; }

        public DateTime End { get; set; }

        public bool Success { get; set; }

        public int? Items { get; set; }

        [MaxLength(1000)]
        public string? Error { get; set; }
    }

    public class Mon_AuditEvent
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        public DateTime Data { get; set; }

        [MaxLength(450)]
        public string? IdAspNetUsersLogin { get; set; }

        [MaxLength(256)]
        public string? UserNameLogin { get; set; }

        [MaxLength(450)]
        public string? IdAspNetUsers { get; set; }

        [MaxLength(256)]
        public string? UserName { get; set; }

        public int? IdCompany { get; set; }

        /// <summary>codice dell'operazione (es. impersonate.start, license.activate, company.delete)</summary>
        [Required]
        [MaxLength(60)]
        public string Operation { get; set; } = string.Empty;

        [MaxLength(60)]
        public string? ObjectType { get; set; }

        [MaxLength(60)]
        public string? ObjectId { get; set; }

        /// <summary>riassunto senza dati personali</summary>
        [MaxLength(500)]
        public string? Summary { get; set; }
    }

    /// <summary>
    /// Chiamata al LLM (un provider esterno o locale). Nessun utente (D7) e nessun contenuto del prompt: solo azienda, modello,
    /// token e tempi. IdCompany null = chiamata di sistema o di job senza azienda.
    /// </summary>
    public class Mon_AiCallEvent
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        public DateTime Data { get; set; }

        public int? IdCompany { get; set; }

        /// <summary>provider (chiave di configurazione: AI_groq, AI_deepseek, AI_openrouter, AI_local)</summary>
        [Required]
        [MaxLength(40)]
        public string Provider { get; set; } = string.Empty;

        [Required]
        [MaxLength(150)]
        public string Model { get; set; } = string.Empty;

        public MonAiKind Kind { get; set; }

        /// <summary>token del prompt letti dalla risposta del provider; null = non comunicati (non si stimano)</summary>
        public int? TokenIn { get; set; }

        /// <summary>token della risposta letti dalla risposta del provider; null = non comunicati</summary>
        public int? TokenOut { get; set; }

        public bool Success { get; set; }

        public int DurationMs { get; set; }

        /// <summary>funzione che ha chiamato (nome dello schema JSON o "chat"), breve</summary>
        [MaxLength(60)]
        public string? Origin { get; set; }
    }

    public class Mon_AiUsageDaily
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        public DateTime Day { get; set; }

        public int? IdCompany { get; set; }

        [Required]
        [MaxLength(40)]
        public string Provider { get; set; } = string.Empty;

        [Required]
        [MaxLength(150)]
        public string Model { get; set; } = string.Empty;

        public MonAiKind Kind { get; set; }

        public int Calls { get; set; }

        public int Errors { get; set; }

        public long TokenIn { get; set; }

        public long TokenOut { get; set; }
    }
}
