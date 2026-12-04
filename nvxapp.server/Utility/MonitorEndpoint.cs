using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.EntityFrameworkCore;
using nvxapp.server.Base;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Infrastructure.Tenancy;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.Helpers;

namespace nvxapp.server.Utility
{
    /*
     Monitoraggio (ANALISI_INFRASTRUCTURE_MONITORAGGIO.md):
        - Install: interruttori Monitoring:* e servizi in background (scrittura in differita, aggregato e pulizia)
        - UseNvxMonitoring: misura ogni chiamata /api (durata, esito) aggregata per ora ed endpoint (M5) e registra le
          operazioni (chiamate che non sono letture) come "funzioni usate" per azienda (M2). Nessun corpo della richiesta.
        - MapHealth: /health per Caddy o un controllo esterno: solo "ok" o 503, nessun dettaglio (M6)
    */
    public static class MonitorEndpoint
    {
        // nomi di azione che sono letture: non contano come operazioni
        private static readonly string[] Letture = { "Get", "List", "Load", "Search", "Lookup", "Count", "Ping", "Find", "Filters", "Track", "Refresh", "Check", "Read" };

        // cartella (namespace) dei controller -> applicativo
        private static readonly Dictionary<string, ApplicationType> Applicativi = new(StringComparer.OrdinalIgnoreCase)
        {
            ["GestionePresenze"] = ApplicationType.AttendanceTracking,
            ["AttendanceTracking"] = ApplicationType.AttendanceTracking,
            ["Crm"] = ApplicationType.Crm,
            ["DocumentManagement"] = ApplicationType.DocumentManagement,
            ["HumanResources"] = ApplicationType.HumanResources,
            ["Compliance"] = ApplicationType.Compliance,
            ["Assets"] = ApplicationType.Assets,
        };

        public static void Install(WebApplicationBuilder builder)
        {
            var cfg = builder.Configuration;
            bool Flag(string chiave) => !string.Equals(cfg["Monitoring:" + chiave], "false", StringComparison.OrdinalIgnoreCase);

            MonitorQueue.Enabled = Flag("Enabled");
            MonitorQueue.AccessEnabled = Flag("Access");
            MonitorQueue.UsageEnabled = Flag("Usage");
            MonitorQueue.AssistantEnabled = Flag("Assistant");
            MonitorQueue.PerformanceEnabled = Flag("Performance");
            MonitorQueue.AiEnabled = Flag("Ai");

            // la scrittura gira sempre (anche i job e le operazioni delicate passano dalla coda); la manutenzione solo se acceso
            builder.Services.AddHostedService<MonitorWriterService>();
            builder.Services.AddHostedService<MonitorMaintenanceService>();
        }

        public static IApplicationBuilder UseNvxMonitoring(this IApplicationBuilder app)
        {
            return app.Use(async (ctx, next) =>
            {
                var path = ctx.Request.Path.Value;
                if (!MonitorQueue.Enabled || path == null || !path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
                {
                    await next();
                    return;
                }

                var sw = Stopwatch.StartNew();
                int status = 500;
                try
                {
                    await next();
                    status = ctx.Response.StatusCode;
                }
                finally
                {
                    try
                    {
                        Registra(ctx, path, status, sw.ElapsedMilliseconds);
                    }
                    catch
                    {
                        // il monitoraggio non deve mai cambiare la risposta
                    }
                }
            });
        }

        private static void Registra(HttpContext ctx, string path, int status, long ms)
        {
            var azione = ctx.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
            string endpoint = azione != null ? $"{azione.ControllerName}/{azione.ActionName}" : MonitorQueue.NormalizeRoute(path);
            bool erroreTecnico = ctx.Items.ContainsKey(ServiceBase.MonitorTechnicalErrorKey);
            MonitorQueue.Api(endpoint, status, ms, erroreTecnico);

            // operazione riuscita di un utente collegato (non una lettura, non il monitoraggio stesso)
            if (azione == null || status >= 400 || erroreTecnico || ctx.User?.Identity?.IsAuthenticated != true)
                return;
            if (azione.ControllerName.Equals("Monitoring", StringComparison.OrdinalIgnoreCase)
                || Letture.Any(l => azione.ActionName.Contains(l, StringComparison.OrdinalIgnoreCase)))
                return;

            var idUser = ctx.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(idUser))
                return;
            var idLogin = ctx.User.FindFirst("useridfirstconnection")?.Value;
            int? idCompanyClaim = int.TryParse(ctx.User.FindFirst("company")?.Value, out var cc) ? cc : null;

            // operazione delicata (M7): chi (utente del login e utente effettivo), cosa (categoria, controller, azione), azienda
            var delicata = OperazioneDelicata(azione.ControllerName, azione.ActionName);
            if (delicata != null)
                MonitorQueue.Audit(new Mon_AuditEvent
                {
                    Data = DateTime.Now,
                    IdAspNetUsersLogin = string.IsNullOrEmpty(idLogin) ? idUser : idLogin,
                    IdAspNetUsers = idUser,
                    IdCompany = idCompanyClaim,
                    Operation = delicata,
                    ObjectType = MonitorQueue.Cut(azione.ControllerName, 60),
                    Summary = MonitorQueue.Cut(azione.ActionName, 500)
                });
            var (device, _) = MonitorQueue.Device(ctx.Request.Headers.UserAgent.ToString());

            var cartella = azione.ControllerTypeInfo.Namespace?.Split('.').LastOrDefault();
            int? applicativo = cartella != null && Applicativi.TryGetValue(cartella, out var app) ? (int)app : null;

            MonitorQueue.Usage(new Mon_UsageEvent
            {
                Data = DateTime.Now,
                IdAspNetUsers = idUser,
                IdCompany = idCompanyClaim,
                Application = applicativo,
                Type = MonUsageType.Function,
                Code = MonitorQueue.Cut(endpoint.ToLowerInvariant(), 150)!,
                Device = device,
                Channel = MonitorQueue.Channel(ctx),
                Excluded = !string.IsNullOrEmpty(idLogin) && !string.Equals(idLogin, idUser, StringComparison.Ordinal)
            });
        }

        /// <summary>categoria dell'operazione delicata, oppure null (regole sui nomi: valgono anche per i rami degli applicativi)</summary>
        public static string? OperazioneDelicata(string controller, string action)
        {
            bool A(string parola) => action.Contains(parola, StringComparison.OrdinalIgnoreCase);
            bool C(string nome) => controller.Equals(nome, StringComparison.OrdinalIgnoreCase);

            if (A("Delete")) return "delete";
            if (A("Export")) return "export";
            if (A("Revoke")) return "revoke";
            if (C("License") || C("LicenseForcing")) return "license";
            if (C("CompanyApplication") || C("FinancialAdvisorApplication")) return "application";
            if (C("CompanyMove")) return "company.move";
            if (C("BaseConfiguration")) return "configuration";
            if (C("CompanyMenuRestriction")) return "menu.restriction";
            if (C("McpAccess")) return "ai.access";
            if (C("OfflineAccess")) return "offline";
            if (C("Deletion")) return "delete";
            if (C("Account") && (A("UserPut") || A("UserCompanyPut") || A("UserDealerPut") || A("UserFinancialAdvisorPut")))
                return "user.change";
            if (C("Account") && (A("CompanyPut") || A("DealerPut") || A("FinancialAdvisorPut")))
                return "registry.change";
            return null;
        }

        /// <summary>/health anonimo: 200 "ok" se il database risponde, altrimenti 503</summary>
        public static void MapHealth(WebApplication app)
        {
            app.MapGet("/health", async (IMonJobRunRepository repo, CancellationToken ct) =>
            {
                try
                {
                    await repo.Query(x => false).AnyAsync(ct);
                    return Results.Text("ok");
                }
                catch
                {
                    return Results.Text("database", statusCode: StatusCodes.Status503ServiceUnavailable);
                }
            }).AllowAnonymous();
        }
    }
}
