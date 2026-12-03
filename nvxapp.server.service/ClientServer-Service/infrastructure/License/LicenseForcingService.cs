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
using nvxapp.server.service.ClientServer_Service.Infrastructure.CompanyApplication;
using nvxapp.server.service.ClientServer_Service.Infrastructure.License.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.License
{
    /*
     Forzatura del piano di una licenza (ANALISI_INFRASTRUCTURE_LICENZE.md §5.4), riservata al SuperUser (controllo dal token del login, mai dal client).
     La forzatura e' una colonna dell'abbonamento (Lic_Abbonamento.ForzaturaPro): con la forzatura la licenza vale come Pro dappertutto
     (ILicenseGuard.Effettivo), anche con "Solo Free"; non cambia prezzo, pagamenti, rinnovo e scadenza e vale solo finche' l'abbonamento e' valido.
     Si puo' impostare solo su una licenza non annullata con piano inferiore al Pro.
    */
    public class LicenseForcingService : ServiceBase, ILicenseForcingService
    {
        private const int MaxNota = 300;

        private readonly ILic_AbbonamentoRepository _abbonamentoRepository;
        private readonly ICompanyRepository _companyRepository;
        private readonly IFinancialAdvisorRepository _financialAdvisorRepository;
        private readonly IApplicationActivationAuthorizer _authorizer;
        private readonly ILicenseSettingsProvider _settingsProvider;

        public LicenseForcingService(IMapper mapper,
                                     UserManager<ApplicationUser> userManager,
                                     IAspNetUsersRepository aspNetUsersRepository,
                                     IOptions<JwtParameter> jwtParameter,
                                     IHttpContextAccessor httpContextAccessor,
                                     IConfiguration configuration,
                                     ILic_AbbonamentoRepository abbonamentoRepository,
                                     ICompanyRepository companyRepository,
                                     IFinancialAdvisorRepository financialAdvisorRepository,
                                     IApplicationActivationAuthorizer authorizer,
                                     ILicenseSettingsProvider settingsProvider) : base(mapper, userManager, aspNetUsersRepository, jwtParameter, configuration, httpContextAccessor)
        {
            _abbonamentoRepository = abbonamentoRepository;
            _companyRepository = companyRepository;
            _financialAdvisorRepository = financialAdvisorRepository;
            _authorizer = authorizer;
            _settingsProvider = settingsProvider;
        }

        public virtual async Task<GenericResult<LicenseForcingGetOutModel>> LicenseForcingGet(GenericRequest<LicenseForcingGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await SoloSuperUser();
                var dati = model.Data;
                if ((dati.IdCompany == null) == (dati.IdFinancialAdvisor == null))
                    throw new UserMessageException(InfrastructureMessages.Get("LicenseForcingSubjectRequired"));

                var settings = await _settingsProvider.GetAsync();
                var retVal = new LicenseForcingGetOutModel();
                var righe = new List<(Lic_Abbonamento Riga, bool DelloStudio, string? Studio)>();

                if (dati.IdCompany != null)
                {
                    var company = await _companyRepository.FindAll(x => x.Id == dati.IdCompany)
                                                          .Select(x => new { x.Descrizione, x.IdFinancialAdvisor })
                                                          .FirstOrDefaultAsync()
                                  ?? throw new UserMessageException(InfrastructureMessages.Get("CompanyNotFound"));
                    retVal.Soggetto = company.Descrizione ?? string.Empty;
                    var proprie = await _abbonamentoRepository.FindAll(x => x.IdCompany == dati.IdCompany && x.Stato != StatoAbbonamento.Annullato).ToListAsync();
                    righe.AddRange(proprie.Select(x => (x, false, (string?)null)));

                    // licenze dello studio che coprono l'azienda: in sola lettura, la forzatura si imposta dalla pagina dello studio
                    var studio = await _financialAdvisorRepository.FindAll(x => x.Id == company.IdFinancialAdvisor).Select(x => x.Descrizione).FirstOrDefaultAsync();
                    var condivise = await _abbonamentoRepository.FindAll(x => x.IdFinancialAdvisor == company.IdFinancialAdvisor && x.DisponibileSuCompany && x.Stato != StatoAbbonamento.Annullato).ToListAsync();
                    righe.AddRange(condivise.Select(x => (x, true, studio)));
                }
                else
                {
                    var studio = await _financialAdvisorRepository.FindAll(x => x.Id == dati.IdFinancialAdvisor).Select(x => x.Descrizione).FirstOrDefaultAsync()
                                 ?? throw new UserMessageException(InfrastructureMessages.Get("CompanyMoveTargetNotFound"));
                    retVal.Soggetto = studio ?? string.Empty;
                    var proprie = await _abbonamentoRepository.FindAll(x => x.IdFinancialAdvisor == dati.IdFinancialAdvisor && x.Stato != StatoAbbonamento.Annullato).ToListAsync();
                    righe.AddRange(proprie.Select(x => (x, false, (string?)null)));
                }

                var oggi = DateTime.Today;
                retVal.Licenza = righe.OrderBy(x => x.DelloStudio).ThenBy(x => x.Riga.Ambito).ThenByDescending(x => x.Riga.DataScadenza)
                                      .Select(x => new LicenseForcingItemModel
                                      {
                                          IdAbbonamento = x.Riga.Id,
                                          Ambito = (int)x.Riga.Ambito,
                                          Livello = (int)x.Riga.Livello,
                                          DescrizionePiano = x.Riga.DescrizionePiano,
                                          Stato = (int)x.Riga.Stato,
                                          DataScadenza = x.Riga.DataScadenza,
                                          Valida = x.Riga.Stato == StatoAbbonamento.Attivo && oggi <= LicenseGuard.FineValidita(x.Riga.DataScadenza, settings.GraceGiorni),
                                          InGrace = x.Riga.Stato == StatoAbbonamento.Attivo && oggi > x.Riga.DataScadenza.Date && oggi <= LicenseGuard.FineValidita(x.Riga.DataScadenza, settings.GraceGiorni),
                                          ForzaturaPro = x.Riga.ForzaturaPro,
                                          Nota = x.Riga.ForzaturaNota,
                                          ForzaturaDal = x.Riga.ForzaturaDal,
                                          ForzaturaUtente = x.Riga.ForzaturaUtente,
                                          Forzabile = !x.DelloStudio && x.Riga.Livello < LivelloLicenza.Pro,
                                          DelloStudio = x.DelloStudio,
                                          Studio = x.Studio
                                      })
                                      .ToList();
                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<LicenseForcingPutOutModel>> LicenseForcingPut(GenericRequest<LicenseForcingPutInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                await SoloSuperUser();
                var user = await _userManager.FindByIdAsync(UserIdFirstConnection);
                var retVal = new LicenseForcingPutOutModel();

                var richieste = model.Data.Licenza.GroupBy(x => x.IdAbbonamento).Select(g => g.Last()).ToList();
                var ids = richieste.Select(x => x.IdAbbonamento).ToList();
                var righe = await _abbonamentoRepository.FindAll(x => ids.Contains(x.Id)).ToListAsync();

                foreach (var r in richieste)
                {
                    var riga = righe.FirstOrDefault(x => x.Id == r.IdAbbonamento)
                               ?? throw new UserMessageException(InfrastructureMessages.Get("LicenseForcingNotFound"));
                    var nota = string.IsNullOrWhiteSpace(r.Nota) ? null : r.Nota.Trim();
                    if (nota != null && nota.Length > MaxNota)
                        throw new UserMessageException(InfrastructureMessages.Get("LicenseForcingNoteTooLong", MaxNota));
                    if (!r.ForzaturaPro)
                        nota = null;

                    if (riga.ForzaturaPro == r.ForzaturaPro && (!r.ForzaturaPro || riga.ForzaturaNota == nota))
                        continue; // niente da cambiare

                    if (r.ForzaturaPro)
                    {
                        if (riga.Stato == StatoAbbonamento.Annullato)
                            throw new UserMessageException(InfrastructureMessages.Get("LicenseForcingCancelled"));
                        if (riga.Livello >= LivelloLicenza.Pro)
                            throw new UserMessageException(InfrastructureMessages.Get("LicenseForcingAlreadyPro"));
                    }

                    if (r.ForzaturaPro && !riga.ForzaturaPro)
                    {
                        riga.ForzaturaDal = DateTime.Now;
                        riga.ForzaturaUtente = user?.UserName;
                    }
                    else if (!r.ForzaturaPro)
                    {
                        riga.ForzaturaDal = null;
                        riga.ForzaturaUtente = null;
                    }
                    riga.ForzaturaPro = r.ForzaturaPro;
                    riga.ForzaturaNota = nota;
                    await _abbonamentoRepository.UpdateAsync(riga);
                    retVal.Modificate++;
                    Serilog.Log.Information("Forzatura Pro della licenza {Id} {Stato} da {Utente}", riga.Id, r.ForzaturaPro ? "impostata" : "tolta", user?.UserName);
                }
                return retVal;
            }, isSubProcess);
        }

        private async Task SoloSuperUser()
        {
            if (!await _authorizer.IsSuperUserAsync())
                throw new UserMessageException(InfrastructureMessages.Get("OperationReservedToSuperUser"));
        }
    }

    public interface ILicenseForcingService : IServiceBase
    {
        Task<GenericResult<LicenseForcingGetOutModel>> LicenseForcingGet(GenericRequest<LicenseForcingGetInModel> model, Boolean isSubProcess);
        Task<GenericResult<LicenseForcingPutOutModel>> LicenseForcingPut(GenericRequest<LicenseForcingPutInModel> model, Boolean isSubProcess);
    }
}
