using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Infrastructure;
using nvxapp.server.data.Interfaces;

namespace nvxapp.server.data.Repositories.Public
{
    /*
     Domande alla chat AI per azienda e mese (ANALISI_INFRASTRUCTURE_LICENZE.md §5.2).
     L'incremento e' una sola istruzione SQL atomica (INSERT ... ON CONFLICT DO UPDATE condizionato): due domande contemporanee
     non superano mai il limite e nessun incremento si perde.
    */
    public class AiConsumoMensileRepository : Repository<PublicDbContext, AiConsumoMensile>, IAiConsumoMensileRepository
    {
        public AiConsumoMensileRepository(PublicDbContext dbContext, IServiceProvider provider, IHttpContextAccessor httpContextAccessor)
            : base(dbContext, provider, httpContextAccessor)
        {
        }

        public async Task<bool> TryIncrementAsync(int idCompany, int anno, int mese, int limite, CancellationToken cancellationToken = default)
            => await DbContext.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT INTO public.""AiConsumoMensile"" (""IdCompany"", ""Anno"", ""Mese"", ""Domande"", ""CreationDate"", ""ModifiedDate"")
                SELECT {idCompany}, {anno}, {mese}, 1, now(), now() WHERE {limite} >= 1
                ON CONFLICT (""IdCompany"", ""Anno"", ""Mese"")
                DO UPDATE SET ""Domande"" = ""AiConsumoMensile"".""Domande"" + 1, ""ModifiedDate"" = now()
                   WHERE ""AiConsumoMensile"".""Domande"" < {limite}", cancellationToken) > 0;

        public Task<int> DecrementAsync(int idCompany, int anno, int mese, CancellationToken cancellationToken = default)
            => DbContext.Database.ExecuteSqlInterpolatedAsync($@"
                UPDATE public.""AiConsumoMensile""
                   SET ""Domande"" = GREATEST(""Domande"" - 1, 0), ""ModifiedDate"" = now()
                 WHERE ""IdCompany"" = {idCompany} AND ""Anno"" = {anno} AND ""Mese"" = {mese}", cancellationToken);
    }

    public interface IAiConsumoMensileRepository : IRepository<AiConsumoMensile>
    {
        /// <summary>Conta una domanda solo se il mese non ha gia' raggiunto il limite (atomico); false = limite raggiunto.</summary>
        Task<bool> TryIncrementAsync(int idCompany, int anno, int mese, int limite, CancellationToken cancellationToken = default);

        /// <summary>Toglie una domanda (chiamata al fornitore non riuscita).</summary>
        Task<int> DecrementAsync(int idCompany, int anno, int mese, CancellationToken cancellationToken = default);
    }
}
