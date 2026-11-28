using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using nvxapp.server.Base;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Entities.Tenant;
using nvxapp.server.data.Entities.Tenant.GestionePresenze;
using nvxapp.server.data.Localization;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.data.Repositories.Tenant.Common;
using nvxapp.server.data.Repositories.Tenant.GestionePresenze;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_NotaSpesaOfflineService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_RichiestaService;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_RichiestaService.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;

namespace nvxapp.server.service.ClientServer_Service.GestionePresenze.Dip_GG_NotaSpesaOfflineService
{
    /*
     Nota spese compilata senza rete (ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OFFLINE.md): arriva con la credenziale del dispositivo
     ([OfflineDeviceOnly]) e passa dallo STESSO invio delle richieste (Dip_GG_RichiestaService.Send, tipo NotaSpesa): stessi controlli
     (rapporto di lavoro, tipi di spesa dell'azienda, rimborsi km ricalcolati, allegati per tipo e dimensione), stesso ciclo di approvazione.
     Anti-doppione: l'id del dispositivo si "prenota" in Dip_GG_RichiestaOffline (indice univoco) PRIMA di creare la nota; a invio
     riuscito vi si salva la richiesta creata, se fallisce la prenotazione si toglie e l'invio si puo' ripetere.
    */
    public class Dip_GG_NotaSpesaOfflineService : ServiceBase, IDip_GG_NotaSpesaOfflineService
    {
        // prenotazione senza richiesta e senza nota rintracciabile: solo dopo tanto tempo (un invio non dura cosi') si riprende
        private static readonly TimeSpan PrenotazioneScaduta = TimeSpan.FromMinutes(30);

        private readonly IDip_GG_RichiestaService _richiestaService;
        private readonly IDip_GG_RichiestaOfflineRepository _dip_GG_RichiestaOfflineRepository;
        private readonly IDip_GG_RichiestaCommonRepository _dip_GG_RichiestaRepository;

        public Dip_GG_NotaSpesaOfflineService(IMapper mapper,
                                  UserManager<ApplicationUser> userManager,
                                  IAspNetUsersRepository aspNetUsersRepository,
                                  IOptions<JwtParameter> jwtParameter,
                                  IHttpContextAccessor httpContextAccessor,
                                  IConfiguration configuration,

                                  IDip_GG_RichiestaService richiestaService,
                                  IDip_GG_RichiestaOfflineRepository dip_GG_RichiestaOfflineRepository,
                                  IDip_GG_RichiestaCommonRepository dip_GG_RichiestaRepository) : base(mapper, userManager, aspNetUsersRepository, jwtParameter, configuration, httpContextAccessor)
        {
            _richiestaService = richiestaService;
            _dip_GG_RichiestaOfflineRepository = dip_GG_RichiestaOfflineRepository;
            _dip_GG_RichiestaRepository = dip_GG_RichiestaRepository;
        }

        private static string Msg(string key, params object?[] args) => AttendanceTrackingMessages.Get(key, args);

        // nota gia' creata per questo id del dispositivo: l'id sta nel riepilogo (Dati) della richiesta, quindi e' rintracciabile anche se
        // la prenotazione e' andata persa o la creazione e' finita in errore dopo il salvataggio. Solo richieste dell'utente.
        private int? TrovaRichiesta(string idDispositivo)
        {
            var marcatore = "\"IdDispositivo\":\"" + idDispositivo + "\"";   // l'id ha solo lettere, cifre, - e _
            var utente = CurrentUserId;
            var id = _dip_GG_RichiestaRepository.FindAll(x => x.IdAspNetUsers == utente && x.RichiestaTipo == TipoRichiesta.NotaSpesa && x.Dati.Contains(marcatore))
                                                .Select(x => (int?)x.Id).FirstOrDefault();
            return id;
        }

        public virtual async Task<GenericResult<Dip_GG_NotaSpesaOffline_InviaOutModel>> Invia(GenericRequest<Dip_GG_NotaSpesaOffline_InviaInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                // errore di regola (UserMessageException): scarto definitivo con il motivo; ogni altro errore resta tecnico (la coda riprova)
                try { return await InviaCoreAsync(model.Data); }
                catch (UserMessageException ex)
                {
                    var scartata = new Dip_GG_NotaSpesaOffline_InviaOutModel { Scartata = true };
                    scartata.Messages.Add(new Message(ex.Message, MessageType.Warning));
                    return scartata;
                }
            }, isSubProcess);
        }

        private async Task<Dip_GG_NotaSpesaOffline_InviaOutModel> InviaCoreAsync(Dip_GG_NotaSpesaOffline_InviaInModel m)
        {
            {
                var retVal = new Dip_GG_NotaSpesaOffline_InviaOutModel();

                var id = (m.IdDispositivo ?? string.Empty).Trim();
                if (id.Length == 0 || id.Length > 64 || !id.All(c => char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_'))
                    throw new UserMessageException(Msg("NotaSpesaOfflineIdNonValido"));

                Dip_GG_Richiesta_Body_NotaSpesa? nota;
                try { nota = string.IsNullOrEmpty(m.Dati) ? null : JsonConvert.DeserializeObject<Dip_GG_Richiesta_Body_NotaSpesa>(m.Dati); }
                catch { nota = null; }
                if (nota?.Spese == null || nota.Spese.Count == 0)
                    throw new UserMessageException(Msg("ExpenseReportEmpty"));

                // 1. nota gia' creata (anche se la prenotazione manca o non e' collegata): non se ne crea un'altra
                var esistente = _dip_GG_RichiestaOfflineRepository.FindAll(x => x.IdDispositivo == id).FirstOrDefault();
                if (esistente != null && esistente.IdAspNetUsers != CurrentUserId)
                    throw new UserMessageException(Msg("NotaSpesaOfflineIdNonValido"));
                var giaCreata = esistente?.IdDip_GG_Richiesta ?? TrovaRichiesta(id);
                if (giaCreata != null)
                {
                    if (esistente != null && esistente.IdDip_GG_Richiesta == null)
                    {
                        esistente.IdDip_GG_Richiesta = giaCreata;
                        await _dip_GG_RichiestaOfflineRepository.UpdateAsync(esistente);
                    }
                    retVal.Duplicato = true;
                    retVal.IdDip_GG_Richiesta = giaCreata;
                    retVal.Messages.Add(new Message(Msg("NotaSpesaOfflineGiaRicevuta"), MessageType.Information));
                    return retVal;
                }

                // 2. prenotazione senza nota: un invio e' in corso (o interrotto da poco): si riprova piu' tardi; solo oltre la scadenza si riprende
                if (esistente != null)
                {
                    if (esistente.DataRicezione > DateTime.Now - PrenotazioneScaduta)
                    {
                        retVal.InCorso = true;
                        return retVal;
                    }
                    esistente.DataRicezione = DateTime.Now;
                    await _dip_GG_RichiestaOfflineRepository.UpdateAsync(esistente);
                }

                Dip_GG_RichiestaOffline prenotazione;
                if (esistente != null)
                    prenotazione = esistente;
                else
                {
                    try
                    {
                        prenotazione = await _dip_GG_RichiestaOfflineRepository.CreateAsync(new Dip_GG_RichiestaOffline { IdDispositivo = id, IdAspNetUsers = CurrentUserId, DataRicezione = DateTime.Now });
                    }
                    catch (DbUpdateException)
                    {
                        // lo stesso id e' stato prenotato in contemporanea da un'altra chiamata
                        retVal.InCorso = true;
                        return retVal;
                    }
                }

                // la nota porta l'id del dispositivo nel riepilogo salvato: da qui e' rintracciabile qualunque cosa succeda dopo
                nota.IdDispositivo = id;
                int? idRichiesta = null;
                try
                {
                    var date = nota.Spese.Select(s => s.Data.Date).OrderBy(d => d).ToList();
                    var request = new GenericRequest<Dip_GG_Richiesta_Send_InModel> { Data = new Dip_GG_Richiesta_Send_InModel() };
                    request.Data.Dip_GG_Richiesta = new Dip_GG_RichiestaModel
                    {
                        Id = 0,
                        IdDip_RapportoLavoro = 0,
                        RichiestaStato = StatoRichiesta.Immessa,
                        RichiestaTipo = TipoRichiesta.NotaSpesa,
                        // il periodo lo ricalcola il server dalle spese
                        Data = date[0].ToString("dd/MM/yyyy"),
                        DataA = date[^1].ToString("dd/MM/yyyy"),
                        Dati = JsonConvert.SerializeObject(nota)
                    };
                    var res = await _richiestaService.Send(request, false);
                    var creata = res.Data?.Dip_GG_Richiesta.FirstOrDefault();
                    idRichiesta = creata != null && creata.Id > 0 ? creata.Id : TrovaRichiesta(id);   // anche con esito negativo la nota puo' essere stata salvata
                    if (idRichiesta == null)
                        throw new UserMessageException(res.Messages.FirstOrDefault(x => x.MsgType == MessageType.Exception)?.Text ?? Msg("NotaSpesaOfflineNonRegistrata"));

                    foreach (var avviso in res.Messages.Where(x => x.MsgType == MessageType.Warning))
                        retVal.Messages.Add(avviso);
                }
                catch
                {
                    // errore dopo il salvataggio della nota? La si cerca: se esiste la prenotazione resta (e la nota non si ripete); se non esiste si toglie
                    idRichiesta = TrovaRichiesta(id);
                    if (idRichiesta == null)
                    {
                        try { await _dip_GG_RichiestaOfflineRepository.DeleteAsync(prenotazione); } catch { /* resta: la riprende l'invio dopo la scadenza */ }
                        throw;
                    }
                }

                prenotazione.IdDip_GG_Richiesta = idRichiesta;
                try { await _dip_GG_RichiestaOfflineRepository.UpdateAsync(prenotazione); } catch { /* il collegamento si ritrova dal riepilogo della nota */ }
                retVal.IdDip_GG_Richiesta = idRichiesta;
                return retVal;
            }
        }
    }

    public interface IDip_GG_NotaSpesaOfflineService : IServiceBase
    {
        Task<GenericResult<Dip_GG_NotaSpesaOffline_InviaOutModel>> Invia(GenericRequest<Dip_GG_NotaSpesaOffline_InviaInModel> model, bool isSubProcess);
    }
}
