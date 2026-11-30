using Microsoft.AspNetCore.Http;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Infrastructure;
using nvxapp.server.data.Interfaces;

namespace nvxapp.server.data.Repositories.Public
{
    // preferenze "Chat e voce" dell'utente: vedi Entities/Public/ChatVoce.cs
    public class ChatVocePreferenzaRepository : Repository<PublicDbContext, ChatVocePreferenza>, IChatVocePreferenzaRepository
    {
        public ChatVocePreferenzaRepository(PublicDbContext dbContext,
                                            IServiceProvider provider,
                                            IHttpContextAccessor httpContextAccessor) : base(dbContext, provider, httpContextAccessor)
        {
        }
    }

    public interface IChatVocePreferenzaRepository : IRepository<ChatVocePreferenza>
    {
    }
}
