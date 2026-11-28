using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Helpers;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.Offline.Models
{
    // Lavoro senza rete (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_OFFLINE.md): modelli delle pagine del client
    // (registrazione del dispositivo, "I miei dispositivi", revoca dell'HR, impostazione dell'azienda).

    /// <summary>credenziale offline nell'elenco: il valore del token non c'e' mai (si vede una volta sola, alla registrazione)</summary>
    public class OfflineDeviceModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        /// <summary>primi caratteri del token, per riconoscerlo</summary>
        public string TokenPrefix { get; set; } = string.Empty;
        /// <summary>utente a cui appartiene (utile nell'elenco dell'HR)</summary>
        public string UserName { get; set; } = string.Empty;
        public string DeviceId { get; set; } = string.Empty;
        /// <summary>azienda per cui e' stata rilasciata</summary>
        public int IdCompany { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime? RevokedAt { get; set; }
        public DateTime? LastUsedAt { get; set; }
        /// <summary>"active", "expired" o "revoked"</summary>
        public string State { get; set; } = string.Empty;
    }

    // ---- registrazione ----------------------------------------------------------------------------

    public class OfflineDeviceRegisterInModel
    {
        /// <summary>identificativo del dispositivo generato dal client (da 16 a 64 caratteri: lettere, cifre, trattini)</summary>
        public string DeviceId { get; set; } = string.Empty;
        /// <summary>nome leggibile (es. "Telefono di Mario")</summary>
        public string Name { get; set; } = string.Empty;
    }

    public class OfflineDeviceRegisterOutModel : ModelResult
    {
        /// <summary>falso = il lavoro senza rete e' spento per l'azienda (o non ammesso per questo accesso): nessuna credenziale rilasciata</summary>
        public bool Enabled { get; set; }
        /// <summary>l'azienda chiede il PIN locale: il client lo fa scegliere (se non c'e' gia') e ne salva solo l'impronta; il server non lo conosce</summary>
        public bool PinRequired { get; set; }
        /// <summary>valore della credenziale: restituito solo qui, non e' piu' leggibile in seguito</summary>
        [LogSensitive]
        public string Token { get; set; } = string.Empty;
        public OfflineDeviceModel? OfflineDevice { get; set; }
    }

    // ---- elenco e revoca dell'utente --------------------------------------------------------------

    public class OfflineDeviceListInModel
    {
        /// <summary>anche le credenziali revocate o scadute</summary>
        public bool ShowAll { get; set; }
    }

    public class OfflineDeviceListOutModel : ModelResult
    {
        public List<OfflineDeviceModel> OfflineDevice { get; set; } = new();
    }

    public class OfflineDeviceRevokeInModel
    {
        /// <summary>id della credenziale (elenco "I miei dispositivi")</summary>
        public int Id { get; set; }
        /// <summary>in alternativa all'id: il dispositivo da cui si esce (logout); vale solo per le proprie credenziali</summary>
        public string? DeviceId { get; set; }
    }

    public class OfflineDeviceRevokeOutModel : ModelResult
    {
    }

    // ---- revoca dell'HR ---------------------------------------------------------------------------

    public class OfflineDeviceUserListInModel
    {
        /// <summary>utente (collegato all'azienda corrente) di cui si vogliono i dispositivi</summary>
        public string IdAspNetUsers { get; set; } = string.Empty;
    }

    public class OfflineDeviceUserListOutModel : ModelResult
    {
        public List<OfflineDeviceModel> OfflineDevice { get; set; } = new();
    }

    public class OfflineDeviceUserRevokeInModel
    {
        public string IdAspNetUsers { get; set; } = string.Empty;
        /// <summary>0 = tutte le credenziali attive dell'utente nell'azienda corrente</summary>
        public int Id { get; set; }
    }

    public class OfflineDeviceUserRevokeOutModel : ModelResult
    {
        public int Revoked { get; set; }
    }

    // ---- verifica della credenziale (esempio di endpoint DeviceOffline) --------------------------

    public class OfflineDevicePingInModel
    {
    }

    public class OfflineDevicePingOutModel : ModelResult
    {
        /// <summary>sempre vero se la risposta arriva: la credenziale e' valida</summary>
        public bool Valid { get; set; } = true;
        public DateTime ExpiresAt { get; set; }
    }

    // ---- impostazione dell'azienda ----------------------------------------------------------------

    public class OfflineCompanySettingModel
    {
        public bool Enabled { get; set; } = true;
        /// <summary>PIN locale per aprire le pagine del lavoro senza rete (spento di default)</summary>
        public bool PinRequired { get; set; }
    }

    public class OfflineCompanySettingGetInModel
    {
    }

    public class OfflineCompanySettingGetOutModel : ModelResult
    {
        public OfflineCompanySettingModel OfflineCompanySetting { get; set; } = new();
    }

    public class OfflineCompanySettingPutInModel
    {
        public OfflineCompanySettingModel OfflineCompanySetting { get; set; } = new();
    }

    public class OfflineCompanySettingPutOutModel : ModelResult
    {
        public OfflineCompanySettingModel OfflineCompanySetting { get; set; } = new();
    }
}
