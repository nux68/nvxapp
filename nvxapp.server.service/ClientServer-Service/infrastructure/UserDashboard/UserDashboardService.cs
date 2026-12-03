using System.Text.Json;
using System.Text.RegularExpressions;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using nvxapp.server.Base;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Localization;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.UserDashboard.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.UserDashboard
{
    /*
     Dashboard dell'utente corrente: una sola per utente, non dipende dall'azienda (ANALISI_INFRASTRUCTURE_DASHBOARD.md §6c).
     Il catalogo dei widget lo dichiara il client di ogni ramo: il server salva solo le chiavi scelte, nell'ordine,
     dopo il controllo del formato. I dati mostrati dai widget arrivano dai servizi di ogni applicativo, che
     ricontrollano i permessi come per le loro pagine.
     Configurano la propria dashboard gli utenti con ruolo User, CompanyAdmin o CompanyPowerAdmin (in un'azienda),
     SuperUser, Admin, centri e studi; gli altri vedono i predefiniti.
    */
    public class UserDashboardService : ServiceBase, IUserDashboardService
    {
        public static readonly string[] RuoliConfigurabili = { "User", "CompanyAdmin", "CompanyPowerAdmin" };

        // ruoli senza azienda che configurano la dashboard
        public static readonly string[] RuoliSenzaAzienda = { "SuperUser", "PowerAdmin", "Admin", "DealerPowerAdmin", "DealerAdmin",
                                                              "FinancialAdvisorPowerAdmin", "FinancialAdvisorAdmin" };
        public const int MaxWidget = 50;
        // chiave del widget, con la dimensione scelta dall'utente se diversa da quella predefinita
        // (ANALISI_INFRASTRUCTURE_DASHBOARD.md): "infrastructure.requests" oppure "infrastructure.requests@medium"
        private static readonly Regex FormatoChiave = new Regex(@"^[A-Za-z0-9][A-Za-z0-9._-]{0,99}(@(xsmall|small|medium|large))?$", RegexOptions.Compiled);

        private readonly IUserDashboardRepository _userDashboardRepository;

        public UserDashboardService(IMapper mapper,
                                    UserManager<ApplicationUser> userManager,
                                    IAspNetUsersRepository aspNetUsersRepository,
                                    IOptions<JwtParameter> jwtParameter,
                                    IHttpContextAccessor httpContextAccessor,
                                    IConfiguration configuration,

                                    IUserDashboardRepository userDashboardRepository) : base(mapper, userManager, aspNetUsersRepository, jwtParameter, configuration, httpContextAccessor)
        {
            _userDashboardRepository = userDashboardRepository;
        }

        public virtual async Task<GenericResult<UserDashboardGetOutModel>> UserDashboardGet(GenericRequest<UserDashboardGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new UserDashboardGetOutModel();

                bool configurabile = await Configurabile();
                retVal.Configurabile = configurabile;
                if (configurabile)
                {
                    var riga = _userDashboardRepository.Dashboard(this.CurrentUserId);
                    retVal.Configurata = riga != null;
                    retVal.Widgets = riga != null ? Leggi(riga.Widgets) : new List<string>();
                }

                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<UserDashboardPutOutModel>> UserDashboardPut(GenericRequest<UserDashboardPutInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new UserDashboardPutOutModel();

                if (!await Configurabile())
                    throw new UserMessageException(InfrastructureMessages.Get("DashboardNotConfigurable"));

                // chiavi richieste: formato valido, senza doppioni, nell'ordine ricevuto
                // doppioni controllati sulla chiave (senza la dimensione): vale la prima
                var widgets = (model.Data.Widgets ?? new List<string>())
                    .Select(x => (x ?? string.Empty).Trim())
                    .GroupBy(x => x.Split('@')[0])
                    .Select(g => g.First())
                    .ToList();
                if (widgets.Count > MaxWidget)
                    throw new UserMessageException(InfrastructureMessages.Get("DashboardTooManyWidgets", MaxWidget));
                foreach (var w in widgets)
                    if (!FormatoChiave.IsMatch(w))
                        throw new UserMessageException(InfrastructureMessages.Get("DashboardWidgetInvalid", w));

                var json = JsonSerializer.Serialize(widgets);
                var riga = _userDashboardRepository.Dashboard(this.CurrentUserId);
                if (riga == null)
                    await _userDashboardRepository.CreateAsync(new data.Entities.Public.UserDashboard
                    {
                        IdAspNetUsers = this.CurrentUserId,
                        Widgets = json
                    });
                else
                {
                    riga.Widgets = json;
                    await _userDashboardRepository.UpdateAsync(riga);
                }

                retVal.Configurabile = true;
                retVal.Configurata = true;
                retVal.Widgets = widgets;

                return retVal;
            }, isSubProcess);
        }

        // l'utente puo' configurare la dashboard? Ruoli d'azienda (lavorando in un'azienda) o ruoli senza azienda
        private async Task<bool> Configurabile()
        {
            var user = await _userManager.FindByIdAsync(this.CurrentUserId);
            if (user == null)
                return false;
            var ruoli = await _userManager.GetRolesAsync(user);

            if (int.TryParse(this.CurrentCompany, out int idCompany) && idCompany > 0 && ruoli.Any(r => RuoliConfigurabili.Contains(r)))
                return true;
            return ruoli.Any(r => RuoliSenzaAzienda.Contains(r));
        }

        private static List<string> Leggi(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new List<string>();
            try
            {
                return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
            }
            catch (JsonException)
            {
                return new List<string>();
            }
        }
    }

    public interface IUserDashboardService : IServiceBase
    {
        Task<GenericResult<UserDashboardGetOutModel>> UserDashboardGet(GenericRequest<UserDashboardGetInModel> model, Boolean isSubProcess);
        Task<GenericResult<UserDashboardPutOutModel>> UserDashboardPut(GenericRequest<UserDashboardPutInModel> model, Boolean isSubProcess);
    }
}
