using nvxapp.server.data.Entities.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Account;
using nvxapp.server.service.ClientServer_Service.Infrastructure.ChatAI;
using nvxapp.server.service.ClientServer_Service.Infrastructure.ChatAI.Commands;
using nvxapp.server.service.ClientServer_Service.Infrastructure.ChatAI.Models;

namespace nvxapp.server.service.ClientServer_Service.ChatAiHandler.infrastructure
{
    /*
     "impersona <dipendente>" (chat e comandi vocali): lavora come un dipendente dell'azienda corrente, come il pulsante
     "Impersona" delle liste utenti. Solo gli amministratori (ogni ruolo sopra User).
        - il dipendente si cerca per cognome e nome dell'anagrafica o per nome utente (IAccountService.DipendentiImpersonabili)
        - vale la regola "solo chi sta sotto" dell'impersonificazione (PuoLavorareCome), controllata di nuovo da UserLoad
        - nessun dato modificato: il client riceve l'azione "impersonate" con l'id dell'utente e fa UserLoad + cambio utente
    */
    public class ImpersonateHandler : BaseCommandHandler
    {
        private const int MaxElenco = 8;

        private readonly IAccountService _accountService;
        private readonly IChatUserContext _chatUserContext;

        // ruoli che possono usare il comando: tutti tranne User
        private static readonly List<string> RuoliAmministratori =
            Enum.GetNames<RoleCode>().Where(r => r != nameof(RoleCode.User)).ToList();

        // Definizione creata per istanza (handler Scoped): i testi sono nella lingua della richiesta.
        private readonly IntentDefinition _intentDefinition = new()
        {
            Name          = "ImpersonateEmployee",
            DisplayName   = ChatAIMessages.Get("ImpersonateDisplayName"),
            Description   = ChatAIMessages.Get("ImpersonateDescription"),
            Usable4Role   = RuoliAmministratori,
            Category      = ChatAIMessages.Get("ChatCategoryNavigation"),
            CategoryOrder = IntentCategoryOrder.Navigation,
            Keywords      = new() { "impersona", "impersonare", "lavora come", "entra come", "impersonate", "work as", "log in as" },
            Examples      = new() { "impersona Paperino Paolino", "voglio lavorare come Rossi Mario", "entra come il dipendente Bianchi", "impersonate Mario Rossi" },
            RequiresConfirmation = false,
            // l'impersonificazione via MCP ha i suoi strumenti: il comando resta della sola interfaccia
            McpAccess     = McpAccessLevel.Excluded,
            Slots =
            [
                new()
                {
                    Name              = "employee",
                    Type              = "string",
                    Required          = true,
                    PromptDescription = "cognome e nome (o nome utente) del dipendente da impersonare, come detto dall'utente",
                    Question          = ChatAIMessages.Get("ImpersonateEmployeeQuestion"),
                    Label             = ChatAIMessages.Get("ImpersonateEmployeeLabel"),
                    HasRelevantContent = msg => msg.Trim().Length > 0
                }
            ]
        };

        public ImpersonateHandler(IAccountService accountService, IChatUserContext chatUserContext)
        {
            _accountService = accountService;
            _chatUserContext = chatUserContext;
        }

        public override IntentDefinition IntentDefinition => _intentDefinition;

        public override async Task<CommandResult> ExecuteAsync(Dictionary<string, string> slots)
        {
            // i servizi non controllano i ruoli del comando: lo fa il comando (e UserLoad rifa' il controllo sul server)
            if (!_chatUserContext.IsInRole(RuoliAmministratori.ToArray()) || !await _accountService.PuoImpersonareQualcuno())
                return CommandResult.Fail(ChatAIMessages.Get("ImpersonateNotAllowed"));

            var nome = slots.GetValueOrDefault("employee", string.Empty).Trim();
            if (nome.Length == 0)
                return CommandResult.Fail(ChatAIMessages.Get("ImpersonateEmployeeQuestion"));

            var trovati = await _accountService.DipendentiImpersonabili(nome, MaxElenco + 1);
            if (trovati.Count == 0)
                return CommandResult.Fail(ChatAIMessages.Get("ImpersonateNotFound", nome));
            if (trovati.Count > 1)
                return CommandResult.Fail(ChatAIMessages.Get("ImpersonateAmbiguous",
                    trovati.Count > MaxElenco ? $"{MaxElenco}+" : trovati.Count.ToString(), nome,
                    string.Join(", ", trovati.Take(MaxElenco).Select(t => t.Nominativo))));

            var dipendente = trovati[0];
            return CommandResult.Ok(ChatAIMessages.Get("ImpersonateStarting", dipendente.Nominativo),
                                    new ClientActionPayload { Action = "impersonate", Value = dipendente.Id });
        }
    }
}
