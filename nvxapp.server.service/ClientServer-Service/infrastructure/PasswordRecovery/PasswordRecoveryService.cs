using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using nvxapp.server.Base;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Email;
using nvxapp.server.service.ClientServer_Service.Infrastructure.PasswordRecovery.Models;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Site;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;
using Serilog;
using System.Net;
using System.Text;
using nvxapp.server.data.Localization;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.PasswordRecovery
{
    /*
     Recupero dell'accesso in caso di password dimenticata, senza login:
      1. PasswordRecoveryRequest: dal nome utente, invia all'email dell'utente il link per scegliere
         una nuova password (token di reset di Identity, valido ScadenzaOre ore e usabile una volta:
         cambiando la password cambia il security stamp). Si chiede il nome utente e non l'email
         perche' piu' utenti possono avere la stessa email (es. gli utenti di un'azienda).
         La risposta e' sempre la stessa, che l'utente esista o no, per non rivelare i nomi utente.
      2. PasswordRecoveryReset: dal link (pagina /reset-password), verifica il token e imposta la
         nuova password.
     Cambio della password conoscendo quella attuale, senza login e senza email:
      - PasswordChange: nome utente, password attuale e nuova (pagina /change-password, dal login).
        Utente sconosciuto o password errata danno lo stesso messaggio, per non rivelare i nomi utente.
     Indirizzo del link: App:PublicUrl, altrimenti l'origine della pagina chiamante (SiteUrl).
    */
    public class PasswordRecoveryService : ServiceBase, IPasswordRecoveryService
    {
        // durata del token di reset di Identity (DataProtectorTokenProvider: 1 giorno se non configurato)
        public const int ScadenzaOre = 24;
        private const int PasswordMinLength = 8;
        // pagina dello showcase che riceve il link
        private const string PaginaReset = "/reset-password";

        private readonly IEmailService _emailService;
        private readonly IOfflineDeviceRepository _offlineDeviceRepository;

        public PasswordRecoveryService(IMapper mapper,
                                       UserManager<ApplicationUser> userManager,
                                       IAspNetUsersRepository aspNetUsersRepository,
                                       IOptions<JwtParameter> jwtParameter,
                                       IHttpContextAccessor httpContextAccessor,
                                       IConfiguration configuration,

                                       IEmailService emailService,
                                       IOfflineDeviceRepository offlineDeviceRepository) : base(mapper, userManager, aspNetUsersRepository, jwtParameter, configuration, httpContextAccessor)
        {
            _emailService = emailService;
            _offlineDeviceRepository = offlineDeviceRepository;
        }

        public virtual async Task<GenericResult<PasswordRecoveryRequestOutModel>> PasswordRecoveryRequest(GenericRequest<PasswordRecoveryRequestInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                PasswordRecoveryRequestOutModel retVal = new PasswordRecoveryRequestOutModel() { ScadenzaOre = ScadenzaOre };

                string userName = model.Data?.UserName?.Trim() ?? string.Empty;
                if (userName.Length == 0)
                {
                    retVal.AddMessage(InfrastructureMessages.Get("PasswordRecoveryUserNameRequired"), MessageType.Error);
                    return retVal;
                }
                if (!_emailService.Configured)
                {
                    Log.Warning("Recupero password non disponibile: invio email non configurato.");
                    retVal.AddMessage(InfrastructureMessages.Get("PasswordRecoveryUnavailable"), MessageType.Error);
                    return retVal;
                }

                // utente sconosciuto o senza email: nessun invio, ma la stessa risposta
                var user = await _userManager.FindByNameAsync(userName);
                if (user == null || string.IsNullOrWhiteSpace(user.Email))
                {
                    Log.Information("Recupero password: utente {user} non trovato o senza email.", userName);
                    return retVal;
                }

                string token = await _userManager.GeneratePasswordResetTokenAsync(user);
                string link = SiteUrl.Base(_configuration, _httpContextAccessor) + PaginaReset
                              + "?user=" + Uri.EscapeDataString(user.Id)
                              + "&token=" + WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                try
                {
                    await InviaEmailReset(user.Email, user.UserName ?? userName, link);
                }
                catch (Exception e)
                {
                    // non si rivela all'utente se l'invio e' partito: resta nel log
                    Log.Error(e, "Recupero password: invio dell'email a {mail} non riuscito.", user.Email);
                }

                await Task.Delay(DelayAsyncMethod);
                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<PasswordRecoveryResetOutModel>> PasswordRecoveryReset(GenericRequest<PasswordRecoveryResetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                PasswordRecoveryResetOutModel retVal = new PasswordRecoveryResetOutModel();

                var data = model.Data ?? new PasswordRecoveryResetInModel();
                string pw = data.Pw ?? string.Empty;
                if (pw.Length < PasswordMinLength)
                {
                    retVal.AddMessage(InfrastructureMessages.Get("PasswordTooShort", PasswordMinLength), MessageType.Error);
                    return retVal;
                }

                var user = string.IsNullOrEmpty(data.UserId) ? null : await _userManager.FindByIdAsync(data.UserId);
                string? token = null;
                try
                {
                    token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(data.Token ?? string.Empty));
                }
                catch (FormatException) { }

                if (user == null || string.IsNullOrEmpty(token))
                {
                    retVal.AddMessage(InfrastructureMessages.Get("PasswordRecoveryLinkInvalid"), MessageType.Error);
                    return retVal;
                }

                var result = await _userManager.ResetPasswordAsync(user, token, pw);
                if (!result.Succeeded)
                {
                    // token scaduto, gia' usato o password non accettata
                    bool tokenNonValido = result.Errors.Any(e => e.Code == "InvalidToken");
                    retVal.AddMessage(tokenNonValido
                        ? InfrastructureMessages.Get("PasswordRecoveryLinkExpired", ScadenzaOre)
                        : string.Join(" ", result.Errors.Select(e => e.Description)), MessageType.Error);
                    return retVal;
                }

                // cambio password: le credenziali offline (lavoro senza rete) dell'utente non valgono piu' (ANALISI_INFRASTRUCTURE_OFFLINE.md)
                await _offlineDeviceRepository.RevocaDiUtenteAsync(user.Id, null, DateTime.Now);
                retVal.UserName = user.UserName ?? string.Empty;

                await Task.Delay(DelayAsyncMethod);
                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<PasswordChangeOutModel>> PasswordChange(GenericRequest<PasswordChangeInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                PasswordChangeOutModel retVal = new PasswordChangeOutModel();

                var data = model.Data ?? new PasswordChangeInModel();
                string userName = data.UserName?.Trim() ?? string.Empty;
                string pw = data.Pw ?? string.Empty;
                string newPw = data.NewPw ?? string.Empty;

                if (userName.Length == 0)
                    retVal.AddMessage(InfrastructureMessages.Get("PasswordRecoveryUserNameRequired"), MessageType.Error);
                if (newPw.Length < PasswordMinLength)
                    retVal.AddMessage(InfrastructureMessages.Get("PasswordTooShort", PasswordMinLength), MessageType.Error);
                else if (newPw == pw)
                    retVal.AddMessage(InfrastructureMessages.Get("PasswordChangeSamePassword"), MessageType.Error);
                if (retVal.Messages.Any())
                    return retVal;

                // utente sconosciuto o password attuale errata: stesso messaggio
                var user = await _userManager.FindByNameAsync(userName);
                if (user == null)
                {
                    retVal.AddMessage(InfrastructureMessages.Get("PasswordChangeWrongCredentials"), MessageType.Error);
                    return retVal;
                }

                var result = await _userManager.ChangePasswordAsync(user, pw, newPw);
                if (!result.Succeeded)
                {
                    bool passwordErrata = result.Errors.Any(e => e.Code == "PasswordMismatch");
                    retVal.AddMessage(passwordErrata
                        ? InfrastructureMessages.Get("PasswordChangeWrongCredentials")
                        : string.Join(" ", result.Errors.Select(e => e.Description)), MessageType.Error);
                    return retVal;
                }

                // cambio password: le credenziali offline (lavoro senza rete) dell'utente non valgono piu' (ANALISI_INFRASTRUCTURE_OFFLINE.md)
                await _offlineDeviceRepository.RevocaDiUtenteAsync(user.Id, null, DateTime.Now);
                retVal.UserName = user.UserName ?? userName;

                await Task.Delay(DelayAsyncMethod);
                return retVal;
            }, isSubProcess);
        }

        private async Task InviaEmailReset(string mail, string userName, string link)
        {
            string sito = SiteName.Value;
            string linkHtml = WebUtility.HtmlEncode(link);
            string subject = InfrastructureMessages.Get("PasswordRecoveryEmailSubject", sito, userName);
            string html = $@"<div style=""font-family:Arial,Helvetica,sans-serif;font-size:15px;color:#222;max-width:560px"">
  <h2 style=""margin:0 0 16px 0"">{WebUtility.HtmlEncode(sito)}</h2>
  <p>{Html("PasswordRecoveryEmailIntro", $"<b>{WebUtility.HtmlEncode(userName)}</b>")}</p>
  <p>{Html("PasswordRecoveryEmailOpenLink", ScadenzaOre)}</p>
  <p style=""margin:24px 0""><a href=""{linkHtml}"" style=""background:#ff7a00;color:#fff;padding:12px 22px;border-radius:22px;text-decoration:none;font-weight:bold"">{Html("PasswordRecoveryEmailButton")}</a></p>
  <p style=""color:#666;font-size:13px"">{Html("EmailButtonFallback")}<br>{linkHtml}</p>
  <p style=""color:#666;font-size:13px"">{Html("PasswordRecoveryEmailIgnore")}</p>
</div>";
            string text = $"{sito}\n\n{InfrastructureMessages.Get("PasswordRecoveryEmailIntro", userName)}\n" +
                          $"{InfrastructureMessages.Get("PasswordRecoveryEmailOpenLink", ScadenzaOre)}\n{link}\n\n" +
                          InfrastructureMessages.Get("PasswordRecoveryEmailIgnore");
            await _emailService.SendAsync(mail, subject, html, text);
        }

        // testo della chiave per l'HTML dell'email: si codifica il testo, i parametri arrivano gia' pronti per l'HTML
        private static string Html(string key, params object?[] htmlArgs)
            => string.Format(System.Globalization.CultureInfo.CurrentCulture, WebUtility.HtmlEncode(InfrastructureMessages.Get(key)), htmlArgs);
    }

    public interface IPasswordRecoveryService : IServiceBase
    {
        Task<GenericResult<PasswordRecoveryRequestOutModel>> PasswordRecoveryRequest(GenericRequest<PasswordRecoveryRequestInModel> model, Boolean isSubProcess);
        Task<GenericResult<PasswordRecoveryResetOutModel>> PasswordRecoveryReset(GenericRequest<PasswordRecoveryResetInModel> model, Boolean isSubProcess);
        Task<GenericResult<PasswordChangeOutModel>> PasswordChange(GenericRequest<PasswordChangeInModel> model, Boolean isSubProcess);
    }
}
