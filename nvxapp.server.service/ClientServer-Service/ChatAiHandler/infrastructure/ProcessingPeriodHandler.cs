using System.Globalization;
using System.Text.RegularExpressions;
using nvxapp.server.data.Infrastructure.Tenancy;
using nvxapp.server.service.ClientServer_Service.Infrastructure.ChatAI;
using nvxapp.server.service.ClientServer_Service.Infrastructure.ChatAI.Commands;
using nvxapp.server.service.ClientServer_Service.Infrastructure.ChatAI.Models;

namespace nvxapp.server.service.ClientServer_Service.ChatAiHandler.infrastructure
{
    /*
     "imposta il periodo di elaborazione a ottobre 2026" (chat e comandi vocali): come il widget "Periodo di elaborazione"
     della dashboard, imposta il mese e l'anno con cui si aprono le pagine delle presenze.
        - il periodo si salva nel browser: il server lo riconosce e restituisce l'azione "processingPeriod" (valore "AAAA-MM")
        - riconosce: nome del mese (anno facoltativo: senza, l'anno corrente), "10/2026", "2026-10", "mese corrente",
          "mese scorso", "mese prossimo"
    */
    public class ProcessingPeriodHandler : BaseCommandHandler
    {
        private static readonly Dictionary<string, int> _mesi = new(StringComparer.OrdinalIgnoreCase)
        {
            ["gennaio"] = 1, ["febbraio"] = 2, ["marzo"] = 3, ["aprile"] = 4, ["maggio"] = 5, ["giugno"] = 6,
            ["luglio"] = 7, ["agosto"] = 8, ["settembre"] = 9, ["ottobre"] = 10, ["novembre"] = 11, ["dicembre"] = 12,
            ["january"] = 1, ["february"] = 2, ["march"] = 3, ["april"] = 4, ["may"] = 5, ["june"] = 6,
            ["july"] = 7, ["august"] = 8, ["september"] = 9, ["october"] = 10, ["november"] = 11, ["december"] = 12,
        };

        // Definizione creata per istanza (handler Scoped): i testi sono nella lingua della richiesta.
        private readonly IntentDefinition _intentDefinition = new()
        {
            Name          = "SetProcessingPeriod",
            DisplayName   = ChatAIMessages.Get("ProcessingPeriodDisplayName"),
            Description   = ChatAIMessages.Get("ProcessingPeriodDescription"),
            Usable4Role   = new List<string> { "*" },
            // serve alle pagine delle presenze
            Application   = ApplicationType.AttendanceTracking,
            Category      = ChatAIMessages.Get("ChatCategorySettings"),
            CategoryOrder = IntentCategoryOrder.Settings,
            Keywords      = new() { "periodo di elaborazione", "periodo elaborazione", "mese di elaborazione", "elabora il mese",
                                    "processing period" },
            Examples      = new() { "imposta il periodo di elaborazione a ottobre 2026", "periodo di elaborazione settembre",
                                    "metti il periodo di elaborazione al mese scorso", "set the processing period to October 2026" },
            RequiresConfirmation = false,
            // comando della sola interfaccia: non pubblicato come strumento MCP
            McpAccess     = nvxapp.server.data.Entities.Public.McpAccessLevel.Excluded,
            Slots =
            [
                new()
                {
                    Name              = "period",
                    Type              = "string",
                    Required          = true,
                    PromptDescription = "mese e anno del periodo di elaborazione come detti dall'utente (es. 'ottobre 2026', 'settembre', '10/2026', 'mese scorso', 'mese corrente')",
                    Question          = ChatAIMessages.Get("ProcessingPeriodQuestion"),
                    Label             = ChatAIMessages.Get("ProcessingPeriodLabel"),
                    Normalizer        = v => Riconosci(v, DateTime.Today) is { } p ? $"{p.Anno:D4}-{p.Mese:D2}" : null,
                    HasRelevantContent = msg => Riconosci(msg, DateTime.Today) != null,
                    Validator         = v => Regex.IsMatch(v ?? string.Empty, @"^\d{4}-\d{2}$")
                        ? null
                        : SlotValidationResult.Failed(SlotValidationError.InvalidFormat, ChatAIMessages.Get("ProcessingPeriodQuestion"), "period")
                }
            ]
        };

        public override IntentDefinition IntentDefinition => _intentDefinition;

        /// <summary>mese e anno dal testo; null se non riconosciuto</summary>
        public static (int Anno, int Mese)? Riconosci(string? testo, DateTime oggi)
        {
            var t = (testo ?? string.Empty).Trim().ToLowerInvariant();
            if (t.Length == 0)
                return null;

            // gia' normalizzato o numerico: 2026-10, 10/2026, 10-2026
            var m = Regex.Match(t, @"\b(\d{4})-(\d{1,2})\b");
            if (m.Success && Valido(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value)))
                return (int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));
            m = Regex.Match(t, @"\b(\d{1,2})[/\-.](\d{4})\b");
            if (m.Success && Valido(int.Parse(m.Groups[2].Value), int.Parse(m.Groups[1].Value)))
                return (int.Parse(m.Groups[2].Value), int.Parse(m.Groups[1].Value));

            // relativi al mese corrente
            var corrente = new DateTime(oggi.Year, oggi.Month, 1);
            if (Regex.IsMatch(t, @"\b(mese (corrente|attuale)|questo mese|current month|this month)\b"))
                return (corrente.Year, corrente.Month);
            if (Regex.IsMatch(t, @"\b(mese (scorso|precedente)|last month|previous month)\b"))
                return (corrente.AddMonths(-1).Year, corrente.AddMonths(-1).Month);
            if (Regex.IsMatch(t, @"\b(mese (prossimo|successivo)|prossimo mese|next month)\b"))
                return (corrente.AddMonths(1).Year, corrente.AddMonths(1).Month);

            // nome del mese, anno facoltativo
            var parole = Regex.Matches(t, @"\p{L}+|\d{4}").Select(x => x.Value).ToList();
            var mese = parole.Select(p => _mesi.GetValueOrDefault(p)).FirstOrDefault(x => x > 0);
            if (mese == 0)
                return null;
            var anno = parole.Where(p => p.Length == 4 && p.All(char.IsDigit)).Select(int.Parse).FirstOrDefault();
            if (anno == 0)
                anno = oggi.Year;
            return Valido(anno, mese) ? (anno, mese) : null;
        }

        private static bool Valido(int anno, int mese) => anno is >= 1900 and <= 2999 && mese is >= 1 and <= 12;

        public override Task<CommandResult> ExecuteAsync(Dictionary<string, string> slots)
        {
            var p = Riconosci(slots.GetValueOrDefault("period"), DateTime.Today);
            if (p == null)
                return Task.FromResult(CommandResult.Fail(ChatAIMessages.Get("ProcessingPeriodQuestion")));

            var cultura = CultureInfo.CurrentUICulture;
            var nome = new DateTime(p.Value.Anno, p.Value.Mese, 1).ToString("MMMM yyyy", cultura);
            return Task.FromResult(CommandResult.Ok(ChatAIMessages.Get("ProcessingPeriodDone", nome),
                new ClientActionPayload { Action = "processingPeriod", Value = $"{p.Value.Anno:D4}-{p.Value.Mese:D2}" }));
        }
    }
}
