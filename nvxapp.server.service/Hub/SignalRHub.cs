using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using nvxapp.server.data.Infrastructure.Tenancy;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Helpers;
using nvxapp.server.Base;
using nvxapp.server.service.ServerModels;
using nvxapp.server.service.Service.Infrastructure.MyTableService;
using nvxapp.server.service.Service.Infrastructure.MyTableService.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace nvxapp.server.service.HubAI
{
    // Solo connessioni con il token di login (nel browser arriva da access_token in query string, vedi InstallAuthentication)
    [Authorize]
    public class SignalRHub : Hub
    {
        /*
         Gruppo delle connessioni dell'utente che ha fatto il login (claim "useridfirstconnection"): resta lo stesso
         anche mentre impersona qualcun altro, mentre Clients.User segue l'utente del token (l'impersonato).
         Le notifiche per "chi ha avviato l'operazione" (job, export) vanno a questo gruppo.
        */
        public static string UserGroup(string userIdFirstConnection) => $"UserGroup-{userIdFirstConnection}";

        protected readonly JwtParameter _jwtParameter;
        protected readonly IMyTableService _myTableService;
        protected readonly ICompanyApplicationRepository _companyApplicationRepository;

        public SignalRHub(IOptions<JwtParameter> jwtParameter,
                         IMyTableService myTableService,
                         ICompanyApplicationRepository companyApplicationRepository
            )
        {
            _jwtParameter = jwtParameter.Value;
            _myTableService = myTableService;
            _companyApplicationRepository = companyApplicationRepository;
        }

        public override async Task OnConnectedAsync()
        {

            // Puoi anche leggere altri claim
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userIdFirstConnection = Context.User?.FindFirst("useridfirstconnection")?.Value;

            Console.WriteLine($"Connessione stabilita ID: {userIdFirstConnection} ");

            //aggiunge al gruppo
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userIdFirstConnection ?? string.Empty));

            // monitoraggio: utenti collegati ora, per azienda (solo conteggi, ANALISI_INFRASTRUCTURE_MONITORAGGIO.md M6)
            MonitorQueue.Connected(Context.ConnectionId, userId, int.TryParse(Context.User?.FindFirst("company")?.Value, out var idCompany) ? idCompany : null);

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userIdFirstConnection = Context.User?.FindFirst("useridfirstconnection")?.Value;

            await Groups.RemoveFromGroupAsync(Context.ConnectionId, UserGroup(userIdFirstConnection ?? string.Empty));
            MonitorQueue.Disconnected(Context.ConnectionId);
            await base.OnDisconnectedAsync(exception);
        }



        //[Authorize]
        public async Task SendMessage(string token, object message)
        {

            // Valida il token manualmente
            var handler = new JwtSecurityTokenHandler();
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtParameter.Key));

            var parameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateIssuer = false,
                ValidateAudience = false,
            };

            try
            {
                var claimsPrincipal = handler.ValidateToken(token, parameters, out _);

                TokenProperty tokenProperty = GetTokenProperty(handler, claimsPrincipal, token);

                //Console.WriteLine($"Messaggio ricevuto da: {userName}");
                //await Clients.All.SendAsync("ReceiveMessage", new
                //{
                //    TipoRisposta = "tipo1",
                //    ValoreRisposta = "questa risposta viene inviata a tutti gli utenti"
                //});


                // Esempio di utilizzo service
                // MyTable appartiene all'applicativo Moke: nell'hub l'azienda non arriva dal contesto HTTP,
                // va presa dal token (TenantScope) e la lettura si fa solo se l'azienda ha Moke attivo
                // (altrimenti TenantSchemaAccessor lancerebbe ApplicationNotActiveException)
                if (int.TryParse(tokenProperty.Company, out int idCompany) && idCompany > 0 &&
                    _companyApplicationRepository.ActiveApplications(idCompany).Contains(ApplicationType.Moke))
                {
                    using var tenantScope = TenantScope.Use(idCompany);

                    GenericRequest<MyTableInModel> model = new GenericRequest<MyTableInModel>();

                    //forzatura variabili token (è una prova , qui non servirebbe)
                    ((_myTableService as ServiceBase)!).tokenProperty = tokenProperty;

                    var res = await _myTableService.GetAll(model, false);
                    if (res != null && res.Success)
                    {
                        await Clients.Group($"UserGroup-{tokenProperty.UserIdFirstConnection}").SendAsync("ReceiveMessage",
                                            res);
                    }
                }



                //var myObj = new
                //{
                //    TipoRisposta = "tipo1",
                //    ValoreRisposta = "questa risposta viene inviata al gruppo"
                //};
                //// invio messaggio al gruppo
                //await Clients.Group($"UserGroup-{tokenProperty.UserIdFirstConnection}").SendAsync("ReceiveMessage",
                //myObj
                //);

                //await Clients.User(tokenProperty.UserIdFirstConnection).SendAsync("ReceiveMessage", new
                //{
                //    TipoRisposta = "tipo1",
                //    ValoreRisposta = "questa risposta viene inviata al singolo utente"
                //});


            }
            catch (Exception ex)
            {
                throw new HubException("Token non valido: " + ex.Message);
            }


        }

        private TokenProperty GetTokenProperty(JwtSecurityTokenHandler handler,
                                               ClaimsPrincipal? claimsPrincipal,
                                               string token)
        {
            TokenProperty tokenProperty = new TokenProperty();

            if (claimsPrincipal != null)
                tokenProperty.UserId = claimsPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";

            // Decodifica il token
            var jwtToken = handler.ReadJwtToken(token);

            if (jwtToken != null)
            {
                tokenProperty.Tenant = jwtToken.Claims.FirstOrDefault(c => c.Type == "tenant")?.Value ?? string.Empty;
                tokenProperty.Dealer = jwtToken.Claims.FirstOrDefault(c => c.Type == "dealer")?.Value ?? string.Empty;
                tokenProperty.Company = jwtToken.Claims.FirstOrDefault(c => c.Type == "company")?.Value ?? string.Empty;
                tokenProperty.FinancialAdvisor = jwtToken.Claims.FirstOrDefault(c => c.Type == "financialadvisor")?.Value ?? string.Empty;
                tokenProperty.UserIdFirstConnection = jwtToken.Claims.FirstOrDefault(c => c.Type == "useridfirstconnection")?.Value ?? string.Empty;
            }

            return tokenProperty;
        }

    }
}
