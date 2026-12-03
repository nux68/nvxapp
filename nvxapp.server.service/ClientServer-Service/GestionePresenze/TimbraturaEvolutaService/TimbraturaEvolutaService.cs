using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using nvxapp.server.Base;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Entities.Tenant;
using nvxapp.server.data.Entities.Tenant.GestionePresenze;
using nvxapp.server.data.Localization;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.data.Repositories.Tenant.Common;
using nvxapp.server.data.Repositories.Tenant.GestionePresenze;
using nvxapp.server.service.ClientServer_Service.GestionePresenze._utility;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Az_SubCommessaAttivitaService;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Az_SubCommessaAttivitaService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_TimbraturaService;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_TimbraturaService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.TimbraturaEvolutaService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.TurniService;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Notification;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;
using QRCoder;
using Serilog;

namespace nvxapp.server.service.ClientServer_Service.GestionePresenze.TimbraturaEvolutaService
{
    /*
     Timbratura evoluta (AT-TIMB, ANALISI_ATTENDANCETRACKING_TIMBRATURA.md §4):
       - configurazione per sede (Az_SediTimbratura): QR, geofence, kiosk, limite delle differite
       - Stamp: timbratura dal telefono con QR (facoltativo o obbligatorio), posizione (geofence) e invio differito (offline)
       - QrCode: codice firmato e rotante della postazione, con l'immagine del QR
       - kiosk: registrazione del dispositivo e timbratura con PIN o badge del dipendente
     La timbratura creata e' una normale Dip_GG_Timbratura (Dip_GG_TimbraturaPut); come e' nata sta in Dip_GG_TimbraturaInfo.
    */
    public class TimbraturaEvolutaService : ServiceBase, ITimbraturaEvolutaService
    {
        private static readonly ConcurrentDictionary<string, (int Errori, DateTime Inizio, DateTime BloccatoFino)> _tentativiKiosk = new();
        private const int MaxErroriKiosk = 5;
        // kiosk senza rete: PIN o badge non riconosciuti all'invio (per kiosk); oltre il limite le timbrature restano in coda e si riprova piu' tardi
        private static readonly ConcurrentDictionary<string, (int Errori, DateTime Inizio, DateTime BloccatoFino)> _tentativiKioskOffline = new();
        private const int MaxNonRiconosciutiKioskOffline = 20;
        private static readonly TimeSpan FinestraKioskOffline = TimeSpan.FromMinutes(10);
        // avviso all'HR sui non riconosciuti: al massimo uno ogni 5 minuti per kiosk
        private static readonly ConcurrentDictionary<string, (DateTime Ultimo, int InAttesa, DateTime UltimaOra)> _avvisiKioskOffline = new();
        // elenco reparto - attivita' per il kiosk senza rete: oltre questo numero non si salva (si usera' sempre quella di default del dipendente)
        private const int MaxOpzioniKioskOffline = 100;
        // sblocco dei terminali (postazione QR e kiosk) con la password di un CompanyPowerAdmin: stesso limite del kiosk, per utente collegato
        private static readonly ConcurrentDictionary<string, (int Errori, DateTime Inizio, DateTime BloccatoFino)> _tentativiSblocco = new();
        private const double MaxPrecisioneMetri = 100;
        // validita' del ticket del QR (Opzioni): il tempo per scegliere reparto e attivita'
        private static readonly TimeSpan DurataTicket = TimeSpan.FromMinutes(3);

        private readonly ITurniUtility _turniUtility;
        private readonly IGestionePresenzeUserUtility _gestionePresenzeUserUtility;
        private readonly IDip_GG_TimbraturaService _dip_GG_TimbraturaService;
        private readonly IDip_GG_TimbraturaRepository _dip_GG_TimbraturaRepository;
        private readonly IAz_SediTimbraturaRepository _az_SediTimbraturaRepository;
        private readonly IDip_GG_TimbraturaInfoRepository _dip_GG_TimbraturaInfoRepository;
        private readonly IDip_TimbraturaPinRepository _dip_TimbraturaPinRepository;
        private readonly IAz_SediCommonRepository _az_SediRepository;
        private readonly IAz_SediRepartoCommonRepository _az_SediRepartoRepository;
        private readonly IAz_SediRepartoUserRepository _az_SediRepartoUserRepository;
        private readonly IDip_AnagraficaRepository _dip_AnagraficaRepository;
        private readonly IDip_RapportoLavoroRepository _dip_RapportoLavoroRepository;
        private readonly ILavoroAgileGiorno _lavoroAgileGiorno;
        private readonly IUserCompanyRepository _userCompanyRepository;
        private readonly IAz_SubCommessaAttivitaService _az_SubCommessaAttivitaService;
        private readonly IAz_SediRepartoAttivitaRepository _az_SediRepartoAttivitaRepository;
        private readonly IPar_AttivitaCompetenzaRepository _par_AttivitaCompetenzaRepository;
        private readonly IDip_CompetenzaCommonRepository _dip_CompetenzaRepository;
        private readonly INotificationSender _notificationSender;
        private readonly ICompanyRecipients _companyRecipients;

        public TimbraturaEvolutaService(IMapper mapper,
                                        UserManager<ApplicationUser> userManager,
                                        IAspNetUsersRepository aspNetUsersRepository,
                                        IOptions<JwtParameter> jwtParameter,
                                        IHttpContextAccessor httpContextAccessor,
                                        IConfiguration configuration,

                                        ITurniUtility turniUtility,
                                        IGestionePresenzeUserUtility gestionePresenzeUserUtility,
                                        IDip_GG_TimbraturaService dip_GG_TimbraturaService,
                                        IDip_GG_TimbraturaRepository dip_GG_TimbraturaRepository,
                                        IAz_SediTimbraturaRepository az_SediTimbraturaRepository,
                                        IDip_GG_TimbraturaInfoRepository dip_GG_TimbraturaInfoRepository,
                                        IDip_TimbraturaPinRepository dip_TimbraturaPinRepository,
                                        IAz_SediCommonRepository az_SediRepository,
                                        IAz_SediRepartoCommonRepository az_SediRepartoRepository,
                                        IAz_SediRepartoUserRepository az_SediRepartoUserRepository,
                                        IDip_AnagraficaRepository dip_AnagraficaRepository,
                                        IDip_RapportoLavoroRepository dip_RapportoLavoroRepository,
                                        ILavoroAgileGiorno lavoroAgileGiorno,
                                        IUserCompanyRepository userCompanyRepository,
                                        IAz_SubCommessaAttivitaService az_SubCommessaAttivitaService,
                                        IAz_SediRepartoAttivitaRepository az_SediRepartoAttivitaRepository,
                                        IPar_AttivitaCompetenzaRepository par_AttivitaCompetenzaRepository,
                                        IDip_CompetenzaCommonRepository dip_CompetenzaRepository,
                                        INotificationSender notificationSender,
                                        ICompanyRecipients companyRecipients) : base(mapper, userManager, aspNetUsersRepository, jwtParameter, configuration, httpContextAccessor)
        {
            _turniUtility = turniUtility;
            _gestionePresenzeUserUtility = gestionePresenzeUserUtility;
            _dip_GG_TimbraturaService = dip_GG_TimbraturaService;
            _dip_GG_TimbraturaRepository = dip_GG_TimbraturaRepository;
            _az_SediTimbraturaRepository = az_SediTimbraturaRepository;
            _dip_GG_TimbraturaInfoRepository = dip_GG_TimbraturaInfoRepository;
            _dip_TimbraturaPinRepository = dip_TimbraturaPinRepository;
            _az_SediRepository = az_SediRepository;
            _az_SediRepartoRepository = az_SediRepartoRepository;
            _az_SediRepartoUserRepository = az_SediRepartoUserRepository;
            _dip_AnagraficaRepository = dip_AnagraficaRepository;
            _dip_RapportoLavoroRepository = dip_RapportoLavoroRepository;
            _lavoroAgileGiorno = lavoroAgileGiorno;
            _userCompanyRepository = userCompanyRepository;
            _az_SubCommessaAttivitaService = az_SubCommessaAttivitaService;
            _az_SediRepartoAttivitaRepository = az_SediRepartoAttivitaRepository;
            _par_AttivitaCompetenzaRepository = par_AttivitaCompetenzaRepository;
            _dip_CompetenzaRepository = dip_CompetenzaRepository;
            _notificationSender = notificationSender;
            _companyRecipients = companyRecipients;
        }

        private static string Msg(string key, params object?[] args) => AttendanceTrackingMessages.Get(key, args);

        private async Task VerificaAdmin(bool powerAdmin = false)
        {
            bool ok = powerAdmin ? await _turniUtility.HaRuoloAsync(CurrentUserId, "CompanyPowerAdmin") : await _turniUtility.IsAdminAsync(CurrentUserId);
            if (!ok)
                throw new UserMessageException(Msg("TimbNonAutorizzato"));
        }

        private Az_Sedi SedeAzienda(int idAz_Sedi, int idAzienda)
            => _az_SediRepository.FindAll(s => s.Id == idAz_Sedi && s.IdAz_Anagrafica == idAzienda).FirstOrDefault()
               ?? throw new UserMessageException(Msg("TimbSedeNonValida"));

        private Az_SediTimbraturaModel Modello(Az_Sedi sede, Az_SediTimbratura? c) => new()
        {
            IdAz_Sedi = sede.Id,
            Sede = sede.Descrizione,
            Latitudine = c?.Latitudine,
            Longitudine = c?.Longitudine,
            RaggioMetri = c?.RaggioMetri ?? 200,
            RegolaGeofence = c?.RegolaGeofence ?? RegolaGeofence.Nessuna,
            QrAttivo = c?.QrAttivo ?? false,
            QrObbligatorio = c?.QrObbligatorio ?? false,
            QrDurataSecondi = c?.QrDurataSecondi ?? 30,
            KioskAttivo = c?.KioskAttivo ?? false,
            DifferitaMaxOre = c?.DifferitaMaxOre ?? 24,
            KioskRegistrato = !string.IsNullOrEmpty(c?.KioskToken)
        };

        private static string NuovoSegreto() => Base64Url(RandomNumberGenerator.GetBytes(32));

        private static string Base64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        // ── configurazione ────────────────────────────────────────────────

        public virtual async Task<GenericResult<TimbraturaEvoluta_SediOutModel>> Sedi(GenericRequest<TimbraturaEvoluta_SediInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new TimbraturaEvoluta_SediOutModel();
                int idAzienda = await _turniUtility.IdAziendaAsync(CurrentCompany);
                var sedi = _az_SediRepository.FindAll(s => s.IdAz_Anagrafica == idAzienda).OrderBy(s => s.Descrizione).ToList();
                var idSedi = sedi.Select(s => s.Id).ToList();
                var config = _az_SediTimbraturaRepository.FindAll(c => idSedi.Contains(c.IdAz_Sedi)).ToList();
                retVal.Sedi = sedi.Select(s => Modello(s, config.FirstOrDefault(c => c.IdAz_Sedi == s.Id))).ToList();
                // le coordinate servono solo all'HR
                if (!await _turniUtility.IsAdminAsync(CurrentUserId))
                    foreach (var s in retVal.Sedi) { s.Latitudine = null; s.Longitudine = null; }
                retVal.IdAz_Sedi_Proposta = SedeDelDipendente(CurrentUserId, idSedi);
                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<TimbraturaEvoluta_ConfigGetOutModel>> ConfigGet(GenericRequest<TimbraturaEvoluta_ConfigGetInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await VerificaAdmin();
                int idAzienda = await _turniUtility.IdAziendaAsync(CurrentCompany);
                var sede = SedeAzienda(model.Data.IdAz_Sedi, idAzienda);
                var c = _az_SediTimbraturaRepository.FindAll(x => x.IdAz_Sedi == sede.Id).FirstOrDefault();
                return new TimbraturaEvoluta_ConfigGetOutModel { Config = Modello(sede, c) };
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<TimbraturaEvoluta_ConfigPutOutModel>> ConfigPut(GenericRequest<TimbraturaEvoluta_ConfigPutInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await VerificaAdmin(powerAdmin: true);
                int idAzienda = await _turniUtility.IdAziendaAsync(CurrentCompany);
                var m = model.Data.Config;
                var sede = SedeAzienda(m.IdAz_Sedi, idAzienda);

                if ((m.Latitudine == null) != (m.Longitudine == null) ||
                    (m.Latitudine is double lat && (lat < -90 || lat > 90)) || (m.Longitudine is double lon && (lon < -180 || lon > 180)))
                    throw new UserMessageException(Msg("TimbCoordinateNonValide"));
                if (m.RegolaGeofence != RegolaGeofence.Nessuna && m.Latitudine == null)
                    throw new UserMessageException(Msg("TimbGeofenceSenzaCoordinate"));

                var c = _az_SediTimbraturaRepository.FindAll(x => x.IdAz_Sedi == sede.Id).FirstOrDefault() ?? new Az_SediTimbratura { IdAz_Sedi = sede.Id };
                c.Latitudine = m.Latitudine;
                c.Longitudine = m.Longitudine;
                c.RaggioMetri = Math.Clamp(m.RaggioMetri, 10, 100000);
                c.RegolaGeofence = m.RegolaGeofence;
                c.QrAttivo = m.QrAttivo;
                c.QrObbligatorio = m.QrAttivo && m.QrObbligatorio;
                c.QrDurataSecondi = Math.Clamp(m.QrDurataSecondi, 10, 600);
                c.KioskAttivo = m.KioskAttivo;
                c.DifferitaMaxOre = Math.Clamp(m.DifferitaMaxOre, 0, 24 * 31);
                if (c.QrAttivo && (string.IsNullOrEmpty(c.QrSegreto) || m.RigeneraSegretoQr))
                    c.QrSegreto = NuovoSegreto();
                if (!c.KioskAttivo)
                    c.KioskToken = null;
                c = await _az_SediTimbraturaRepository.UpsertAsync(c);
                return new TimbraturaEvoluta_ConfigPutOutModel { Config = Modello(sede, c) };
            }, isSubProcess);
        }

        // ── QR ────────────────────────────────────────────────────────────

        public static long Slot(DateTime ora, int durataSecondi)
            => new DateTimeOffset(ora).ToUnixTimeSeconds() / Math.Max(1, durataSecondi);

        public static string Firma(string segreto, int idAz_Sedi, long slot)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(segreto));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes($"{idAz_Sedi}.{slot}"));
            return Base64Url(hash[..16]);
        }

        public static string CodiceQr(string segreto, int idAz_Sedi, long slot) => $"{idAz_Sedi}.{slot}.{Firma(segreto, idAz_Sedi, slot)}";

        public static (int IdAz_Sedi, long Slot, string Firma)? LeggiCodice(string? codice)
        {
            var parti = (codice ?? string.Empty).Trim().Split('.');
            if (parti.Length != 3 || !int.TryParse(parti[0], out var idSede) || !long.TryParse(parti[1], out var slot) || parti[2].Length == 0)
                return null;
            return (idSede, slot, parti[2]);
        }

        // ticket del QR (AT-TIMB.7): "t.<sede>.<slot>.<scadenza unix>.<firma>", firmato col segreto della sede e legato all'utente
        public static string FirmaTicket(string segreto, string idAspNetUsers, int idAz_Sedi, long slot, long scadenza)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(segreto));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes($"t|{idAspNetUsers}|{idAz_Sedi}|{slot}|{scadenza}"));
            return Base64Url(hash[..16]);
        }

        public static string Ticket(string segreto, string idAspNetUsers, int idAz_Sedi, long slot, long scadenza)
            => $"t.{idAz_Sedi}.{slot}.{scadenza}.{FirmaTicket(segreto, idAspNetUsers, idAz_Sedi, slot, scadenza)}";

        public static (int IdAz_Sedi, long Slot, long Scadenza, string Firma)? LeggiTicket(string? ticket)
        {
            var parti = (ticket ?? string.Empty).Trim().Split('.');
            if (parti.Length != 5 || parti[0] != "t" || !int.TryParse(parti[1], out var idSede) || !long.TryParse(parti[2], out var slot) ||
                !long.TryParse(parti[3], out var scadenza) || parti[4].Length == 0)
                return null;
            return (idSede, slot, scadenza, parti[4]);
        }

        // codice del QR valido ora (firma, slot corrente o precedente) e non ancora usato dal dipendente
        private void VerificaCodiceQr(Az_SediTimbratura? config, (int IdAz_Sedi, long Slot, string Firma) qr, DateTime ora, int idDip_RapportoLavoro)
        {
            if (config == null || !config.QrAttivo || string.IsNullOrEmpty(config.QrSegreto))
                throw new UserMessageException(Msg("TimbQrNonAttivo"));
            var atteso = Firma(config.QrSegreto, qr.IdAz_Sedi, qr.Slot);
            if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(atteso), Encoding.ASCII.GetBytes(qr.Firma)))
                throw new UserMessageException(Msg("TimbQrNonValido"));
            var slotOra = Slot(ora, config.QrDurataSecondi);
            if (qr.Slot > slotOra || qr.Slot < slotOra - 1)
                throw new UserMessageException(Msg("TimbQrScaduto"));
            VerificaQrNonUsato(qr.IdAz_Sedi, qr.Slot, idDip_RapportoLavoro);
        }

        private void VerificaQrNonUsato(int idAz_Sedi, long slot, int idDip_RapportoLavoro)
        {
            if (_dip_GG_TimbraturaInfoRepository.FindAll(i => i.IdAz_Sedi == idAz_Sedi && i.QrSlot == slot && i.IdDip_RapportoLavoro == idDip_RapportoLavoro).Any())
                throw new UserMessageException(Msg("TimbQrGiaUsato"));
        }

        public virtual async Task<GenericResult<TimbraturaEvoluta_QrCodeOutModel>> QrCode(GenericRequest<TimbraturaEvoluta_QrCodeInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await VerificaAdmin();
                int idAzienda = await _turniUtility.IdAziendaAsync(CurrentCompany);
                var sede = SedeAzienda(model.Data.IdAz_Sedi, idAzienda);
                var c = _az_SediTimbraturaRepository.FindAll(x => x.IdAz_Sedi == sede.Id).FirstOrDefault();
                if (c == null || !c.QrAttivo || string.IsNullOrEmpty(c.QrSegreto))
                    throw new UserMessageException(Msg("TimbQrNonAttivo"));

                var ora = DateTime.Now;
                var slot = Slot(ora, c.QrDurataSecondi);
                var retVal = new TimbraturaEvoluta_QrCodeOutModel
                {
                    Codice = CodiceQr(c.QrSegreto, sede.Id, slot),
                    DurataSecondi = c.QrDurataSecondi,
                    ScadeTraSecondi = (int)((slot + 1) * c.QrDurataSecondi - new DateTimeOffset(ora).ToUnixTimeSeconds())
                };
                var origine = (model.Data.Origine ?? string.Empty).Trim().TrimEnd('/');
                retVal.Url = origine.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || origine.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                    ? $"{origine}/timbraturaqr?c={Uri.EscapeDataString(retVal.Codice)}"
                    : retVal.Codice;

                using var generator = new QRCodeGenerator();
                using var data = generator.CreateQrCode(retVal.Url, QRCodeGenerator.ECCLevel.M);
                retVal.ImmaginePng = Convert.ToBase64String(new PngByteQRCode(data).GetGraphic(8));
                return retVal;
            }, isSubProcess);
        }

        // ── timbratura ────────────────────────────────────────────────────

        // sede del primo reparto in cui l'utente lavora (null se nessuno o non dell'azienda)
        private int? SedeDelDipendente(string idAspNetUsers, List<int> idSediAzienda)
        {
            var reparti = _az_SediRepartoUserRepository.FindAll(x => x.IdAspNetUsers == idAspNetUsers && x.UserInDepartment &&
                                                                           (x.DataDal == null || x.DataDal <= DateTime.Today) && (x.DataAl == null || x.DataAl >= DateTime.Today))
                                                       .Select(x => x.IdAz_SediReparto).ToList();
            var sedi = _az_SediRepartoRepository.FindAll(r => reparti.Contains(r.Id)).Select(r => r.IdAz_Sedi).ToList();
            return sedi.FirstOrDefault(s => idSediAzienda.Contains(s)) is int s && s > 0 ? s : null;
        }

        // distanza in metri tra due punti (formula dell'emisenoverso)
        public static double Distanza(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371000;
            double rad(double g) => g * Math.PI / 180;
            var dLat = rad(lat2 - lat1);
            var dLon = rad(lon2 - lon1);
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(rad(lat1)) * Math.Cos(rad(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return 2 * R * Math.Asin(Math.Min(1, Math.Sqrt(a)));
        }

        private class Esito
        {
            public DateTime Ora;
            public int? IdAz_Sedi;
            public int? IdAz_SediReparto;
            public long? QrSlot;
            public EsitoGeofence Geofence = EsitoGeofence.NonRichiesto;
            public double? Distanza;
            public double? Latitudine, Longitudine, Precisione;
            public bool Differita;
            public DateTime? DataDispositivo;
            public string? Avviso;
            public string? IdDispositivo;
            public AnomaliaTimbraturaOffline Anomalia = AnomaliaTimbraturaOffline.Nessuna;
            // l'id del dispositivo era gia' stato ricevuto (anche in contemporanea): la timbratura esiste, non ne e' stata creata un'altra
            public bool Duplicato;
        }

        private static string? IdDispositivoValido(string? id)
        {
            id = id?.Trim();
            if (string.IsNullOrEmpty(id))
                return null;
            if (id.Length > 64 || !id.All(c => char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_'))
                throw new UserMessageException(Msg("TimbIdDispositivoNonValido"));
            return id;
        }

        // timbratura gia' ricevuta con questo id del dispositivo (stesso rapporto di lavoro): risposta gia' pronta
        private TimbraturaEvoluta_StampOutModel? GiaRicevuta(int idDip_RapportoLavoro, string idDispositivo)
        {
            var info = _dip_GG_TimbraturaInfoRepository.FindAll(i => i.IdDip_RapportoLavoro == idDip_RapportoLavoro && i.IdDispositivo == idDispositivo).FirstOrDefault();
            if (info == null)
                return null;
            var ora = _dip_GG_TimbraturaRepository.FindAll(t => t.Id == info.IdDip_GG_Timbratura).Select(t => t.Timbratura).FirstOrDefault();
            var retVal = new TimbraturaEvoluta_StampOutModel { Info = ModelloInfo(info, ora), Duplicato = true };
            retVal.Messages.Add(new Message(Msg("TimbOfflineGiaRicevuta"), MessageType.Information));
            return retVal;
        }

        // lavoro senza rete: un errore di regola (UserMessageException) e' uno scarto definitivo con il motivo (Scartata); ogni altro errore resta
        // tecnico e la coda riprova. Online (Offline = false) nessuna differenza.
        public virtual async Task<GenericResult<TimbraturaEvoluta_StampOutModel>> Stamp(GenericRequest<TimbraturaEvoluta_StampInModel> model, bool isSubProcess)
        {
            if (!model.Data.Offline)
                return await StampCore(model, isSubProcess);
            return await ExecuteAction(model, async () =>
            {
                try { return (await StampCore(model, true)).Data!; }
                catch (UserMessageException ex)
                {
                    var scartata = new TimbraturaEvoluta_StampOutModel { Scartata = true };
                    scartata.Messages.Add(new Message(ex.Message, MessageType.Warning));
                    return scartata;
                }
            }, isSubProcess);
        }

        private async Task<GenericResult<TimbraturaEvoluta_StampOutModel>> StampCore(GenericRequest<TimbraturaEvoluta_StampInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new TimbraturaEvoluta_StampOutModel();
                var m = model.Data;
                int idAzienda = await _turniUtility.IdAziendaAsync(CurrentCompany);
                var dip = await _gestionePresenzeUserUtility.Get_DipAna_DipRapp(CurrentUserId, true);
                if (dip?.dip_RapportoLavoro == null || dip.dip_Anagrafica == null)
                    throw new UserMessageException(Msg("EmploymentNotFound"));
                var rapporto = dip.dip_RapportoLavoro;
                var adesso = DateTime.Now;
                var esito = new Esito
                {
                    Ora = new DateTime(adesso.Year, adesso.Month, adesso.Day, adesso.Hour, adesso.Minute, 0),
                    Latitudine = m.Latitudine,
                    Longitudine = m.Longitudine,
                    Precisione = m.PrecisioneMetri,
                    IdDispositivo = IdDispositivoValido(m.IdDispositivo)
                };

                // anti-doppione (lavoro senza rete): l'id del dispositivo gia' ricevuto non crea un'altra timbratura (prima di ogni altro controllo:
                // il QR, ad esempio, risulterebbe gia' usato)
                if (esito.IdDispositivo != null && GiaRicevuta(rapporto.Id, esito.IdDispositivo) is { } giaRicevuta)
                    return giaRicevuta;

                var idSediAzienda = _az_SediRepository.FindAll(s => s.IdAz_Anagrafica == idAzienda).Select(s => s.Id).ToList();

                // sede: quella del ticket o del QR, quella indicata o quella del reparto del dipendente
                var ticket = string.IsNullOrWhiteSpace(m.Ticket) ? null : LeggiTicket(m.Ticket);
                if (!string.IsNullOrWhiteSpace(m.Ticket) && ticket == null)
                    throw new UserMessageException(Msg("TimbQrNonValido"));
                var qr = ticket != null || string.IsNullOrWhiteSpace(m.Codice) ? null : LeggiCodice(m.Codice);
                if (ticket == null && !string.IsNullOrWhiteSpace(m.Codice) && qr == null)
                    throw new UserMessageException(Msg("TimbQrNonValido"));
                // timbratura normale differita dalla coda offline (Normale vale solo con Offline: online il campo si ignora): niente QR ne' sede
                // indicati dal client; la sede e' quella del dipendente e ne valgono TUTTI i vincoli (limite delle differite, QR obbligatorio,
                // geofence che blocca): la normale non ha mai meno vincoli della timbratura in sede. L'attivita' e' tra quelle consentite.
                var normale = m.Normale && m.Offline;
                if (normale && (ticket != null || qr != null))
                    throw new UserMessageException(Msg("TimbQrNonValido"));
                esito.IdAz_Sedi = normale ? SedeDelDipendente(CurrentUserId, idSediAzienda) : ticket?.IdAz_Sedi ?? qr?.IdAz_Sedi ?? m.IdAz_Sedi ?? SedeDelDipendente(CurrentUserId, idSediAzienda);
                if (esito.IdAz_Sedi != null && !idSediAzienda.Contains(esito.IdAz_Sedi.Value))
                    throw new UserMessageException(ticket != null || qr != null ? Msg("TimbQrNonValido") : Msg("TimbSedeNonValida"));
                var config = esito.IdAz_Sedi != null ? _az_SediTimbraturaRepository.FindAll(c => c.IdAz_Sedi == esito.IdAz_Sedi).FirstOrDefault() : null;

                // offline: vale l'ora del dispositivo, entro il limite della sede (senza configurazione 24 ore)
                if (m.Offline)
                {
                    if (!DateTime.TryParse(m.DataDispositivo, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var oraDispositivo))
                        throw new UserMessageException(Msg("TimbDataDispositivoNonValida"));
                    int maxOre = config?.DifferitaMaxOre ?? 24;
                    if (maxOre <= 0)
                        throw new UserMessageException(Msg("TimbDifferitaNonAccettata"));
                    if (oraDispositivo > adesso.AddMinutes(5))
                        throw new UserMessageException(Msg("TimbDifferitaFutura"));
                    if (adesso - oraDispositivo > TimeSpan.FromHours(maxOre))
                        throw new UserMessageException(Msg("TimbDifferitaOltreLimite", maxOre));
                    esito.Ora = new DateTime(oraDispositivo.Year, oraDispositivo.Month, oraDispositivo.Day, oraDispositivo.Hour, oraDispositivo.Minute, 0);
                    esito.Differita = true;
                    esito.DataDispositivo = oraDispositivo;
                }

                // QR firmato: slot dell'ora della timbratura o il precedente, una sola volta per dipendente
                var oraRiferimento = esito.Differita ? esito.DataDispositivo!.Value : adesso;
                if (ticket != null)
                {
                    // ticket di Opzioni: il codice e' gia' stato verificato alla lettura, qui firma (utente compreso) e scadenza
                    if (config == null || !config.QrAttivo || string.IsNullOrEmpty(config.QrSegreto))
                        throw new UserMessageException(Msg("TimbQrNonAttivo"));
                    var atteso = FirmaTicket(config.QrSegreto, CurrentUserId, ticket.Value.IdAz_Sedi, ticket.Value.Slot, ticket.Value.Scadenza);
                    if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(atteso), Encoding.ASCII.GetBytes(ticket.Value.Firma)))
                        throw new UserMessageException(Msg("TimbQrNonValido"));
                    // timbratura entro la validita' del ticket; differita: l'ora del dispositivo non puo' precedere l'emissione del ticket
                    var oraTicket = new DateTimeOffset(oraRiferimento).ToUnixTimeSeconds();
                    if (oraTicket > ticket.Value.Scadenza || oraTicket < ticket.Value.Scadenza - (long)DurataTicket.TotalSeconds - 60)
                        throw new UserMessageException(Msg("TimbQrScaduto"));
                    VerificaQrNonUsato(ticket.Value.IdAz_Sedi, ticket.Value.Slot, rapporto.Id);
                    esito.QrSlot = ticket.Value.Slot;
                }
                else if (qr != null)
                {
                    VerificaCodiceQr(config, qr.Value, oraRiferimento, rapporto.Id);
                    esito.QrSlot = qr.Value.Slot;
                }
                else if (config?.QrObbligatorio == true)
                    throw new UserMessageException(Msg("TimbQrObbligatorio"));

                // geofence (non nei giorni di lavoro agile approvati)
                if (config != null && config.RegolaGeofence != RegolaGeofence.Nessuna && config.Latitudine != null && config.Longitudine != null)
                {
                    if (_lavoroAgileGiorno.IsGiornoLavoroAgile(rapporto.Id, esito.Ora.Date))
                        esito.Geofence = EsitoGeofence.LavoroAgile;
                    else if (m.Latitudine == null || m.Longitudine == null)
                        esito.Geofence = EsitoGeofence.PosizioneMancante;
                    else
                    {
                        esito.Distanza = Math.Round(Distanza(config.Latitudine.Value, config.Longitudine.Value, m.Latitudine.Value, m.Longitudine.Value), 1);
                        var tolleranza = Math.Min(Math.Max(0, m.PrecisioneMetri ?? 0), MaxPrecisioneMetri);
                        esito.Geofence = esito.Distanza <= config.RaggioMetri + tolleranza ? EsitoGeofence.Dentro : EsitoGeofence.Fuori;
                    }

                    if (esito.Geofence == EsitoGeofence.Fuori || esito.Geofence == EsitoGeofence.PosizioneMancante)
                    {
                        var testo = esito.Geofence == EsitoGeofence.Fuori ? Msg("TimbFuoriGeofence", (int)esito.Distanza!.Value, config.RaggioMetri) : Msg("TimbPosizioneMancante");
                        if (config.RegolaGeofence == RegolaGeofence.Blocca)
                            throw new UserMessageException(testo);
                        esito.Avviso = testo;
                    }
                }

                // reparto-attivita': una delle opzioni della sede (AT-TIMB.7); senza sede l'attivita' consentita (come la timbratura semplice)
                int idAttivita;
                if (esito.IdAz_Sedi != null && !normale)
                {
                    var (opzioni, indiceDefault) = await OpzioniAsync(dip.dip_Anagrafica, rapporto.Id, esito.IdAz_Sedi.Value);
                    TimbraturaOpzioneModel scelta;
                    if (m.Offline && m.AttivitaDaCompletare && opzioni.Count > 0)
                    {
                        // dati del dispositivo scaduti o mancanti: attivita' non scelta, si salva con quella di default
                        scelta = opzioni[Math.Clamp(indiceDefault, 0, opzioni.Count - 1)];
                        esito.Anomalia = AnomaliaTimbraturaOffline.DaCompletare;
                    }
                    else if (m.Offline && opzioni.Count > 0 && m.IdAz_SubCommessaAttivita > 0
                             && !opzioni.Any(o => o.IdAz_SubCommessaAttivita == m.IdAz_SubCommessaAttivita && o.IdAz_SediReparto == m.IdAz_SediReparto))
                    {
                        // attivita' scelta offline non piu' valida (revocata, competenza tolta...): non si scarta la timbratura
                        scelta = opzioni[Math.Clamp(indiceDefault, 0, opzioni.Count - 1)];
                        esito.Anomalia = AnomaliaTimbraturaOffline.AttivitaNonValida;
                    }
                    else
                        scelta = Scelta(opzioni, indiceDefault, m.IdAz_SubCommessaAttivita, m.IdAz_SediReparto);
                    idAttivita = scelta.IdAz_SubCommessaAttivita;
                    esito.IdAz_SediReparto = scelta.IdAz_SediReparto;
                }
                else if (m.Offline && m.AttivitaDaCompletare)
                {
                    idAttivita = await _gestionePresenzeUserUtility.GetIdAz_SubCommessaAttivita_4Timbratura(rapporto.Id, 0);
                    esito.Anomalia = AnomaliaTimbraturaOffline.DaCompletare;
                }
                else
                {
                    idAttivita = await _gestionePresenzeUserUtility.GetIdAz_SubCommessaAttivita_4Timbratura(rapporto.Id, m.IdAz_SubCommessaAttivita);
                    var nonConsentita = await _gestionePresenzeUserUtility.VerificaAttivitaConsentita(rapporto.Id, idAttivita);
                    if (nonConsentita != null)
                    {
                        if (!m.Offline)
                            throw new UserMessageException(nonConsentita);
                        // offline: attivita' non piu' valida, si salva con quella di default e l'HR ne e' informato
                        idAttivita = await _gestionePresenzeUserUtility.GetIdAz_SubCommessaAttivita_4Timbratura(rapporto.Id, 0);
                        esito.Anomalia = AnomaliaTimbraturaOffline.AttivitaNonValida;
                    }
                }

                retVal.Info = await Registra(rapporto, idAttivita, esito, esito.QrSlot != null ? OrigineTimbratura.Qr : OrigineTimbratura.App, null);
                retVal.Duplicato = esito.Duplicato;
                if (esito.Duplicato)
                    retVal.Messages.Add(new Message(Msg("TimbOfflineGiaRicevuta"), MessageType.Information));
                else
                {
                    if (esito.Avviso != null)
                        retVal.Messages.Add(new Message(esito.Avviso, MessageType.Warning));
                    if (esito.Anomalia != AnomaliaTimbraturaOffline.Nessuna)
                        retVal.Messages.Add(new Message(Msg("TimbOfflineAnomalia_" + esito.Anomalia), MessageType.Warning));
                }
                return retVal;
            }, isSubProcess);
        }

        // ── reparto e attivita' (AT-TIMB.7) ───────────────────────────────

        // opzioni dell'utente collegato: dal codice del QR (verificato, con il ticket per lo Stamp) o dalla sede indicata/del dipendente
        public virtual async Task<GenericResult<TimbraturaEvoluta_OpzioniOutModel>> Opzioni(GenericRequest<TimbraturaEvoluta_OpzioniInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var retVal = new TimbraturaEvoluta_OpzioniOutModel();
                var m = model.Data;
                int idAzienda = await _turniUtility.IdAziendaAsync(CurrentCompany);
                var dip = await _gestionePresenzeUserUtility.Get_DipAna_DipRapp(CurrentUserId, true);
                if (dip?.dip_RapportoLavoro == null || dip.dip_Anagrafica == null)
                    throw new UserMessageException(Msg("EmploymentNotFound"));
                var idSediAzienda = _az_SediRepository.FindAll(s => s.IdAz_Anagrafica == idAzienda).Select(s => s.Id).ToList();

                if (!string.IsNullOrWhiteSpace(m.Codice))
                {
                    var qr = LeggiCodice(m.Codice);
                    if (qr == null || !idSediAzienda.Contains(qr.Value.IdAz_Sedi))
                        throw new UserMessageException(Msg("TimbQrNonValido"));
                    var config = _az_SediTimbraturaRepository.FindAll(c => c.IdAz_Sedi == qr.Value.IdAz_Sedi).FirstOrDefault();
                    var adesso = DateTime.Now;
                    VerificaCodiceQr(config, qr.Value, adesso, dip.dip_RapportoLavoro.Id);
                    var scadenza = new DateTimeOffset(adesso.Add(DurataTicket)).ToUnixTimeSeconds();
                    retVal.Ticket = Ticket(config!.QrSegreto!, CurrentUserId, qr.Value.IdAz_Sedi, qr.Value.Slot, scadenza);
                    retVal.IdAz_Sedi = qr.Value.IdAz_Sedi;
                }
                else
                {
                    retVal.IdAz_Sedi = m.IdAz_Sedi ?? SedeDelDipendente(CurrentUserId, idSediAzienda);
                    if (retVal.IdAz_Sedi != null && !idSediAzienda.Contains(retVal.IdAz_Sedi.Value))
                        throw new UserMessageException(Msg("TimbSedeNonValida"));
                }

                if (retVal.IdAz_Sedi != null)
                    (retVal.Opzioni, retVal.IndiceDefault) = await OpzioniAsync(dip.dip_Anagrafica, dip.dip_RapportoLavoro.Id, retVal.IdAz_Sedi.Value);
                return retVal;
            }, isSubProcess);
        }

        /*
         Reparto - attivita' della sede compatibili con il dipendente (ANALISI_ATTENDANCETRACKING_TIMBRATURA.md §4.6):
           - attivita' consentite al dipendente (sub commesse sue o dei suoi reparti) per cui ha le competenze
             (almeno una di quelle richieste; senza competenze richieste va bene per tutti, come Az_SubCommessa/GetCompatibili)
           - per ogni reparto della sede: le attivita' che vi si svolgono (Az_SediRepartoAttivita); un reparto senza attivita'
             configurate solo se il dipendente ne fa parte, con tutte le sue attivita' compatibili
           - nessuna coppia: le attivita' compatibili senza reparto; ancora nessuna: l'attivita' proposta (non si blocca mai)
         Default: l'attivita' proposta (ultima timbratura, rapporto, prima consentita) se c'e', altrimenti la prima opzione.
        */
        private async Task<(List<TimbraturaOpzioneModel> Opzioni, int IndiceDefault)> OpzioniAsync(Dip_Anagrafica anagrafica, int idDip_RapportoLavoro, int idAz_Sedi)
        {
            var oggi = DateTime.Today;
            var idAspNetUsers = anagrafica.IdAspNetUsers ?? string.Empty;

            var elenco = (await _az_SubCommessaAttivitaService.GetAll_4FullList(new GenericRequest<Az_SubCommessaAttivita_GetAll_4FullList_InModel>(), true)).Data?.Az_SubCommessaAttivita
                         ?? new List<Az_SubCommessaAttivita_4FullListModel>();
            var consentite = _gestionePresenzeUserUtility.GetIdAz_SubCommessaAttivita_Consentite(idAspNetUsers);
            var attivita = elenco.Where(a => consentite.Contains(a.SubCommessaAttivita_Id)).ToList();

            var idPar_Attivita = attivita.Select(a => a.SubCommessaAttivita_IdPar_Attivita).Distinct().ToList();
            var richieste = _par_AttivitaCompetenzaRepository.FindAll(x => idPar_Attivita.Contains(x.IdPar_Attivita)).ToList();
            var competenze = _dip_CompetenzaRepository.FindAll(x => x.IdDip_Anagrafica == anagrafica.Id).Select(x => x.IdPar_Competenza).ToList();
            bool Compatibile(int idPar)
            {
                var r = richieste.Where(x => x.IdPar_Attivita == idPar).Select(x => x.IdPar_Competenza).ToList();
                return r.Count == 0 || r.Any(competenze.Contains);
            }
            attivita = attivita.Where(a => Compatibile(a.SubCommessaAttivita_IdPar_Attivita)).ToList();

            var reparti = _az_SediRepartoRepository.FindAll(r => r.IdAz_Sedi == idAz_Sedi).OrderBy(r => r.Descrizione).ToList();
            var idReparti = reparti.Select(r => r.Id).ToList();
            var mieiReparti = _az_SediRepartoUserRepository.FindAll(x => x.IdAspNetUsers == idAspNetUsers && x.UserInDepartment && idReparti.Contains(x.IdAz_SediReparto) &&
                                                                         (x.DataDal == null || x.DataDal <= oggi) && (x.DataAl == null || x.DataAl >= oggi))
                                                           .Select(x => x.IdAz_SediReparto).Distinct().ToList();
            var svolte = _az_SediRepartoAttivitaRepository.FindAll(x => idReparti.Contains(x.IdAz_SediReparto)).ToList();

            var opzioni = new List<TimbraturaOpzioneModel>();
            foreach (var reparto in reparti)
            {
                var attivitaReparto = svolte.Where(x => x.IdAz_SediReparto == reparto.Id).Select(x => x.IdPar_Attivita).ToList();
                if (attivitaReparto.Count == 0 && !mieiReparti.Contains(reparto.Id))
                    continue;
                opzioni.AddRange(attivita.Where(a => attivitaReparto.Count == 0 || attivitaReparto.Contains(a.SubCommessaAttivita_IdPar_Attivita))
                                         .Select(a => Opzione(a, reparto.Id, reparto.Descrizione)));
            }
            if (opzioni.Count == 0)
                opzioni = attivita.Select(a => Opzione(a, null, null)).ToList();

            int proposta = await _gestionePresenzeUserUtility.GetIdAz_SubCommessaAttivita_Proposta(idDip_RapportoLavoro);
            if (opzioni.Count == 0 && proposta > 0)
            {
                var p = elenco.FirstOrDefault(a => a.SubCommessaAttivita_Id == proposta);
                opzioni.Add(p != null ? Opzione(p, null, null) : new TimbraturaOpzioneModel { IdAz_SubCommessaAttivita = proposta });
            }
            return (opzioni, Math.Max(0, opzioni.FindIndex(o => o.IdAz_SubCommessaAttivita == proposta)));
        }

        private static TimbraturaOpzioneModel Opzione(Az_SubCommessaAttivita_4FullListModel a, int? idAz_SediReparto, string? reparto) => new()
        {
            IdAz_SediReparto = idAz_SediReparto,
            Reparto = reparto,
            IdAz_SubCommessaAttivita = a.SubCommessaAttivita_Id,
            Attivita = a.SubCommessaAttivita_Par_Attivita_Descrizione,
            Commessa = string.Join(" · ", new[] { a.Cliente_Default ? null : a.Cliente_Descrizione, a.Commessa_Decrizione, a.SubCommessa_Decrizione }
                                         .Where(x => !string.IsNullOrWhiteSpace(x)).Distinct())
        };

        // scelta del dipendente: deve essere una delle opzioni; senza scelta (0) quella di default
        private static TimbraturaOpzioneModel Scelta(List<TimbraturaOpzioneModel> opzioni, int indiceDefault, int idAz_SubCommessaAttivita, int? idAz_SediReparto)
        {
            if (opzioni.Count == 0)
                throw new UserMessageException(AttendanceTrackingMessages.Get("ActivityNotAllowed"));
            if (idAz_SubCommessaAttivita <= 0)
                return opzioni[Math.Clamp(indiceDefault, 0, opzioni.Count - 1)];
            return opzioni.FirstOrDefault(o => o.IdAz_SubCommessaAttivita == idAz_SubCommessaAttivita && o.IdAz_SediReparto == idAz_SediReparto)
                   ?? throw new UserMessageException(AttendanceTrackingMessages.Get("ActivityNotAllowed"));
        }

        // salva la timbratura (stesse regole dell'inserimento dell'HR) e come e' nata; ricalcola il giorno
        private async Task<Dip_GG_TimbraturaInfoModel> Registra(Dip_RapportoLavoro rapporto, int idAttivita, Esito esito, OrigineTimbratura origine, string? operatore)
        {
            var fuori = _gestionePresenzeUserUtility.VerificaGiorniNelRapporto(rapporto.Id, esito.Ora.Date, esito.Ora.Date);
            if (fuori != null)
                throw new UserMessageException(fuori);

            var req = new GenericRequest<Dip_GG_TimbraturaPutInModel>();
            req.Data.IdDip_RapportoLavoro = rapporto.Id;
            req.Data.ExcludeRicalc = false;
            req.Data.Dip_GG_Timbratura = new Dip_GG_TimbraturaModel
            {
                Id = 0,
                IdDip_RapportoLavoro = rapporto.Id,
                Timbratura = esito.Ora,
                TimbraturaOriginale = esito.Ora,
                TimbraturaArrotondata = esito.Ora,
                GiornoCompetenza = esito.Ora.Date,
                TimbraturaTipo = TipoTimbratura.SenzaVerso,
                RichiestaStato = StatoRichiesta.Diretta,
                IdAz_SubCommessaAttivita = idAttivita
            };
            var res = await _dip_GG_TimbraturaService.Dip_GG_TimbraturaPut(req, true);
            var timbratura = res.Data?.Dip_GG_Timbratura;
            if (!res.Success || timbratura == null || timbratura.Id <= 0)
                throw new UserMessageException(res.Data?.Messages.FirstOrDefault()?.Text ?? Msg("TimbNonRegistrata"));

            var info = new Dip_GG_TimbraturaInfo
            {
                IdDip_GG_Timbratura = timbratura.Id,
                IdDip_RapportoLavoro = rapporto.Id,
                IdAz_Sedi = esito.IdAz_Sedi,
                IdAz_SediReparto = esito.IdAz_SediReparto,
                Origine = origine,
                Differita = esito.Differita,
                DataDispositivo = esito.DataDispositivo,
                DataRicezione = DateTime.Now,
                Latitudine = esito.Latitudine,
                Longitudine = esito.Longitudine,
                PrecisioneMetri = esito.Precisione,
                DistanzaMetri = esito.Distanza,
                EsitoGeofence = esito.Geofence,
                QrSlot = esito.QrSlot,
                IdAspNetUsers_Operatore = operatore,
                IdDispositivo = esito.IdDispositivo,
                Anomalia = esito.Anomalia
            };
            try
            {
                info = await _dip_GG_TimbraturaInfoRepository.CreateAsync(info);
            }
            catch (DbUpdateException)
            {
                // stesso QR o stesso id del dispositivo usato in contemporanea: la timbratura appena creata si toglie
                var t = await _dip_GG_TimbraturaRepository.FindByIdAsync(timbratura.Id);
                if (t != null)
                    await _dip_GG_TimbraturaRepository.DeleteAsync(t);
                if (esito.IdDispositivo != null)
                {
                    var esistente = _dip_GG_TimbraturaInfoRepository.FindAll(i => i.IdDip_RapportoLavoro == rapporto.Id && i.IdDispositivo == esito.IdDispositivo).FirstOrDefault();
                    if (esistente != null)
                    {
                        esito.Duplicato = true;
                        var oraEsistente = _dip_GG_TimbraturaRepository.FindAll(x => x.Id == esistente.IdDip_GG_Timbratura).Select(x => x.Timbratura).FirstOrDefault();
                        return ModelloInfo(esistente, oraEsistente);
                    }
                }
                throw new UserMessageException(Msg("TimbQrGiaUsato"));
            }
            return ModelloInfo(info, timbratura.Timbratura);
        }

        private Dip_GG_TimbraturaInfoModel ModelloInfo(Dip_GG_TimbraturaInfo i, DateTime ora) => new()
        {
            IdDip_GG_Timbratura = i.IdDip_GG_Timbratura,
            Timbratura = ora,
            IdAz_Sedi = i.IdAz_Sedi,
            Sede = i.IdAz_Sedi != null ? _az_SediRepository.FindAll(s => s.Id == i.IdAz_Sedi).Select(s => s.Descrizione).FirstOrDefault() : null,
            IdAz_SediReparto = i.IdAz_SediReparto,
            Reparto = i.IdAz_SediReparto != null ? _az_SediRepartoRepository.FindAll(r => r.Id == i.IdAz_SediReparto).Select(r => r.Descrizione).FirstOrDefault() : null,
            Origine = i.Origine,
            Differita = i.Differita,
            DataDispositivo = i.DataDispositivo,
            DataRicezione = i.DataRicezione,
            DistanzaMetri = i.DistanzaMetri,
            EsitoGeofence = i.EsitoGeofence,
            Operatore = i.IdAspNetUsers_Operatore
        };

        // ── kiosk ─────────────────────────────────────────────────────────

        public virtual async Task<GenericResult<TimbraturaEvoluta_KioskRegistraOutModel>> KioskRegistra(GenericRequest<TimbraturaEvoluta_KioskRegistraInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await VerificaAdmin();
                int idAzienda = await _turniUtility.IdAziendaAsync(CurrentCompany);
                var sede = SedeAzienda(model.Data.IdAz_Sedi, idAzienda);
                var c = _az_SediTimbraturaRepository.FindAll(x => x.IdAz_Sedi == sede.Id).FirstOrDefault();
                if (c == null || !c.KioskAttivo)
                    throw new UserMessageException(Msg("TimbKioskNonAttivo"));
                c.KioskToken = NuovoSegreto();
                await _az_SediTimbraturaRepository.UpdateAsync(c);
                return new TimbraturaEvoluta_KioskRegistraOutModel { KioskToken = c.KioskToken };
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<TimbraturaEvoluta_KioskAnnullaOutModel>> KioskAnnulla(GenericRequest<TimbraturaEvoluta_KioskAnnullaInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await VerificaAdmin(powerAdmin: true);
                int idAzienda = await _turniUtility.IdAziendaAsync(CurrentCompany);
                var sede = SedeAzienda(model.Data.IdAz_Sedi, idAzienda);
                var c = _az_SediTimbraturaRepository.FindAll(x => x.IdAz_Sedi == sede.Id).FirstOrDefault();
                if (c != null && !string.IsNullOrEmpty(c.KioskToken))
                {
                    c.KioskToken = null;
                    await _az_SediTimbraturaRepository.UpdateAsync(c);
                }
                return new TimbraturaEvoluta_KioskAnnullaOutModel { KioskRegistrato = false };
            }, isSubProcess);
        }

        private string PinHash(int idAzienda, string pin)
        {
            var chiave = _configuration["Timbratura:PinKey"];
            if (string.IsNullOrEmpty(chiave))
                chiave = _jwtParameter.Key;
            using var hmac = new HMACSHA256(SHA256.HashData(Encoding.UTF8.GetBytes("nvx-pin|" + chiave)));
            return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{idAzienda}:{pin}")));
        }

        // kiosk registrato sulla sede (token): amministratore dell'azienda collegato (con la sessione o con la credenziale del dispositivo) e token della sede
        private async Task<(int IdAzienda, Az_Sedi Sede, Az_SediTimbratura Config)> KioskSedeAsync(int idAz_Sedi, string? kioskToken)
        {
            // il dispositivo e' collegato con un amministratore dell'azienda: e' il permesso di timbrare per altri
            await VerificaAdmin();
            int idAzienda = await _turniUtility.IdAziendaAsync(CurrentCompany);
            var sede = SedeAzienda(idAz_Sedi, idAzienda);
            var c = _az_SediTimbraturaRepository.FindAll(x => x.IdAz_Sedi == sede.Id).FirstOrDefault();
            if (c == null || !c.KioskAttivo || string.IsNullOrEmpty(c.KioskToken))
                throw new UserMessageException(Msg("TimbKioskNonAttivo"));
            if (string.IsNullOrEmpty(kioskToken) ||
                !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(c.KioskToken), Encoding.UTF8.GetBytes(kioskToken)))
                throw new UserMessageException(Msg("TimbKioskNonRegistrato"));
            return (idAzienda, sede, c);
        }

        // dipendente dell'azienda dal PIN o dal badge (null se non riconosciuto; mai PIN o badge nei log)
        private Dip_Anagrafica? CercaDipendenteKiosk(int idAzienda, string? pin, string? badge)
        {
            Dip_TimbraturaPin? cred = null;
            if (!string.IsNullOrWhiteSpace(badge))
            {
                var badgeTrim = badge.Trim();
                cred = _dip_TimbraturaPinRepository.FindAll(p => p.IdAz_Anagrafica == idAzienda && p.Badge == badgeTrim).FirstOrDefault();
            }
            else if (!string.IsNullOrWhiteSpace(pin))
            {
                var hash = PinHash(idAzienda, pin.Trim());
                cred = _dip_TimbraturaPinRepository.FindAll(p => p.IdAz_Anagrafica == idAzienda && p.PinHash == hash).FirstOrDefault();
            }
            var anagrafica = cred != null ? _dip_AnagraficaRepository.FindAll(a => a.Id == cred.IdDip_Anagrafica && a.IdAz_Anagrafica == idAzienda).FirstOrDefault() : null;
            return anagrafica?.IdAspNetUsers == null ? null : anagrafica;
        }

        // dispositivo kiosk della sede (token) e dipendente dell'azienda dal PIN o dal badge, con il limite dei tentativi per dispositivo
        private async Task<(Az_Sedi Sede, Dip_Anagrafica Anagrafica, Dip_RapportoLavoro Rapporto)> KioskDipendenteAsync(TimbraturaEvoluta_KioskIdentificaInModel m)
        {
            var (idAzienda, sede, c) = await KioskSedeAsync(m.IdAz_Sedi, m.KioskToken);

            // limite dei tentativi per dispositivo
            var chiave = $"{idAzienda}:{sede.Id}:{c.KioskToken}";
            var adesso = DateTime.Now;
            var stato = _tentativiKiosk.GetOrAdd(chiave, _ => (0, adesso, DateTime.MinValue));
            if (stato.BloccatoFino > adesso)
                throw new UserMessageException(Msg("TimbKioskBloccato"));

            var anagrafica = CercaDipendenteKiosk(idAzienda, m.Pin, m.Badge);
            if (anagrafica == null)
            {
                var errori = adesso - stato.Inizio > TimeSpan.FromMinutes(1) ? 1 : stato.Errori + 1;
                var inizio = errori == 1 ? adesso : stato.Inizio;
                _tentativiKiosk[chiave] = (errori, inizio, errori >= MaxErroriKiosk ? adesso.AddMinutes(1) : DateTime.MinValue);
                throw new UserMessageException(Msg("TimbKioskCredenzialiErrate"));
            }
            // il contatore non si azzera con un PIN giusto (si 'ripulirebbe' con un PIN valido dopo errori a caso): scade con la finestra

            var dip = await _gestionePresenzeUserUtility.Get_DipAna_DipRapp(anagrafica.IdAspNetUsers!, false);
            if (dip?.dip_RapportoLavoro == null)
                throw new UserMessageException(Msg("EmploymentNotFound"));
            return (sede, anagrafica, dip.dip_RapportoLavoro);
        }

        // primo passo del kiosk: chi e' il dipendente e quali reparto-attivita' puo' scegliere nella sede del kiosk
        public virtual async Task<GenericResult<TimbraturaEvoluta_KioskIdentificaOutModel>> KioskIdentifica(GenericRequest<TimbraturaEvoluta_KioskIdentificaInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var (sede, anagrafica, rapporto) = await KioskDipendenteAsync(model.Data);
                var (opzioni, indiceDefault) = await OpzioniAsync(anagrafica, rapporto.Id, sede.Id);
                return new TimbraturaEvoluta_KioskIdentificaOutModel
                {
                    Nominativo = TurniUtility.Nominativo(anagrafica),
                    Opzioni = opzioni,
                    IndiceDefault = indiceDefault
                };
            }, isSubProcess);
        }

        // secondo passo (o unico, con una sola opzione): identificazione ripetuta e timbratura sul reparto-attivita' scelto
        public virtual async Task<GenericResult<TimbraturaEvoluta_KioskStampOutModel>> KioskStamp(GenericRequest<TimbraturaEvoluta_KioskStampInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var (sede, anagrafica, rapporto) = await KioskDipendenteAsync(model.Data);
                // anti-doppione (solo con l'id del dispositivo): id gia' ricevuto = timbratura gia' registrata, non se ne crea un'altra
                var idDispositivo = IdDispositivoValido(model.Data.IdDispositivo);
                if (idDispositivo != null && GiaRicevuta(rapporto.Id, idDispositivo) is { } giaRicevuta)
                {
                    var gia = new TimbraturaEvoluta_KioskStampOutModel { Nominativo = TurniUtility.Nominativo(anagrafica), Ora = giaRicevuta.Info!.Timbratura, Info = giaRicevuta.Info };
                    gia.Messages.Add(new Message(Msg("TimbOfflineGiaRicevuta"), MessageType.Information));
                    return gia;
                }
                var (opzioni, indiceDefault) = await OpzioniAsync(anagrafica, rapporto.Id, sede.Id);
                var scelta = Scelta(opzioni, indiceDefault, model.Data.IdAz_SubCommessaAttivita, model.Data.IdAz_SediReparto);

                var adesso = DateTime.Now;
                var esito = new Esito
                {
                    Ora = new DateTime(adesso.Year, adesso.Month, adesso.Day, adesso.Hour, adesso.Minute, 0),
                    IdAz_Sedi = sede.Id,
                    IdAz_SediReparto = scelta.IdAz_SediReparto,
                    IdDispositivo = idDispositivo
                };
                var retVal = new TimbraturaEvoluta_KioskStampOutModel
                {
                    Nominativo = TurniUtility.Nominativo(anagrafica),
                    Ora = esito.Ora,
                    Info = await Registra(rapporto, scelta.IdAz_SubCommessaAttivita, esito, OrigineTimbratura.Kiosk, CurrentUserId)
                };
                // stesso id usato in contemporanea: Registra ha tolto la timbratura appena creata e restituito quella esistente
                if (esito.Duplicato)
                {
                    retVal.Ora = retVal.Info.Timbratura;
                    retVal.Messages.Add(new Message(Msg("TimbOfflineGiaRicevuta"), MessageType.Information));
                }
                return retVal;
            }, isSubProcess);
        }

        /*
         Kiosk senza rete, variante B "fiducia differita" (ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md §3.7).
         Il kiosk, senza rete, accetta PIN o badge senza verificarli e mette in coda la timbratura (ora del dispositivo, sede, id univoco,
         attivita'). Al ritorno della rete la coda arriva qui, con la credenziale offline dell'amministratore con cui il kiosk e' collegato
         (rotta [OfflineDeviceOnly], senza sessione) e con il token del kiosk della sede: senza il token (annullato con KioskAnnulla, o di un'altra
         sede) la richiesta e' rifiutata, quindi la credenziale vale per le sole timbrature del kiosk registrato.
         Il server verifica PIN o badge adesso e applica gli stessi controlli della timbratura del kiosk (sede, limite delle differite, ora non nel
         futuro, rapporto di lavoro, mese chiuso dalla timbratura; attivita' non valida = default + anomalia).
         PIN o badge non riconosciuti: timbratura scartata e avviso all'HR (notifica agli amministratori, mai con il PIN o il badge), con un limite
         per kiosk; oltre il limite la timbratura resta in coda e si riprova.
        */
        public virtual async Task<GenericResult<TimbraturaEvoluta_KioskOfflineStampOutModel>> KioskOfflineStamp(GenericRequest<TimbraturaEvoluta_KioskOfflineStampInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                // errore di regola (kiosk annullato, limite delle differite, mese chiuso, ora nel futuro...): scarto definitivo con il motivo.
                // Ogni altro errore (database, timeout...) resta tecnico e la coda riprova. Il solo errore di regola NON definitivo e' l'assenza di
                // permesso dell'utente della credenziale.
                try { return await KioskOfflineStampCoreAsync(model.Data); }
                catch (UserMessageException ex) when (ex.Message != Msg("TimbNonAutorizzato"))
                {
                    var scartata = new TimbraturaEvoluta_KioskOfflineStampOutModel { Esito = KioskOfflineEsito.Scartata };
                    scartata.Messages.Add(new Message(ex.Message, MessageType.Warning));
                    return scartata;
                }
            }, isSubProcess);
        }

        private async Task<TimbraturaEvoluta_KioskOfflineStampOutModel> KioskOfflineStampCoreAsync(TimbraturaEvoluta_KioskOfflineStampInModel m)
        {
            {
                var (idAzienda, sede, config) = await KioskSedeAsync(m.IdAz_Sedi, m.KioskToken);
                var retVal = new TimbraturaEvoluta_KioskOfflineStampOutModel();

                var idDispositivo = IdDispositivoValido(m.IdDispositivo) ?? throw new UserMessageException(Msg("TimbIdDispositivoNonValido"));
                if (!DateTime.TryParse(m.DataDispositivo, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var oraDispositivo))
                    throw new UserMessageException(Msg("TimbDataDispositivoNonValida"));

                // un solo kiosk registrato per sede: sede + token lo identificano (una nuova registrazione riparte da zero)
                // anti-doppione PRIMA del riconoscimento (il PIN potrebbe essere cambiato dal primo invio): id gia' ricevuto da questo kiosk (sede), nessuna altra timbratura
                var giaInfo = _dip_GG_TimbraturaInfoRepository.FindAll(i => i.IdAz_Sedi == sede.Id && i.IdDispositivo == idDispositivo && i.Origine == OrigineTimbratura.Kiosk).FirstOrDefault();
                if (giaInfo != null)
                {
                    var oraGia = _dip_GG_TimbraturaRepository.FindAll(t => t.Id == giaInfo.IdDip_GG_Timbratura).Select(t => t.Timbratura).FirstOrDefault();
                    retVal.Esito = KioskOfflineEsito.Duplicato;
                    retVal.Info = ModelloInfo(giaInfo, oraGia);
                    retVal.Messages.Add(new Message(Msg("TimbOfflineGiaRicevuta"), MessageType.Information));
                    return retVal;
                }

                var chiave = $"{idAzienda}:{sede.Id}:{config.KioskToken}";
                var adesso = DateTime.Now;
                var stato = _tentativiKioskOffline.GetOrAdd(chiave, _ => (0, adesso, DateTime.MinValue));
                if (stato.BloccatoFino > adesso)
                {
                    retVal.Esito = KioskOfflineEsito.Riprova;
                    retVal.Messages.Add(new Message(Msg("TimbKioskOfflineBloccato"), MessageType.Warning));
                    return retVal;
                }

                var anagrafica = CercaDipendenteKiosk(idAzienda, m.Pin, m.Badge);
                if (anagrafica == null)
                {
                    var errori = adesso - stato.Inizio > FinestraKioskOffline ? 1 : stato.Errori + 1;
                    var inizio = errori == 1 ? adesso : stato.Inizio;
                    _tentativiKioskOffline[chiave] = (errori, inizio, errori >= MaxNonRiconosciutiKioskOffline ? adesso.AddMinutes(10) : DateTime.MinValue);
                    await AvvisaKioskNonRiconosciuti(chiave, sede, oraDispositivo, 1);
                    retVal.Esito = KioskOfflineEsito.NonRiconosciuto;
                    retVal.Messages.Add(new Message(Msg("TimbKioskOfflineNonRiconosciuto"), MessageType.Warning));
                    return retVal;
                }
                // il contatore non si azzera con un PIN giusto: scade con la finestra
                await AvvisaKioskNonRiconosciuti(chiave, sede, oraDispositivo, 0);

                var dip = await _gestionePresenzeUserUtility.Get_DipAna_DipRapp(anagrafica.IdAspNetUsers!, false);
                if (dip?.dip_RapportoLavoro == null)
                    throw new UserMessageException(Msg("EmploymentNotFound"));
                var rapporto = dip.dip_RapportoLavoro;

                // anti-doppione: id gia' ricevuto, nessun'altra timbratura
                if (GiaRicevuta(rapporto.Id, idDispositivo) is { } giaRicevuta)
                {
                    retVal.Esito = KioskOfflineEsito.Duplicato;
                    retVal.Info = giaRicevuta.Info;
                    retVal.Messages.Add(new Message(Msg("TimbOfflineGiaRicevuta"), MessageType.Information));
                    return retVal;
                }

                // ora del dispositivo: entro il limite della sede e non nel futuro
                int maxOre = config.DifferitaMaxOre;
                if (maxOre <= 0)
                    throw new UserMessageException(Msg("TimbDifferitaNonAccettata"));
                if (oraDispositivo > adesso.AddMinutes(5))
                    throw new UserMessageException(Msg("TimbDifferitaFutura"));
                if (adesso - oraDispositivo > TimeSpan.FromHours(maxOre))
                    throw new UserMessageException(Msg("TimbDifferitaOltreLimite", maxOre));

                var esito = new Esito
                {
                    Ora = new DateTime(oraDispositivo.Year, oraDispositivo.Month, oraDispositivo.Day, oraDispositivo.Hour, oraDispositivo.Minute, 0),
                    IdAz_Sedi = sede.Id,
                    Differita = true,
                    DataDispositivo = oraDispositivo,
                    IdDispositivo = idDispositivo
                };

                // reparto - attivita' tra quelle della sede compatibili col dipendente; scelta non piu' valida: default + anomalia (come le altre differite)
                var (opzioni, indiceDefault) = await OpzioniAsync(anagrafica, rapporto.Id, sede.Id);
                TimbraturaOpzioneModel scelta;
                if (opzioni.Count > 0 && m.IdAz_SubCommessaAttivita > 0
                    && !opzioni.Any(o => o.IdAz_SubCommessaAttivita == m.IdAz_SubCommessaAttivita && o.IdAz_SediReparto == m.IdAz_SediReparto))
                {
                    scelta = opzioni[Math.Clamp(indiceDefault, 0, opzioni.Count - 1)];
                    esito.Anomalia = AnomaliaTimbraturaOffline.AttivitaNonValida;
                }
                else
                    scelta = Scelta(opzioni, indiceDefault, m.IdAz_SubCommessaAttivita, m.IdAz_SediReparto);
                esito.IdAz_SediReparto = scelta.IdAz_SediReparto;

                // mese chiuso, giorni nel rapporto, ricalcolo del giorno: come ogni timbratura (Registra)
                retVal.Info = await Registra(rapporto, scelta.IdAz_SubCommessaAttivita, esito, OrigineTimbratura.Kiosk, CurrentUserId);
                if (esito.Duplicato)
                {
                    retVal.Esito = KioskOfflineEsito.Duplicato;
                    retVal.Messages.Add(new Message(Msg("TimbOfflineGiaRicevuta"), MessageType.Information));
                }
                else if (esito.Anomalia != AnomaliaTimbraturaOffline.Nessuna)
                    retVal.Messages.Add(new Message(Msg("TimbOfflineAnomalia_" + esito.Anomalia), MessageType.Warning));
                return retVal;
            }
        }

        // avviso agli amministratori dell'azienda: al massimo uno ogni 5 minuti per kiosk; senza PIN ne' badge
        // i non riconosciuti nel periodo si sommano e l'avviso li riporta tutti (anche quelli arrivati durante la pausa); aggiungi = 0 solo per spedire
        // quelli in attesa quando passa la pausa (ogni invio del kiosk lo richiama)
        private async Task AvvisaKioskNonRiconosciuti(string chiave, Az_Sedi sede, DateTime oraDispositivo, int aggiungi)
        {
            var adesso = DateTime.Now;
            var stato = _avvisiKioskOffline.AddOrUpdate(chiave, (DateTime.MinValue, aggiungi, oraDispositivo),
                                                        (_, s) => (s.Ultimo, s.InAttesa + aggiungi, aggiungi > 0 ? oraDispositivo : s.UltimaOra));
            if (stato.InAttesa == 0 || adesso - stato.Ultimo < TimeSpan.FromMinutes(5))
                return;
            _avvisiKioskOffline[chiave] = (adesso, 0, stato.UltimaOra);
            try
            {
                int.TryParse(CurrentCompany, out var idCompany);
                var admins = await _companyRecipients.AdminsAsync(idCompany);
                if (admins.Count == 0)
                    return;
                await _notificationSender.SendAsync(new NotificationMessage
                {
                    UserIds = admins,
                    IdCompany = idCompany,
                    Titolo = Msg("TimbKioskOfflineNotificaTitolo"),
                    Messaggio = Msg("TimbKioskOfflineNotificaTesto", sede.Descrizione, stato.InAttesa, stato.UltimaOra.ToString("dd/MM/yyyy HH:mm", CultureInfo.CurrentCulture)),
                    Url = "/timbraturapin"
                });
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Kiosk senza rete: avviso non inviato");
            }
        }

        // elenco reparto - attivita' della sede da salvare sul kiosk quando c'e' la rete (nessun dato dei dipendenti): serve a scegliere senza rete;
        // il server all'invio lo confronta con le opzioni del dipendente riconosciuto
        public virtual async Task<GenericResult<TimbraturaEvoluta_KioskOpzioniSedeOutModel>> KioskOpzioniSede(GenericRequest<TimbraturaEvoluta_KioskOpzioniSedeInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                var (_, sede, _) = await KioskSedeAsync(model.Data.IdAz_Sedi, model.Data.KioskToken);
                var retVal = new TimbraturaEvoluta_KioskOpzioniSedeOutModel { ValiditaGiorni = ValiditaCopiaOfflineGiorni };

                var elenco = (await _az_SubCommessaAttivitaService.GetAll_4FullList(new GenericRequest<Az_SubCommessaAttivita_GetAll_4FullList_InModel>(), true)).Data?.Az_SubCommessaAttivita
                             ?? new List<Az_SubCommessaAttivita_4FullListModel>();
                var reparti = _az_SediRepartoRepository.FindAll(r => r.IdAz_Sedi == sede.Id).OrderBy(r => r.Descrizione).ToList();
                var idReparti = reparti.Select(r => r.Id).ToList();
                var svolte = _az_SediRepartoAttivitaRepository.FindAll(x => idReparti.Contains(x.IdAz_SediReparto)).ToList();

                var opzioni = new List<TimbraturaOpzioneModel>();
                foreach (var reparto in reparti)
                {
                    var attivitaReparto = svolte.Where(x => x.IdAz_SediReparto == reparto.Id).Select(x => x.IdPar_Attivita).ToList();
                    opzioni.AddRange(elenco.Where(a => attivitaReparto.Count == 0 || attivitaReparto.Contains(a.SubCommessaAttivita_IdPar_Attivita))
                                           .Select(a => Opzione(a, reparto.Id, reparto.Descrizione)));
                }
                // elenco troppo lungo o con una sola voce: senza scelta, si usera' l'attivita' di default del dipendente
                if (opzioni.Count > 1 && opzioni.Count <= MaxOpzioniKioskOffline)
                    retVal.Opzioni = opzioni;
                return retVal;
            }, isSubProcess);
        }

        // ── terminali (postazione QR e kiosk) ─────────────────────────────

        /*
         Uscita dalla modalita' terminale: la pagina a schermo intero si lascia solo con la password di un CompanyPowerAdmin
         dell'azienda (uno qualsiasi tra gli utenti collegati e non disabilitati). Dopo 5 errori in un minuto lo sblocco
         resta bloccato per un minuto (per utente collegato al dispositivo).
        */
        public virtual async Task<GenericResult<TimbraturaEvoluta_TerminaleSbloccaOutModel>> TerminaleSblocca(GenericRequest<TimbraturaEvoluta_TerminaleSbloccaInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await VerificaAdmin();
                if (!int.TryParse(CurrentCompany, out var idCompany) || idCompany <= 0)
                    throw new UserMessageException(Msg("TimbNonAutorizzato"));

                var chiave = $"{idCompany}:{CurrentUserId}";
                var adesso = DateTime.Now;
                var stato = _tentativiSblocco.GetOrAdd(chiave, _ => (0, adesso, DateTime.MinValue));
                if (stato.BloccatoFino > adesso)
                    throw new UserMessageException(Msg("TimbKioskBloccato"));

                var password = model.Data.Password ?? string.Empty;
                bool ok = false;
                if (password.Length > 0)
                {
                    var idUtenti = await _userCompanyRepository.FindAll(x => x.IdCompany == idCompany && !x.Disabled)
                                                               .Select(x => x.IdAspNetUsers).Distinct().ToListAsync();
                    foreach (var idUtente in idUtenti)
                    {
                        var utente = await _userManager.FindByIdAsync(idUtente);
                        if (utente == null || !await _userManager.IsInRoleAsync(utente, "CompanyPowerAdmin"))
                            continue;
                        if (await _userManager.CheckPasswordAsync(utente, password))
                        {
                            ok = true;
                            break;
                        }
                    }
                }

                if (!ok)
                {
                    var errori = adesso - stato.Inizio > TimeSpan.FromMinutes(1) ? 1 : stato.Errori + 1;
                    var inizio = errori == 1 ? adesso : stato.Inizio;
                    _tentativiSblocco[chiave] = (errori, inizio, errori >= MaxErroriKiosk ? adesso.AddMinutes(1) : DateTime.MinValue);
                    throw new UserMessageException(Msg("TimbTerminalePasswordErrata"));
                }
                _tentativiSblocco.TryRemove(chiave, out _);
                return new TimbraturaEvoluta_TerminaleSbloccaOutModel { Sbloccato = true };
            }, isSubProcess);
        }

        // ── PIN e badge ───────────────────────────────────────────────────

        public virtual async Task<GenericResult<TimbraturaEvoluta_PinGetAllOutModel>> PinGetAll(GenericRequest<TimbraturaEvoluta_PinGetAllInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await VerificaAdmin();
                int idAzienda = await _turniUtility.IdAziendaAsync(CurrentCompany);
                var anagrafiche = _dip_AnagraficaRepository.FindAll(a => a.IdAz_Anagrafica == idAzienda && a.IdAspNetUsers != null).ToList();
                var cred = _dip_TimbraturaPinRepository.FindAll(p => p.IdAz_Anagrafica == idAzienda).ToList();
                return new TimbraturaEvoluta_PinGetAllOutModel
                {
                    Dipendenti = anagrafiche.Select(a =>
                    {
                        var c = cred.FirstOrDefault(x => x.IdDip_Anagrafica == a.Id);
                        return new Dip_TimbraturaPinModel { IdAspNetUsers = a.IdAspNetUsers!, Nominativo = TurniUtility.Nominativo(a), PinImpostato = c?.PinHash != null, Badge = c?.Badge };
                    }).OrderBy(x => x.Nominativo).ToList()
                };
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<TimbraturaEvoluta_PinPutOutModel>> PinPut(GenericRequest<TimbraturaEvoluta_PinPutInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                int idAzienda = await _turniUtility.IdAziendaAsync(CurrentCompany);
                var m = model.Data;
                // PIN e badge li assegna solo l'HR: con il controllo di unicita' un dipendente che sceglie il proprio PIN
                // scoprirebbe quelli dei colleghi (e potrebbe timbrare per loro al kiosk)
                await VerificaAdmin();
                bool perAltri = !string.IsNullOrEmpty(m.IdAspNetUsers) && m.IdAspNetUsers != CurrentUserId;

                var idUtente = perAltri ? m.IdAspNetUsers! : CurrentUserId;
                var anagrafica = _dip_AnagraficaRepository.FindAll(a => a.IdAz_Anagrafica == idAzienda && a.IdAspNetUsers == idUtente).FirstOrDefault()
                                 ?? throw new UserMessageException(Msg("EmployeeRecordNotFound"));
                var cred = _dip_TimbraturaPinRepository.FindAll(p => p.IdDip_Anagrafica == anagrafica.Id).FirstOrDefault()
                           ?? new Dip_TimbraturaPin { IdDip_Anagrafica = anagrafica.Id, IdAz_Anagrafica = idAzienda };

                if (m.Pin != null)
                {
                    var pin = m.Pin.Trim();
                    if (pin.Length == 0)
                        cred.PinHash = null;
                    else
                    {
                        if (pin.Length < 4 || pin.Length > 8 || !pin.All(char.IsDigit))
                            throw new UserMessageException(Msg("TimbPinNonValido"));
                        var hash = PinHash(idAzienda, pin);
                        if (_dip_TimbraturaPinRepository.FindAll(p => p.IdAz_Anagrafica == idAzienda && p.PinHash == hash && p.Id != cred.Id).Any())
                            throw new UserMessageException(Msg("TimbPinGiaUsato"));
                        cred.PinHash = hash;
                    }
                }
                if (m.Badge != null)
                {
                    var badge = m.Badge.Trim();
                    if (badge.Length > 50)
                        throw new UserMessageException(Msg("TimbBadgeNonValido"));
                    if (badge.Length > 0 && _dip_TimbraturaPinRepository.FindAll(p => p.IdAz_Anagrafica == idAzienda && p.Badge == badge && p.Id != cred.Id).Any())
                        throw new UserMessageException(Msg("TimbBadgeGiaUsato"));
                    cred.Badge = badge.Length > 0 ? badge : null;
                }
                await _dip_TimbraturaPinRepository.UpsertAsync(cred);
                return new TimbraturaEvoluta_PinPutOutModel();
            }, isSubProcess);
        }

        // ── lavoro senza rete (ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md) ──────

        /// <summary>giorni di validita' della copia dei dati sul dispositivo (D4); poi si timbra senza attivita': "da completare"</summary>
        public const int ValiditaCopiaOfflineGiorni = 7;

        // dati per timbrare senza rete dell'utente collegato: sedi (senza coordinate, D7), opzioni reparto-attivita' di ogni sede,
        // attivita' della timbratura normale, ultima timbratura. Il client li salva sul dispositivo con la data di aggiornamento.
        public virtual async Task<GenericResult<TimbraturaEvoluta_OfflineDatiOutModel>> OfflineDati(GenericRequest<TimbraturaEvoluta_OfflineDatiInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                // utente senza azienda (SuperUser, centro, studio): nessun dato delle presenze da copiare, risposta vuota senza aprire lo schema dell'azienda
                if (!int.TryParse(CurrentCompany, out var idCompany) || idCompany <= 0)
                    return new TimbraturaEvoluta_OfflineDatiOutModel { GeneratoIl = DateTime.Now, ValiditaGiorni = ValiditaCopiaOfflineGiorni, IdAspNetUsers = string.Empty };

                var retVal = new TimbraturaEvoluta_OfflineDatiOutModel { GeneratoIl = DateTime.Now, ValiditaGiorni = ValiditaCopiaOfflineGiorni, IdAspNetUsers = CurrentUserId };
                int idAzienda = await _turniUtility.IdAziendaAsync(CurrentCompany);
                var dip = await _gestionePresenzeUserUtility.Get_DipAna_DipRapp(CurrentUserId, true);
                if (dip?.dip_RapportoLavoro == null || dip.dip_Anagrafica == null)
                    throw new UserMessageException(Msg("EmploymentNotFound"));

                var sedi = _az_SediRepository.FindAll(s => s.IdAz_Anagrafica == idAzienda).OrderBy(s => s.Descrizione).ToList();
                var idSedi = sedi.Select(s => s.Id).ToList();
                var config = _az_SediTimbraturaRepository.FindAll(c => idSedi.Contains(c.IdAz_Sedi)).ToList();
                foreach (var sede in sedi)
                {
                    var modello = Modello(sede, config.FirstOrDefault(c => c.IdAz_Sedi == sede.Id));
                    // il geofence lo calcola il server all'invio: le coordinate non vanno sul dispositivo; nemmeno il segreto o lo stato del kiosk
                    modello.Latitudine = null;
                    modello.Longitudine = null;
                    modello.KioskRegistrato = false;
                    var (opzioni, indiceDefault) = await OpzioniAsync(dip.dip_Anagrafica, dip.dip_RapportoLavoro.Id, sede.Id);
                    retVal.Sedi.Add(new TimbraturaOfflineSedeModel { Sede = modello, Opzioni = opzioni, IndiceDefault = indiceDefault });
                }
                retVal.IdAz_Sedi_Proposta = SedeDelDipendente(CurrentUserId, idSedi);

                var attivita = await _az_SubCommessaAttivitaService.GetAll_4FullList_4User(new GenericRequest<Az_SubCommessaAttivita_GetAll_4FullList_4User_InModel>(), true);
                retVal.AttivitaNormali = (attivita.Data?.Az_SubCommessaAttivita ?? new List<Az_SubCommessaAttivita_4FullListModel>())
                    .Select(a => new TimbraturaOfflineAttivitaModel
                    {
                        IdAz_SubCommessaAttivita = a.SubCommessaAttivita_Id,
                        Descrizione = string.Join(" ", new[] { a.Cliente_Descrizione, a.Commessa_Decrizione, a.SubCommessa_Decrizione, a.SubCommessaAttivita_Par_Attivita_Descrizione }
                                                           .Where(x => !string.IsNullOrWhiteSpace(x)))
                    }).ToList();
                retVal.IdAttivitaProposta = attivita.Data?.IdAz_SubCommessaAttivita_Proposta ?? 0;

                var inizioOggi = DateTime.Today;
                var ultima = _dip_GG_TimbraturaRepository.FindAll(t => t.IdDip_RapportoLavoro == dip.dip_RapportoLavoro.Id && t.Timbratura >= inizioOggi)
                                                         .OrderByDescending(t => t.Timbratura).Select(t => (DateTime?)t.Timbratura).FirstOrDefault();
                retVal.UltimaTimbratura = ultima;
                return retVal;
            }, isSubProcess);
        }

        // invio di una timbratura fatta senza rete con la credenziale del dispositivo ([OfflineDeviceOnly]): sempre "offline" (ora del dispositivo,
        // differita), mai l'ora del server; gli stessi controlli di Stamp, anti-doppione sull'id del dispositivo
        public virtual async Task<GenericResult<TimbraturaEvoluta_StampOutModel>> OfflineStamp(GenericRequest<TimbraturaEvoluta_StampInModel> model, bool isSubProcess)
        {
            model.Data.Offline = true;
            if (string.IsNullOrWhiteSpace(model.Data.IdDispositivo))
                return ErrorResponse<TimbraturaEvoluta_StampOutModel>(Msg("TimbIdDispositivoNonValido"));
            return await Stamp(model, isSubProcess);
        }

        // ── informazioni delle timbrature di un giorno (cartellino) ──────

        public virtual async Task<GenericResult<TimbraturaEvoluta_Info4GiornoOutModel>> Info4Giorno(GenericRequest<TimbraturaEvoluta_Info4GiornoInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                int idAzienda = await _turniUtility.IdAziendaAsync(CurrentCompany);
                var (anagrafica, rapporto) = _turniUtility.DipendenteDelRapporto(model.Data.IdDip_RapportoLavoro);
                if (anagrafica == null || anagrafica.IdAz_Anagrafica != idAzienda ||
                    (anagrafica.IdAspNetUsers != CurrentUserId && !await _turniUtility.IsAdminAsync(CurrentUserId)))
                    throw new UserMessageException(Msg("TimbNonAutorizzato"));

                var giorno = model.Data.Data.Date;
                var timbrature = _dip_GG_TimbraturaRepository.FindAll(t => t.IdDip_RapportoLavoro == rapporto!.Id && t.GiornoCompetenza >= giorno && t.GiornoCompetenza < giorno.AddDays(1))
                                                             .Select(t => new { t.Id, t.Timbratura }).ToList();
                var ids = timbrature.Select(t => t.Id).ToList();
                var info = _dip_GG_TimbraturaInfoRepository.FindAll(i => ids.Contains(i.IdDip_GG_Timbratura)).ToList();
                return new TimbraturaEvoluta_Info4GiornoOutModel
                {
                    Info = info.Select(i => ModelloInfo(i, timbrature.First(t => t.Id == i.IdDip_GG_Timbratura).Timbratura)).OrderBy(i => i.Timbratura).ToList()
                };
            }, isSubProcess);
        }
    }

    public interface ITimbraturaEvolutaService : IServiceBase
    {
        Task<GenericResult<TimbraturaEvoluta_SediOutModel>> Sedi(GenericRequest<TimbraturaEvoluta_SediInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_ConfigGetOutModel>> ConfigGet(GenericRequest<TimbraturaEvoluta_ConfigGetInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_ConfigPutOutModel>> ConfigPut(GenericRequest<TimbraturaEvoluta_ConfigPutInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_QrCodeOutModel>> QrCode(GenericRequest<TimbraturaEvoluta_QrCodeInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_StampOutModel>> Stamp(GenericRequest<TimbraturaEvoluta_StampInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_KioskRegistraOutModel>> KioskRegistra(GenericRequest<TimbraturaEvoluta_KioskRegistraInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_KioskAnnullaOutModel>> KioskAnnulla(GenericRequest<TimbraturaEvoluta_KioskAnnullaInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_OpzioniOutModel>> Opzioni(GenericRequest<TimbraturaEvoluta_OpzioniInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_KioskIdentificaOutModel>> KioskIdentifica(GenericRequest<TimbraturaEvoluta_KioskIdentificaInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_KioskStampOutModel>> KioskStamp(GenericRequest<TimbraturaEvoluta_KioskStampInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_KioskOfflineStampOutModel>> KioskOfflineStamp(GenericRequest<TimbraturaEvoluta_KioskOfflineStampInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_KioskOpzioniSedeOutModel>> KioskOpzioniSede(GenericRequest<TimbraturaEvoluta_KioskOpzioniSedeInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_TerminaleSbloccaOutModel>> TerminaleSblocca(GenericRequest<TimbraturaEvoluta_TerminaleSbloccaInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_PinGetAllOutModel>> PinGetAll(GenericRequest<TimbraturaEvoluta_PinGetAllInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_PinPutOutModel>> PinPut(GenericRequest<TimbraturaEvoluta_PinPutInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_Info4GiornoOutModel>> Info4Giorno(GenericRequest<TimbraturaEvoluta_Info4GiornoInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_OfflineDatiOutModel>> OfflineDati(GenericRequest<TimbraturaEvoluta_OfflineDatiInModel> model, bool isSubProcess);
        Task<GenericResult<TimbraturaEvoluta_StampOutModel>> OfflineStamp(GenericRequest<TimbraturaEvoluta_StampInModel> model, bool isSubProcess);
    }

    /// <summary>Giorno di lavoro agile approvato (AT-SW): il geofence non si applica.</summary>
    public interface ILavoroAgileGiorno
    {
        bool IsGiornoLavoroAgile(int idDip_RapportoLavoro, DateTime giorno);
    }
}
