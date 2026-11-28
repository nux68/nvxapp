using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Offline;

namespace nvxapp.server.Utility
{
    /*
     Credenziale offline del dispositivo (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_OFFLINE.md): permette a un dispositivo
     rimasto senza rete di inviare, quando la rete torna, i dati raccolti per conto di un utente, SENZA il login.

     Come la usano i moduli: sulle loro API di invio mettono [OfflineDeviceOnly] al posto di [Authorize] (oppure
     [Authorize(Policy = OfflineDeviceEndpoint.Policy)]). Il client manda la credenziale nell'intestazione
     "X-Offline-Credential" (OfflineDeviceEndpoint.HeaderName).

        - autenticazione: SOLO la credenziale (schema "DeviceOffline"). Il token dell'applicazione (JWT) su questi endpoint non vale,
          e la credenziale non vale per nessun altro endpoint: le API normali ([Authorize]) usano solo il JWT, che e' nell'intestazione
          Authorization, mentre la credenziale e' in un'intestazione diversa.
        - la richiesta autenticata ha gli STESSI claim del token dell'applicazione (utente, azienda, centro, studio): i servizi
          (ServiceBase) lavorano senza sapere che arriva da una credenziale offline. In piu' "offlinedeviceid" e "offlinedevicename".
        - limite di frequenza: per credenziale (RequestsPerMinute) e, sui tentativi falliti, per indirizzo (OfflineDeviceAuthenticator).
        - la credenziale non compare nei log: e' nell'intestazione (che il log delle richieste non scrive) e nei modelli e' [LogSensitive].
    */
    public static class OfflineDeviceEndpoint
    {
        public const string Scheme = "DeviceOffline";
        public const string Policy = "DeviceOffline";
        public const string HeaderName = "X-Offline-Credential";
        /// <summary>richieste al minuto per credenziale sugli endpoint DeviceOffline</summary>
        public const int RequestsPerMinute = 120;

        public static void Install(WebApplicationBuilder builder)
        {
            builder.Services.AddAuthentication()
                            .AddScheme<AuthenticationSchemeOptions, OfflineDeviceAuthenticationHandler>(Scheme, null);
            builder.Services.AddAuthorization(options =>
                options.AddPolicy(Policy, policy => policy.AddAuthenticationSchemes(Scheme)
                                                          .RequireAuthenticatedUser()
                                                          .RequireClaim(OfflineDeviceClaims.DeviceId)));

            // solo le richieste che portano la credenziale sono limitate; le altre non sono toccate
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                {
                    string? credenziale = context.Request.Headers[HeaderName];
                    if (string.IsNullOrEmpty(credenziale))
                        return RateLimitPartition.GetNoLimiter("none");
                    return RateLimitPartition.GetFixedWindowLimiter(OfflineTokenValue.Hash(credenziale), _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = RequestsPerMinute,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    });
                });
            });
        }
    }

    /// <summary>
    /// Endpoint accessibile SOLO con la credenziale offline del dispositivo (schema "DeviceOffline"): da mettere al posto di [Authorize]
    /// sulle API con cui i moduli ricevono i dati raccolti senza rete.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class OfflineDeviceOnlyAttribute : AuthorizeAttribute
    {
        public OfflineDeviceOnlyAttribute() : base(OfflineDeviceEndpoint.Policy)
        {
        }
    }

    public class OfflineDeviceAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public OfflineDeviceAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options,
                                                  ILoggerFactory logger,
                                                  UrlEncoder encoder) : base(options, logger, encoder)
        {
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string? token = Request.Headers[OfflineDeviceEndpoint.HeaderName];
            if (string.IsNullOrWhiteSpace(token))
                return AuthenticateResult.NoResult();

            var authenticator = Context.RequestServices.GetRequiredService<IOfflineDeviceAuthenticator>();
            string clientKey = Context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var identity = await authenticator.AuthenticateAsync(token.Trim(), clientKey);
            if (identity == null)
                return AuthenticateResult.Fail("Credenziale offline non valida");

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, identity.UserId),
                new Claim("useridfirstconnection", identity.UserId),
                new Claim("tenant", identity.Tenant),
                new Claim("dealer", identity.Dealer),
                new Claim("financialadvisor", identity.FinancialAdvisor),
                new Claim("company", identity.Company),
                new Claim(OfflineDeviceClaims.DeviceId, identity.IdDevice.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new Claim(OfflineDeviceClaims.DeviceName, identity.DeviceName)
            };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
            return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
        }

        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            Response.Headers.WWWAuthenticate = "DeviceOffline";
            return Task.CompletedTask;
        }
    }
}
