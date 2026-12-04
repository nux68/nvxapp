using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.Helpers;
using Serilog;

namespace nvxapp.server.Utility
{
    /*
     Scrittura in differita del monitoraggio (ANALISI_INFRASTRUCTURE_MONITORAGGIO.md, decisione D4).
     Legge la coda MonitorQueue e scrive a gruppi (al massimo 500 eventi o ogni 5 secondi); ogni minuto scarica i
     contatori delle API. Completa gli eventi con azienda e ruolo dell'utente (cache di 10 minuti) e marca come esclusi
     quelli del SuperUser (decisione D10). Un errore di scrittura scarta il gruppo e finisce nel log: il lavoro degli
     utenti non ne risente.
     Sta nel progetto server (non nel service) perche' lo scanner dei servizi registra tutto come Scoped.
    */
    public class MonitorWriterService : BackgroundService
    {
        private const int MaxGruppo = 500;
        private static readonly TimeSpan AttesaGruppo = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan IntervalloApi = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan DurataCache = TimeSpan.FromMinutes(10);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly Dictionary<string, (int? IdCompany, string? Role, string? UserName, DateTime At)> _utenti = new();
        private DateTime _ultimoScaricoApi = DateTime.Now;

        public MonitorWriterService(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var reader = MonitorQueue.Reader;
            var gruppo = new List<object>(MaxGruppo);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // attende il primo evento (o la scadenza per scaricare i contatori delle API)
                    using (var attesa = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken))
                    {
                        attesa.CancelAfter(AttesaGruppo);
                        try { await reader.WaitToReadAsync(attesa.Token); }
                        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested) { }
                    }

                    while (gruppo.Count < MaxGruppo && reader.TryRead(out var evento))
                        gruppo.Add(evento);

                    bool scaricaApi = DateTime.Now - _ultimoScaricoApi >= IntervalloApi;
                    if (gruppo.Count > 0 || scaricaApi)
                        await ScriviAsync(gruppo, scaricaApi, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Monitoraggio: scrittura di {Count} eventi non riuscita (scartati)", gruppo.Count);
                }
                finally
                {
                    gruppo.Clear();
                }
            }

            // allo spegnimento: quello che resta in coda e i contatori delle API
            try
            {
                while (reader.TryRead(out var evento) && gruppo.Count < 5000)
                    gruppo.Add(evento);
                await ScriviAsync(gruppo, true, CancellationToken.None);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Monitoraggio: eventi non scritti allo spegnimento");
            }
        }

        private async Task ScriviAsync(List<object> gruppo, bool scaricaApi, CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var sp = scope.ServiceProvider;

            var accessi = gruppo.OfType<Mon_AccessEvent>().ToList();
            var usi = gruppo.OfType<Mon_UsageEvent>().ToList();
            var assistente = gruppo.OfType<Mon_AssistantEvent>().ToList();
            var errori = gruppo.OfType<Mon_ErrorGroup>().ToList();
            var job = gruppo.OfType<Mon_JobRun>().ToList();
            var audit = gruppo.OfType<Mon_AuditEvent>().ToList();
            var chiamateAi = gruppo.OfType<Mon_AiCallEvent>().ToList();

            // utenti da completare (azienda, ruolo, nome)
            var ids = accessi.Select(a => a.IdAspNetUsers).Concat(usi.Select(u => u.IdAspNetUsers))
                .Concat(assistente.Select(a => a.IdAspNetUsers)).Concat(audit.Select(a => a.IdAspNetUsers)).Concat(audit.Select(a => a.IdAspNetUsersLogin))
                .Where(id => !string.IsNullOrEmpty(id)).Select(id => id!).Distinct().ToList();
            await CaricaUtentiAsync(sp, ids, ct);

            if (accessi.Count > 0)
            {
                foreach (var a in accessi)
                    if (a.IdCompany == null && a.IdAspNetUsers != null && _utenti.TryGetValue(a.IdAspNetUsers, out var u))
                        a.IdCompany = u.IdCompany;
                var repo = sp.GetRequiredService<IMonAccessEventRepository>();
                await repo.AddBatchAsync(accessi, ct);
                foreach (var login in accessi.Where(a => a.Type == MonAccessType.Login && a.IdAspNetUsers != null)
                                             .GroupBy(a => a.IdAspNetUsers!).Select(g => g.OrderByDescending(x => x.Data).First()))
                    await repo.UpdateLastAccessAsync(login.IdAspNetUsers!, login.Data, login.Device, ct);
            }

            if (usi.Count > 0)
            {
                foreach (var e in usi)
                    if (e.IdAspNetUsers != null && _utenti.TryGetValue(e.IdAspNetUsers, out var u))
                    {
                        e.IdCompany ??= u.IdCompany;
                        e.Role = u.Role;
                        if (u.Role == nameof(RoleCode.SuperUser)) e.Excluded = true;
                    }
                await sp.GetRequiredService<IMonUsageEventRepository>().AddBatchAsync(usi, ct);
            }

            if (assistente.Count > 0)
            {
                foreach (var e in assistente)
                    if (e.IdAspNetUsers != null && _utenti.TryGetValue(e.IdAspNetUsers, out var u))
                    {
                        e.IdCompany ??= u.IdCompany;
                        if (u.Role == nameof(RoleCode.SuperUser)) e.Excluded = true;
                    }
                await sp.GetRequiredService<IMonAssistantEventRepository>().AddBatchAsync(assistente, ct);
            }

            if (errori.Count > 0)
            {
                // stessi errori nel gruppo: uno solo con il conteggio
                var uniti = errori.GroupBy(e => (e.Source, e.Signature)).Select(g =>
                {
                    var ultimo = g.OrderByDescending(x => x.LastSeen).First();
                    ultimo.Count = g.Sum(x => x.Count);
                    ultimo.FirstSeen = g.Min(x => x.FirstSeen);
                    return ultimo;
                }).ToList();
                await sp.GetRequiredService<IMonErrorGroupRepository>().MergeAsync(uniti, ct);
            }

            if (job.Count > 0)
                await sp.GetRequiredService<IMonJobRunRepository>().AddBatchAsync(job, ct);

            if (audit.Count > 0)
            {
                foreach (var a in audit)
                {
                    if (a.IdAspNetUsersLogin != null && _utenti.TryGetValue(a.IdAspNetUsersLogin, out var l))
                        a.UserNameLogin ??= l.UserName;
                    if (a.IdAspNetUsers != null && _utenti.TryGetValue(a.IdAspNetUsers, out var u))
                    {
                        a.UserName ??= u.UserName;
                        a.IdCompany ??= u.IdCompany;
                    }
                }
                await sp.GetRequiredService<IMonAuditEventRepository>().AddBatchAsync(audit, ct);
            }

            // chiamate AI: l'azienda la indica chi chiama (nessun utente da completare)
            if (chiamateAi.Count > 0)
                await sp.GetRequiredService<IMonAiCallEventRepository>().AddBatchAsync(chiamateAi, ct);

            if (scaricaApi)
            {
                _ultimoScaricoApi = DateTime.Now;
                var stat = MonitorQueue.DrainApi();
                if (stat.Count > 0)
                    await sp.GetRequiredService<IMonApiStatRepository>().MergeAsync(stat, ct);
            }
        }

        /// <summary>azienda, ruolo principale e nome degli utenti non in cache (o scaduti)</summary>
        private async Task CaricaUtentiAsync(IServiceProvider sp, List<string> ids, CancellationToken ct)
        {
            var adesso = DateTime.Now;
            var mancanti = ids.Where(id => !_utenti.TryGetValue(id, out var u) || adesso - u.At > DurataCache).ToList();
            if (mancanti.Count == 0) return;

            if (_utenti.Count > 20000) _utenti.Clear();

            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
            var aziende = await sp.GetRequiredService<IUserCompanyRepository>().FindAll(x => mancanti.Contains(x.IdAspNetUsers))
                                  .AsNoTracking().Select(x => new { x.IdAspNetUsers, x.IdCompany }).ToListAsync(ct);
            foreach (var id in mancanti)
            {
                var utente = await userManager.FindByIdAsync(id);
                string? ruolo = null;
                if (utente != null)
                {
                    // un utente puo' avere piu' ruoli (es. User + CompanyAdmin): si tiene il piu' alto
                    var ruoli = await userManager.GetRolesAsync(utente);
                    ruolo = ruoli.Select(r => (Nome: r, Livello: Enum.TryParse<RoleCode>(r, out var rc) ? (int)rc : -1))
                                 .OrderByDescending(r => r.Livello).Select(r => r.Nome).FirstOrDefault();
                }
                _utenti[id] = (aziende.FirstOrDefault(a => a.IdAspNetUsers == id)?.IdCompany, MonitorQueue.Cut(ruolo, 40), utente?.UserName, adesso);
            }
        }
    }
}
