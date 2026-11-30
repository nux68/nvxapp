using nvxapp.server.service.ClientServer_Service.Infrastructure.Account;
using nvxapp.server.service.ClientServer_Service.Infrastructure.ChatAI;
using nvxapp.server.service.ClientServer_Service.Infrastructure.ChatAI.Commands;
using nvxapp.server.service.ClientServer_Service.Infrastructure.ChatAI.Models;

namespace nvxapp.server.service.ClientServer_Service.ChatAiHandler.infrastructure
{
    /*
     "torna ad admin" / "torna amministratore" (chat e comandi vocali): dopo "impersona <dipendente>" riporta all'utente
     del login, come la barra "torna indietro" in alto. Lo puo' usare chiunque (mentre si impersona si ha il ruolo del
     dipendente), ma ha effetto solo se si sta impersonando qualcuno.
        - nessun dato modificato: il client riceve l'azione "returnToAdmin" e torna al primo utente della cronologia
        - UserLoad sul server ammette sempre l'utente del login, quindi non si apre nessun accesso nuovo
    */
    public class ReturnToAdminHandler : BaseCommandHandler
    {
        private readonly IAccountService _accountService;

        // Definizione creata per istanza (handler Scoped): i testi sono nella lingua della richiesta.
        private readonly IntentDefinition _intentDefinition = new()
        {
            Name          = "ReturnToAdmin",
            DisplayName   = ChatAIMessages.Get("ReturnToAdminDisplayName"),
            Description   = ChatAIMessages.Get("ReturnToAdminDescription"),
            Usable4Role   = new List<string> { "*" },
            Category      = ChatAIMessages.Get("ChatCategoryNavigation"),
            CategoryOrder = IntentCategoryOrder.Navigation,
            Keywords      = new() { "torna ad admin", "torna admin", "torna all'admin", "torna amministratore", "torna all'amministratore",
                                    "amministratore", "smetti di impersonare", "back to admin", "stop impersonating" },
            Examples      = new() { "torna ad admin", "torna amministratore", "torna all'amministratore", "smetti di impersonare", "back to admin" },
            RequiresConfirmation = false,
            // comando della sola interfaccia: non pubblicato come strumento MCP
            McpAccess     = nvxapp.server.data.Entities.Public.McpAccessLevel.Excluded,
            Slots         = []
        };

        public ReturnToAdminHandler(IAccountService accountService)
        {
            _accountService = accountService;
        }

        public override IntentDefinition IntentDefinition => _intentDefinition;

        public override Task<CommandResult> ExecuteAsync(Dictionary<string, string> slots)
        {
            if (!_accountService.StaImpersonando())
                return Task.FromResult(CommandResult.Fail(ChatAIMessages.Get("ReturnToAdminNotImpersonating")));

            return Task.FromResult(CommandResult.Ok(ChatAIMessages.Get("ReturnToAdminDone"),
                                                    new ClientActionPayload { Action = "returnToAdmin" }));
        }
    }
}
