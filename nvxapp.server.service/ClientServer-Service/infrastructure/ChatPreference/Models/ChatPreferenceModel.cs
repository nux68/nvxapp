using nvxapp.server.data.Entities.Public;
using nvxapp.server.service.ClientServer_Service.ModelsBase;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.ChatPreference.Models
{
    // Preferenze "Chat e voce" dell'utente corrente (ANALISI_INFRASTRUCTURE_CHAT_AI_ASSISTENTE.md, piano passo passo, passo 1)

    public class ChatPreferenceModel
    {
        /// <summary>cosa compare nel FAB; senza scelta salvata: ChatVocale</summary>
        public ModalitaChatVoce Modalita { get; set; } = ModalitaChatVoce.ChatVocale;
    }

    public class ChatPreferenceGetInModel
    {
    }

    public class ChatPreferenceGetOutModel : ModelResult
    {
        public ChatPreferenceModel ChatPreference { get; set; } = new();
    }

    public class ChatPreferencePutInModel
    {
        public ChatPreferenceModel ChatPreference { get; set; } = new();
    }

    public class ChatPreferencePutOutModel : ModelResult
    {
        public ChatPreferenceModel ChatPreference { get; set; } = new();
    }
}
