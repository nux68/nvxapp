using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using Microsoft.AspNetCore.Http;
using nvxapp.server.data.Entities.Public;

namespace nvxapp.server.service.Helpers
{
    /*
     Coda del monitoraggio (ANALISI_INFRASTRUCTURE_MONITORAGGIO.md, decisione D4).
     Chi registra un evento lo mette in coda (in memoria, senza attese): il servizio in background MonitorWriterService
     (progetto server) lo legge e lo scrive a gruppi. Se la coda e' piena l'evento si scarta e si conta (Dropped):
     il monitoraggio non deve mai rallentare o bloccare il lavoro.
     Classe statica: lo scanner dei servizi registra come Scoped le classi pubbliche, non quelle statiche.
     Gli eventi sono le entita' del monitoraggio (Mon_*): azienda, ruolo ed esclusione li completa chi scrive.
    */
    public static class MonitorQueue
    {
        private static readonly System.Threading.Channels.Channel<object> _channel = System.Threading.Channels.Channel.CreateBounded<object>(new BoundedChannelOptions(20000)
        {
            FullMode = BoundedChannelFullMode.DropWrite,
            SingleReader = true,
            SingleWriter = false
        });

        private static long _dropped;

        /// <summary>interruttori (Monitoring:Enabled, Monitoring:Access, ...), impostati all'avvio</summary>
        public static bool Enabled { get; set; } = true;
        public static bool AccessEnabled { get; set; } = true;
        public static bool UsageEnabled { get; set; } = true;
        public static bool AssistantEnabled { get; set; } = true;
        public static bool PerformanceEnabled { get; set; } = true;
        public static bool AiEnabled { get; set; } = true;

        public static DateTime StartedAt { get; } = DateTime.Now;

        public static long Dropped => Interlocked.Read(ref _dropped);

        public static ChannelReader<object> Reader => _channel.Reader;

        public static int Pending => _channel.Reader.CanCount ? _channel.Reader.Count : -1;

        private static void Push(object evento)
        {
            if (!Enabled) return;
            if (!_channel.Writer.TryWrite(evento))
                Interlocked.Increment(ref _dropped);
        }

        public static void Access(Mon_AccessEvent e) { if (AccessEnabled) Push(e); }
        public static void Usage(Mon_UsageEvent e) { if (UsageEnabled) Push(e); }
        public static void Assistant(Mon_AssistantEvent e) { if (AssistantEnabled) Push(e); }
        public static void AiCall(Mon_AiCallEvent e) { if (AiEnabled) Push(e); }

        /// <summary>
        /// chiamata al LLM (ANALISI_INFRASTRUCTURE_MONITORAGGIO.md, utilizzo AI). Token null = non comunicati dal provider (non si stimano).
        /// Non lancia mai: il monitoraggio non deve cambiare l'esito della chiamata.
        /// </summary>
        public static void AiCall(int? idCompany, string provider, string? model, bool vision, int? tokenIn, int? tokenOut, bool success, long ms, string? origin)
        {
            try
            {
                AiCall(new Mon_AiCallEvent
                {
                    Data = DateTime.Now,
                    IdCompany = idCompany > 0 ? idCompany : null,
                    Provider = Cut(provider, 40)!,
                    Model = Cut(string.IsNullOrWhiteSpace(model) ? "-" : model, 150)!,
                    Kind = vision ? MonAiKind.Vision : MonAiKind.Chat,
                    TokenIn = tokenIn,
                    TokenOut = tokenOut,
                    Success = success,
                    DurationMs = (int)Math.Min(ms, int.MaxValue),
                    Origin = Cut(origin, 60)
                });
            }
            catch { }
        }

        public static void Error(Mon_ErrorGroup e) { if (PerformanceEnabled) Push(e); }
        public static void Audit(Mon_AuditEvent e) => Push(e);

        /// <summary>esecuzione di un job di manutenzione</summary>
        public static void Job(string job, DateTime start, bool success, int? items = null, string? error = null)
            => Push(new Mon_JobRun
            {
                Job = Cut(job, 100)!,
                Start = start,
                End = DateTime.Now,
                Success = success,
                Items = items,
                Error = Cut(LogSanitizer.MaskText(error), 1000)
            });

        // -----------------------------------------------------------------------------------------
        // Chiamate alle API: contatori in memoria per ora ed endpoint, scaricati dal servizio in background
        // -----------------------------------------------------------------------------------------

        private sealed class ApiCounter
        {
            public int Calls, Errors4xx, Errors5xx, MaxMs, Slow;
            public long TotalMs;
        }

        private static readonly ConcurrentDictionary<(DateTime Hour, string Endpoint), ApiCounter> _api = new();

        public static void Api(string endpoint, int status, long ms, bool technicalError)
        {
            if (!Enabled || !PerformanceEnabled) return;
            var adesso = DateTime.Now;
            var ora = new DateTime(adesso.Year, adesso.Month, adesso.Day, adesso.Hour, 0, 0);
            var c = _api.GetOrAdd((ora, Cut(endpoint, 150)!), _ => new ApiCounter());
            lock (c)
            {
                c.Calls++;
                if (status >= 500 || technicalError) c.Errors5xx++;
                else if (status >= 400) c.Errors4xx++;
                c.TotalMs += ms;
                if (ms > c.MaxMs) c.MaxMs = (int)Math.Min(ms, int.MaxValue);
                if (ms > 1000) c.Slow++;
            }
        }

        /// <summary>toglie e restituisce i contatori accumulati</summary>
        public static List<Mon_ApiStat> DrainApi()
        {
            var risultato = new List<Mon_ApiStat>();
            foreach (var chiave in _api.Keys.ToList())
            {
                if (!_api.TryRemove(chiave, out var c)) continue;
                lock (c)
                    risultato.Add(new Mon_ApiStat
                    {
                        Hour = chiave.Hour,
                        Endpoint = chiave.Endpoint,
                        Calls = c.Calls,
                        Errors4xx = c.Errors4xx,
                        Errors5xx = c.Errors5xx,
                        TotalMs = c.TotalMs,
                        MaxMs = c.MaxMs,
                        Slow = c.Slow
                    });
            }
            return risultato;
        }

        // -----------------------------------------------------------------------------------------
        // Utenti collegati ora: connessioni dell'hub SignalR (nessun nome inviato ai client, SIC-13)
        // -----------------------------------------------------------------------------------------

        private static readonly ConcurrentDictionary<string, (string IdUser, int? IdCompany, DateTime Since)> _connections = new();

        public static void Connected(string connectionId, string? idUser, int? idCompany)
        {
            if (!string.IsNullOrEmpty(idUser))
                _connections[connectionId] = (idUser, idCompany, DateTime.Now);
        }

        public static void Disconnected(string connectionId) => _connections.TryRemove(connectionId, out _);

        /// <summary>utenti distinti collegati, per azienda (null = senza azienda: centri, studi, piattaforma)</summary>
        public static Dictionary<int, int> OnlineByCompany()
            => _connections.Values.GroupBy(c => c.IdCompany ?? 0)
                                  .ToDictionary(g => g.Key, g => g.Select(x => x.IdUser).Distinct().Count());

        public static int OnlineUsers => _connections.Values.Select(c => c.IdUser).Distinct().Count();

        // -----------------------------------------------------------------------------------------
        // Contesto della richiesta: dispositivo, browser, IP, canale
        // -----------------------------------------------------------------------------------------

        /// <summary>intestazione che il client aggiunge a ogni chiamata: "standalone" (app installata) o "browser"</summary>
        public const string DisplayHeader = "X-Nvx-Display";

        public static (MonDevice Device, string? Browser) Device(string? userAgent)
        {
            if (string.IsNullOrWhiteSpace(userAgent))
                return (MonDevice.Unknown, null);
            var ua = userAgent;

            MonDevice device;
            if (Regex.IsMatch(ua, "iPad|Tablet", RegexOptions.IgnoreCase) || (ua.Contains("Android") && !ua.Contains("Mobile")))
                device = MonDevice.Tablet;
            else if (Regex.IsMatch(ua, "Mobile|iPhone|Android", RegexOptions.IgnoreCase))
                device = MonDevice.Mobile;
            else
                device = MonDevice.Desktop;

            string sistema = ua.Contains("Android") ? "Android"
                           : Regex.IsMatch(ua, "iPhone|iPad|iOS") ? "iOS"
                           : ua.Contains("Windows") ? "Windows"
                           : ua.Contains("Mac OS") ? "macOS"
                           : ua.Contains("Linux") ? "Linux" : "";
            string browser = ua.Contains("Edg/") ? "Edge"
                           : ua.Contains("OPR/") ? "Opera"
                           : ua.Contains("SamsungBrowser") ? "Samsung"
                           : ua.Contains("Firefox/") ? "Firefox"
                           : ua.Contains("Chrome/") ? "Chrome"
                           : ua.Contains("Safari/") ? "Safari"
                           : Regex.IsMatch(ua, "curl|python|Postman|okhttp", RegexOptions.IgnoreCase) ? "Script" : "Altro";

            return (device, Cut(string.IsNullOrEmpty(sistema) ? browser : $"{sistema} · {browser}", 60));
        }

        public static string? Ip(HttpContext? http) => Cut(http?.Connection.RemoteIpAddress?.ToString(), 64);

        /// <summary>web, app installata (standalone) o il canale indicato (offline, mcp)</summary>
        public static string Channel(HttpContext? http)
        {
            var display = http?.Request.Headers[DisplayHeader].ToString();
            return string.Equals(display, "standalone", StringComparison.OrdinalIgnoreCase) ? "app" : "web";
        }

        /// <summary>evento di accesso con dispositivo, browser, IP e canale della richiesta</summary>
        public static Mon_AccessEvent AccessFrom(HttpContext? http, MonAccessType type)
        {
            var (device, browser) = Device(http?.Request.Headers.UserAgent.ToString());
            return new Mon_AccessEvent
            {
                Data = DateTime.Now,
                Type = type,
                Ip = Ip(http),
                Device = device,
                Browser = browser,
                Channel = Channel(http)
            };
        }

        public static string? Cut(string? text, int max)
            => text == null ? null : text.Length <= max ? text : text[..max];

        /// <summary>rotta senza parametri, id e query: /usercompanyedit/12?x=1 -> /usercompanyedit</summary>
        public static string NormalizeRoute(string? route)
        {
            if (string.IsNullOrWhiteSpace(route)) return "/";
            var r = route.Split('?', '#')[0].Trim().ToLowerInvariant();
            var parti = r.Split('/', StringSplitOptions.RemoveEmptyEntries)
                         .Where(p => !Regex.IsMatch(p, "^[0-9]+$|^[0-9a-f-]{16,}$"))
                         .Take(3);
            return Cut("/" + string.Join('/', parti), 150)!;
        }
    }
}
