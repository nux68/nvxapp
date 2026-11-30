using AutoMapper;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.ChatPreference.Models;

namespace nvxapp.server.service.Mappers.Public
{
    // Preferenze "Chat e voce": la riga dell'utente diventa il modello della pagina
    public class ChatPreferenceMapper : Profile
    {
        public ChatPreferenceMapper()
        {
            CreateMap<ChatVocePreferenza, ChatPreferenceModel>();
        }
    }
}
