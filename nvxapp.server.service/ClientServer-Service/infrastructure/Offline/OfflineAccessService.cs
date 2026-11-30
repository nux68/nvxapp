using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using nvxapp.server.Base;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Localization;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Offline.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.Offline
{
    /*
     Lavoro senza rete (nvxapp.server/docs/ANALISI_INFRASTRUCTURE_OFFLINE.md): servizio delle pagine del client.
        - credenziale del dispositivo (sezione 3): OfflineDeviceRegister (dopo il login), OfflineDeviceList, OfflineDeviceRevoke
          (solo le proprie). Il valore si vede solo nella risposta di OfflineDeviceRegister. Un dispositivo = una credenziale
          attiva: una nuova registrazione dallo stesso dispositivo sostituisce la precedente.
        - revoca dell'HR (sezione 3.5): OfflineDeviceUserList / OfflineDeviceUserRevoke, CompanyAdmin e CompanyPowerAdmin,
          solo per utenti collegati all'azienda corrente.
        - impostazione dell'azienda (sezione 3.6): OfflineCompanySettingGet / Put, CompanyPowerAdmin. Attivo finche' non
          viene spento.
        - OfflineDevicePing: esempio di endpoint che accetta SOLO la credenziale (attributo OfflineDeviceOnly); i moduli
          fanno lo stesso con le loro API di invio.
     La revoca automatica a cambio password e disattivazione utente e' in IOfflineDeviceRepository.RevocaDiUtenteAsync
     (chiamata dai servizi che li eseguono) e, comunque, nella verifica della credenziale (OfflineDeviceAuthenticator).
    */
    public class OfflineAccessService : ServiceBase, IOfflineAccessService
    {
        /// <summary>durata della credenziale, rinnovata a ogni registrazione (a ogni login); Offline:DeviceDays</summary>
        public const int DefaultDeviceDays = 30;
        public const int MaxActiveDevicesPerUser = 10;

        private readonly IOfflineDeviceRepository _offlineDeviceRepository;
        private readonly IOfflineCompanySettingRepository _offlineCompanySettingRepository;
        private readonly IUserCompanyRepository _userCompanyRepository;

        public OfflineAccessService(IMapper mapper,
                                    UserManager<ApplicationUser> userManager,
                                    IAspNetUsersRepository aspNetUsersRepository,
                                    IOptions<JwtParameter> jwtParameter,
                                    IHttpContextAccessor httpContextAccessor,
                                    IConfiguration configuration,

                                    IOfflineDeviceRepository offlineDeviceRepository,
                                    IOfflineCompanySettingRepository offlineCompanySettingRepository,
                                    IUserCompanyRepository userCompanyRepository) : base(mapper, userManager, aspNetUsersRepository, jwtParameter, configuration, httpContextAccessor)
        {
            _offlineDeviceRepository = offlineDeviceRepository;
            _offlineCompanySettingRepository = offlineCompanySettingRepository;
            _userCompanyRepository = userCompanyRepository;
        }

        // ---------------------------------------------------------------------------
        // Credenziale del dispositivo
        // ---------------------------------------------------------------------------

        public virtual async Task<GenericResult<OfflineDeviceRegisterOutModel>> OfflineDeviceRegister(GenericRequest<OfflineDeviceRegisterInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new OfflineDeviceRegisterOutModel();
                var now = DateTime.Now;
                string userId = CurrentUserId;

                // solo chi ha fatto il login e lavora come se stesso, in un'azienda: mai mentre si impersona qualcuno
                int? idCompany = Id(this.CurrentCompany);
                if (string.IsNullOrEmpty(userId) || idCompany == null
                    || (!string.IsNullOrEmpty(this.UserIdFirstConnection) && this.UserIdFirstConnection != userId))
                    return retVal; // Enabled = false: nessuna credenziale, nessun errore (il login non ne risente)

                if (!await _offlineCompanySettingRepository.IsEnabledAsync(idCompany.Value))
                    return retVal;

                var collegato = await _userCompanyRepository.FindAll(x => x.IdCompany == idCompany && x.IdAspNetUsers == userId && !x.Disabled).AnyAsync();
                var utente = await _userManager.FindByIdAsync(userId);
                if (!collegato || utente == null || string.IsNullOrEmpty(utente.SecurityStamp))
                    return retVal;

                string deviceId = (model.Data?.DeviceId ?? string.Empty).Trim();
                if (!DeviceIdValido(deviceId))
                    throw new UserMessageException(InfrastructureMessages.Get("OfflineDeviceIdInvalid"));
                string name = (model.Data?.Name ?? string.Empty).Trim();
                if (name.Length == 0)
                    name = InfrastructureMessages.Get("OfflineDeviceDefaultName");
                if (name.Length > 100)
                    name = name[..100];

                // una sola riga per utente/dispositivo: se c'e' gia' (anche revocata o scaduta) si aggiorna a ogni login
                var esistente = await _offlineDeviceRepository.FindAll(x => x.IdAspNetUsers == userId && x.DeviceId == deviceId)
                                                              .OrderByDescending(x => x.RevokedAt == null).ThenByDescending(x => x.Id)
                                                              .FirstOrDefaultAsync();

                // sostituisce la credenziale attiva dello stesso dispositivo di un altro utente
                await _offlineDeviceRepository.RevocaDiDispositivoAsync(deviceId, now, esistente?.Id);

                // limite per utente: le piu' vecchie in eccesso si revocano (la riga di questo dispositivo non conta)
                var attive = await _offlineDeviceRepository.FindAll(x => x.IdAspNetUsers == userId && x.RevokedAt == null && x.ExpiresAt > now
                                                                         && (esistente == null || x.Id != esistente.Id))
                                                           .OrderByDescending(x => x.CreatedAt).ToListAsync();
                foreach (var vecchia in attive.Skip(MaxActiveDevicesPerUser - 1))
                {
                    vecchia.RevokedAt = now;
                    await _offlineDeviceRepository.UpdateAsync(vecchia);
                }

                int days = int.TryParse(_configuration["Offline:DeviceDays"], out var d) && d is >= 1 and <= 365 ? d : DefaultDeviceDays;
                string token = OfflineTokenValue.New();
                OfflineDevice entity;
                try
                {
                if (esistente != null)
                {
                    // nuovo token e nuova scadenza sulla stessa riga; la data di creazione resta quella della prima registrazione
                    esistente.IdCompany = idCompany.Value;
                    esistente.IdDealer = Id(this.CurrentDealer);
                    esistente.IdFinancialAdvisor = Id(this.CurrentFinancialAdvisor);
                    esistente.Tenant = string.IsNullOrEmpty(this.CurrentTenat) ? null : this.CurrentTenat;
                    esistente.Name = name;
                    esistente.TokenHash = OfflineTokenValue.Hash(token);
                    esistente.TokenPrefix = OfflineTokenValue.DisplayPrefix(token);
                    esistente.StampHash = OfflineTokenValue.Hash(utente.SecurityStamp);
                    esistente.ExpiresAt = now.AddDays(days);
                    esistente.RevokedAt = null;
                    entity = await _offlineDeviceRepository.UpdateAsync(esistente);
                }
                else
                entity = await _offlineDeviceRepository.CreateAsync(new OfflineDevice
                {
                    IdAspNetUsers = userId,
                    IdCompany = idCompany.Value,
                    IdDealer = Id(this.CurrentDealer),
                    IdFinancialAdvisor = Id(this.CurrentFinancialAdvisor),
                    Tenant = string.IsNullOrEmpty(this.CurrentTenat) ? null : this.CurrentTenat,
                    DeviceId = deviceId,
                    Name = name,
                    TokenHash = OfflineTokenValue.Hash(token),
                    TokenPrefix = OfflineTokenValue.DisplayPrefix(token),
                    StampHash = OfflineTokenValue.Hash(utente.SecurityStamp),
                    CreatedAt = now,
                    ExpiresAt = now.AddDays(days)
                });
                }
                catch (DbUpdateException)
                {
                    // due registrazioni contemporanee dello stesso dispositivo: l'indice univoco ne lascia passare una sola.
                    // Risposta pulita invece di un errore tecnico; il client ritenta al prossimo login
                    throw new UserMessageException(InfrastructureMessages.Get("OfflineDeviceConflict"));
                }

                // righe doppie dello stesso utente/dispositivo lasciate dai login precedenti
                await _offlineDeviceRepository.EliminaDoppioniAsync(userId, deviceId, entity.Id);

                retVal.Enabled = true;
                retVal.PinRequired = await _offlineCompanySettingRepository.IsPinRequiredAsync(idCompany.Value);
                retVal.Token = token;
                retVal.OfflineDevice = (await Modelli(new List<OfflineDevice> { entity }, now)).First();
                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<OfflineDeviceListOutModel>> OfflineDeviceList(GenericRequest<OfflineDeviceListInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new OfflineDeviceListOutModel();
                string userId = UtenteCorrente();
                bool showAll = model.Data?.ShowAll ?? false;
                var now = DateTime.Now;

                var devices = await _offlineDeviceRepository.FindAll(x => x.IdAspNetUsers == userId)
                                                            .Where(x => showAll || (x.RevokedAt == null && x.ExpiresAt > now))
                                                            .OrderByDescending(x => x.CreatedAt)
                                                            .Take(200)
                                                            .ToListAsync();
                retVal.OfflineDevice = await Modelli(devices, now);
                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<OfflineDeviceRevokeOutModel>> OfflineDeviceRevoke(GenericRequest<OfflineDeviceRevokeInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new OfflineDeviceRevokeOutModel();
                string userId = UtenteCorrente();
                var now = DateTime.Now;
                string deviceId = (model.Data?.DeviceId ?? string.Empty).Trim();

                // solo le proprie: un id di un altro utente vale come "non trovato"
                var query = _offlineDeviceRepository.FindAll(x => x.IdAspNetUsers == userId && x.RevokedAt == null);
                var devices = deviceId.Length > 0
                    ? await query.Where(x => x.DeviceId == deviceId).ToListAsync()
                    : await query.Where(x => x.Id == (model.Data != null ? model.Data.Id : 0)).ToListAsync();

                // il logout di un dispositivo che non ha (piu') credenziali non e' un errore
                if (devices.Count == 0 && deviceId.Length == 0)
                    throw new UserMessageException(InfrastructureMessages.Get("OfflineDeviceNotFound"));

                foreach (var device in devices)
                {
                    device.RevokedAt = now;
                    await _offlineDeviceRepository.UpdateAsync(device);
                }
                return retVal;
            }, isSubProcess);
        }

        // ---------------------------------------------------------------------------
        // Revoca dell'HR
        // ---------------------------------------------------------------------------

        public virtual async Task<GenericResult<OfflineDeviceUserListOutModel>> OfflineDeviceUserList(GenericRequest<OfflineDeviceUserListInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new OfflineDeviceUserListOutModel();
                int idCompany = await AziendaDaGestire(model.Data?.IdAspNetUsers);
                string idUser = model.Data!.IdAspNetUsers;
                var now = DateTime.Now;

                var devices = await _offlineDeviceRepository.FindAll(x => x.IdAspNetUsers == idUser && x.IdCompany == idCompany && x.RevokedAt == null && x.ExpiresAt > now)
                                                            .OrderByDescending(x => x.CreatedAt).ToListAsync();
                retVal.OfflineDevice = await Modelli(devices, now);
                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<OfflineDeviceUserRevokeOutModel>> OfflineDeviceUserRevoke(GenericRequest<OfflineDeviceUserRevokeInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new OfflineDeviceUserRevokeOutModel();
                int idCompany = await AziendaDaGestire(model.Data?.IdAspNetUsers);
                string idUser = model.Data!.IdAspNetUsers;
                var now = DateTime.Now;

                if (model.Data.Id == 0)
                    retVal.Revoked = await _offlineDeviceRepository.RevocaDiUtenteAsync(idUser, idCompany, now);
                else
                {
                    var device = await _offlineDeviceRepository.FindAll(x => x.Id == model.Data.Id && x.IdAspNetUsers == idUser && x.IdCompany == idCompany && x.RevokedAt == null).FirstOrDefaultAsync();
                    if (device == null)
                        throw new UserMessageException(InfrastructureMessages.Get("OfflineDeviceNotFound"));
                    device.RevokedAt = now;
                    await _offlineDeviceRepository.UpdateAsync(device);
                    retVal.Revoked = 1;
                }
                return retVal;
            }, isSubProcess);
        }

        // ---------------------------------------------------------------------------
        // Impostazione dell'azienda
        // ---------------------------------------------------------------------------

        public virtual async Task<GenericResult<OfflineCompanySettingGetOutModel>> OfflineCompanySettingGet(GenericRequest<OfflineCompanySettingGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new OfflineCompanySettingGetOutModel();
                int idCompany = await AziendaDaAmministrare();
                retVal.OfflineCompanySetting.Enabled = await _offlineCompanySettingRepository.IsEnabledAsync(idCompany);
                retVal.OfflineCompanySetting.PinRequired = await _offlineCompanySettingRepository.IsPinRequiredAsync(idCompany);
                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<OfflineCompanySettingPutOutModel>> OfflineCompanySettingPut(GenericRequest<OfflineCompanySettingPutInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new OfflineCompanySettingPutOutModel();
                int idCompany = await AziendaDaAmministrare();
                bool enabled = model.Data?.OfflineCompanySetting?.Enabled ?? true;
                bool pinRequired = model.Data?.OfflineCompanySetting?.PinRequired ?? false;

                var setting = await _offlineCompanySettingRepository.OfCompanyAsync(idCompany);
                if (setting == null)
                    setting = await _offlineCompanySettingRepository.CreateAsync(new OfflineCompanySetting { IdCompany = idCompany, Enabled = enabled, PinRequired = pinRequired });
                else
                {
                    setting.Enabled = enabled;
                    setting.PinRequired = pinRequired;
                    setting = await _offlineCompanySettingRepository.UpdateAsync(setting);
                }

                // spento: le credenziali dell'azienda non valgono piu' (lo controlla l'autenticatore) e si segnano come revocate
                if (!enabled)
                {
                    var now = DateTime.Now;
                    var attive = await _offlineDeviceRepository.FindAll(x => x.IdCompany == idCompany && x.RevokedAt == null).ToListAsync();
                    foreach (var device in attive)
                    {
                        device.RevokedAt = now;
                        await _offlineDeviceRepository.UpdateAsync(device);
                    }
                }

                retVal.OfflineCompanySetting = _mapper.Map<OfflineCompanySettingModel>(setting);
                return retVal;
            }, isSubProcess);
        }

        // ---------------------------------------------------------------------------
        // Verifica della credenziale
        // ---------------------------------------------------------------------------

        public virtual async Task<GenericResult<OfflineDevicePingOutModel>> OfflineDevicePing(GenericRequest<OfflineDevicePingInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new OfflineDevicePingOutModel();
                string idDevice = _httpContextAccessor.HttpContext?.User?.FindFirst(OfflineDeviceClaims.DeviceId)?.Value ?? string.Empty;
                var entity = int.TryParse(idDevice, out var id) ? await _offlineDeviceRepository.FindByIdAsync(id) : null;
                if (entity == null)
                    throw new UserMessageException(InfrastructureMessages.Get("OfflineDeviceNotFound"));
                retVal.ExpiresAt = entity.ExpiresAt;
                return retVal;
            }, isSubProcess);
        }

        // ---------------------------------------------------------------------------

        // utente che ha fatto il login (proprietario delle credenziali, anche mentre impersona qualcuno)
        private string UtenteCorrente()
        {
            string login = !string.IsNullOrEmpty(this.UserIdFirstConnection) ? this.UserIdFirstConnection : this.CurrentUserId;
            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(this.CurrentUserId))
                throw new UserMessageException(InfrastructureMessages.Get("OfflineNotAllowed"));
            return login;
        }

        private static int? Id(string? value) => int.TryParse(value, out var id) && id > 0 ? id : null;

        // 16-64 caratteri: lettere, cifre e trattini (un GUID va bene)
        private static bool DeviceIdValido(string value) =>
            value.Length is >= 16 and <= 64 && value.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');

        private async Task<bool> HaRuolo(params string[] ruoli)
        {
            var utente = await _userManager.FindByIdAsync(this.CurrentUserId);
            if (utente == null)
                return false;
            var suoi = await _userManager.GetRolesAsync(utente);
            return suoi.Any(r => ruoli.Contains(r, StringComparer.OrdinalIgnoreCase));
        }

        // azienda corrente, che solo il CompanyPowerAdmin puo' configurare
        private async Task<int> AziendaDaAmministrare()
        {
            int? idCompany = Id(this.CurrentCompany);
            if (idCompany == null)
                throw new UserMessageException(InfrastructureMessages.Get("OfflineNoCompany"));
            if (!await HaRuolo(nameof(RoleCode.CompanyPowerAdmin)))
                throw new UserMessageException(InfrastructureMessages.Get("OfflineNotAllowed"));
            return idCompany.Value;
        }

        // azienda corrente, per l'HR (CompanyAdmin o CompanyPowerAdmin) sugli utenti collegati all'azienda
        private async Task<int> AziendaDaGestire(string? idUtente)
        {
            int? idCompany = Id(this.CurrentCompany);
            if (idCompany == null)
                throw new UserMessageException(InfrastructureMessages.Get("OfflineNoCompany"));
            if (!await HaRuolo(nameof(RoleCode.CompanyPowerAdmin), nameof(RoleCode.CompanyAdmin)))
                throw new UserMessageException(InfrastructureMessages.Get("OfflineNotAllowed"));
            if (string.IsNullOrEmpty(idUtente) || !await _userCompanyRepository.FindAll(x => x.IdCompany == idCompany && x.IdAspNetUsers == idUtente).AnyAsync())
                throw new UserMessageException(InfrastructureMessages.Get("OfflineNotAllowed"));
            return idCompany.Value;
        }

        // modelli dell'elenco: nome dell'utente e stato
        private async Task<List<OfflineDeviceModel>> Modelli(List<OfflineDevice> devices, DateTime now)
        {
            var idUtenti = devices.Select(x => x.IdAspNetUsers).Distinct().ToList();
            var utenti = await _aspNetUsersRepository.FindAll(x => idUtenti.Contains(x.Id))
                                                     .Select(x => new { x.Id, x.UserName })
                                                     .ToDictionaryAsync(x => x.Id, x => x.UserName ?? string.Empty);

            var modelli = new List<OfflineDeviceModel>();
            foreach (var device in devices)
            {
                var modello = _mapper.Map<OfflineDeviceModel>(device);
                modello.UserName = utenti.GetValueOrDefault(device.IdAspNetUsers, string.Empty);
                modello.State = device.RevokedAt != null ? "revoked" : device.ExpiresAt <= now ? "expired" : "active";
                modelli.Add(modello);
            }
            return modelli;
        }
    }

    /// <summary>claim aggiunti alla richiesta autenticata con la credenziale offline (oltre a quelli del token dell'applicazione)</summary>
    public static class OfflineDeviceClaims
    {
        /// <summary>id della credenziale (OfflineDevice.Id)</summary>
        public const string DeviceId = "offlinedeviceid";
        public const string DeviceName = "offlinedevicename";
    }

    public interface IOfflineAccessService : IServiceBase
    {
        Task<GenericResult<OfflineDeviceRegisterOutModel>> OfflineDeviceRegister(GenericRequest<OfflineDeviceRegisterInModel> model, Boolean isSubProcess);
        Task<GenericResult<OfflineDeviceListOutModel>> OfflineDeviceList(GenericRequest<OfflineDeviceListInModel> model, Boolean isSubProcess);
        Task<GenericResult<OfflineDeviceRevokeOutModel>> OfflineDeviceRevoke(GenericRequest<OfflineDeviceRevokeInModel> model, Boolean isSubProcess);
        Task<GenericResult<OfflineDeviceUserListOutModel>> OfflineDeviceUserList(GenericRequest<OfflineDeviceUserListInModel> model, Boolean isSubProcess);
        Task<GenericResult<OfflineDeviceUserRevokeOutModel>> OfflineDeviceUserRevoke(GenericRequest<OfflineDeviceUserRevokeInModel> model, Boolean isSubProcess);
        Task<GenericResult<OfflineCompanySettingGetOutModel>> OfflineCompanySettingGet(GenericRequest<OfflineCompanySettingGetInModel> model, Boolean isSubProcess);
        Task<GenericResult<OfflineCompanySettingPutOutModel>> OfflineCompanySettingPut(GenericRequest<OfflineCompanySettingPutInModel> model, Boolean isSubProcess);
        Task<GenericResult<OfflineDevicePingOutModel>> OfflineDevicePing(GenericRequest<OfflineDevicePingInModel> model, Boolean isSubProcess);
    }
}
