using nvxapp.server.data.Localization;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using nvxapp.server.Base;
using nvxapp.server.data.Entities.Public;
using nvxapp.server.data.Entities.Tenant;
using nvxapp.server.data.Repositories.Public;
using nvxapp.server.data.Repositories.Tenant.GestionePresenze;
using nvxapp.server.data.Repositories.Tenant.Common;
using nvxapp.server.service.ClientServer_Service.GestionePresenze._utility;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Az_SediAttivitaService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Az_SediRepartoAttivitaService;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Az_SediRepartoAttivitaService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Az_SediRepartoService.Models;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Az_SediRepartoUserService;
using nvxapp.server.service.ClientServer_Service.GestionePresenze.Az_SediRepartoUserService.Models;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Account;
using nvxapp.server.service.ClientServer_Service.Infrastructure.Account.Models;
using nvxapp.server.service.ClientServer_Service.ModelsBase;
using nvxapp.server.service.Interfaces;
using nvxapp.server.service.ServerModels;
using nvxapp.server.service.ClientServer_Service.Infrastructure.License;

namespace nvxapp.server.service.ClientServer_Service.GestionePresenze.Az_SediRepartoService
{

    public class Az_SediRepartoService : ServiceBase, IAz_SediRepartoService
    {

        private readonly IAz_SediRepartoUserService _az_SediRepartoUserService;
        private readonly IAccountService _accountService;
        private readonly IAz_SediRepartoAttivitaService _az_SediRepartoAttivitaService;


        private readonly IAz_SediRepartoCommonRepository _az_SediRepartoRepository;
        private readonly IGestionePresenzeUserUtility _gestionePresenzeUserUtility;
        private readonly IAspNetRolesRepository _aspNetRolesRepository;
        private readonly IAz_SediRepartoUserRepository _az_RepartoUserRepository;

        private readonly IAz_SediAttivitaRepository _az_SediAttivitaRepository;
        private readonly ILicenseGuard _licenseGuard;



        public Az_SediRepartoService(IMapper mapper,
                                  UserManager<ApplicationUser> userManager,
                                  IAspNetUsersRepository aspNetUsersRepository,
                                  IOptions<JwtParameter> jwtParameter,
                                  IHttpContextAccessor httpContextAccessor,
                                  IConfiguration configuration,

                                  IAz_SediRepartoAttivitaService az_SediRepartoAttivitaService,
                                  IAz_SediRepartoUserRepository az_RepartoUserRepository,
                                  IAz_SediAttivitaRepository az_SediAttivitaRepository,
                                  IAspNetRolesRepository aspNetRolesRepository,
                                  IAccountService accountService,
                                  IAz_SediRepartoUserService az_SediRepartoUserService,
                                  IGestionePresenzeUserUtility gestionePresenzeUserUtility,
                                  ILicenseGuard licenseGuard,
                                  IAz_SediRepartoCommonRepository az_RepartoRepository) : base(mapper, userManager, aspNetUsersRepository, jwtParameter, configuration, httpContextAccessor)
        {
            _az_SediRepartoRepository = az_RepartoRepository;
            _accountService = accountService;
            _gestionePresenzeUserUtility = gestionePresenzeUserUtility;
            _az_SediRepartoUserService = az_SediRepartoUserService;
            _aspNetRolesRepository = aspNetRolesRepository;
            _az_RepartoUserRepository = az_RepartoUserRepository;
            _az_SediAttivitaRepository = az_SediAttivitaRepository;
            _az_SediRepartoAttivitaService = az_SediRepartoAttivitaService;
            _licenseGuard = licenseGuard;
        }

        public virtual async Task<GenericResult<Az_SediReparto_GetAll_OutModel>> GetAll(GenericRequest<Az_SediReparto_GetAll_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                Az_SediReparto_GetAll_OutModel retVal = new Az_SediReparto_GetAll_OutModel();

                int IdCompany;
                int.TryParse(this.CurrentCompany, out IdCompany);

                Company_DATA_COMB_AzAna_AzSedi_AzReparto_Az_Cfg company_DATA_COMB_AzAna_AzSedi_AzReparto = await _gestionePresenzeUserUtility.Get_AzAna_AzSedi_AzReparto_Az_Cfg(IdCompany, true);

                if (company_DATA_COMB_AzAna_AzSedi_AzReparto != null && company_DATA_COMB_AzAna_AzSedi_AzReparto.az_Sedi != null)
                {
                    //var az_Rep = _az_SediRepartoRepository.FindAll(x => x.IdAz_Sedi == company_DATA_COMB_AzAna_AzSedi_AzReparto.az_Sedi.Id).ToList();
                    var az_Rep = _az_SediRepartoRepository.FindAll(x => x.Id > 0).ToList();

                    retVal.Az_SediReparto = _mapper.Map<List<Az_SediRepartoModel>>(az_Rep);
                }



                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        /// <summary>
        /// Ritorna la lista di Az_SediReparto dove l'utente figura come user
        /// </summary>
        /// <param name="model"></param>
        /// <param name="isSubProcess"></param>
        /// <returns></returns>
        public virtual async Task<GenericResult<Az_SediReparto_Get4User_OutModel>> Get4User(GenericRequest<Az_SediReparto_Get4User_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                Az_SediReparto_Get4User_OutModel retVal = new Az_SediReparto_Get4User_OutModel();

                int IdCompany;
                int.TryParse(this.CurrentCompany, out IdCompany);

                string userId = string.IsNullOrEmpty(model.Data.IdAspNetUsers) ? this.CurrentUserId : model.Data.IdAspNetUsers;

                Company_DATA_COMB_AzAna_AzSedi_AzReparto_Az_Cfg company_DATA_COMB_AzAna_AzSedi_AzReparto = await _gestionePresenzeUserUtility.Get_AzAna_AzSedi_AzReparto_Az_Cfg(IdCompany, true);

                if (company_DATA_COMB_AzAna_AzSedi_AzReparto != null && company_DATA_COMB_AzAna_AzSedi_AzReparto.az_Sedi != null)
                {
                    GenericRequest<UserRolesInModel> reqRoles = new GenericRequest<UserRolesInModel>();
                    reqRoles.Data.IdAspNetUsers = userId;//this.CurrentUserId;
                    var resUserRoles = await _accountService.UserRoles(reqRoles, true);
                    if (resUserRoles.Success && resUserRoles.Data != null)
                    {
                        var userRoles = resUserRoles.Data.Roles.Select(x => x.Name).ToList();
                        if (userRoles.Contains("User"))
                        {
                            var idAz_SediReparto = _az_RepartoUserRepository.FindAll(x => x.IdAspNetUsers == userId /*this.CurrentUserId*/ &&
                                                                                          x.UserInDepartment == true)
                                                                            .Select(x => x.IdAz_SediReparto).ToList();

                            var az_Rep = _az_SediRepartoRepository.FindAll(x => idAz_SediReparto.Contains(x.Id)).ToList();



                            retVal.Az_SediReparto = _mapper.Map<List<Az_SediRepartoModel>>(az_Rep);
                        }
                    }
                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        /// <summary>
        /// Ritorna la lista di Az_SediReparto dove l'utente ha un ruolo amministartore Admin/PowerAdmin
        /// </summary>
        /// <param name="model"></param>
        /// <param name="isSubProcess"></param>
        /// <returns></returns>
        public virtual async Task<GenericResult<Az_SediReparto_Get4Admin_OutModel>> Get4Admin(GenericRequest<Az_SediReparto_Get4Admin_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                Az_SediReparto_Get4Admin_OutModel retVal = new Az_SediReparto_Get4Admin_OutModel();

                int IdCompany;
                int.TryParse(this.CurrentCompany, out IdCompany);
                string userId = string.IsNullOrEmpty(model.Data.IdAspNetUsers) ? this.CurrentUserId : model.Data.IdAspNetUsers;

                Company_DATA_COMB_AzAna_AzSedi_AzReparto_Az_Cfg company_DATA_COMB_AzAna_AzSedi_AzReparto = await _gestionePresenzeUserUtility.Get_AzAna_AzSedi_AzReparto_Az_Cfg(IdCompany, true);

                if (company_DATA_COMB_AzAna_AzSedi_AzReparto != null && company_DATA_COMB_AzAna_AzSedi_AzReparto.az_Sedi != null)
                {
                    GenericRequest<UserRolesInModel> reqRoles = new GenericRequest<UserRolesInModel>();
                    reqRoles.Data.IdAspNetUsers = userId;//this.CurrentUserId;
                    var resUserRoles = await _accountService.UserRoles(reqRoles, true);
                    if (resUserRoles.Success && resUserRoles.Data != null)
                    {
                        var userRoles = resUserRoles.Data.Roles.Select(x => x.Name).ToList();
                        if (userRoles.Contains("CompanyPowerAdmin") || userRoles.Contains("CompanyAdmin"))
                        {
                            var idAz_SediReparto = _az_RepartoUserRepository.FindAll(x => x.IdAspNetUsers == userId /*this.CurrentUserId*/ &&
                                                                                          x.EnabledToAdmin == true)
                                                                            .Select(x => x.IdAz_SediReparto).ToList();

                            var az_Rep = _az_SediRepartoRepository.FindAll(x => idAz_SediReparto.Contains(x.Id)).ToList();



                            retVal.Az_SediReparto = _mapper.Map<List<Az_SediRepartoModel>>(az_Rep);
                        }
                    }
                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        /// <summary>
        /// Ritorna la lista di Az_SediReparto dove l'utente ha un ruolo amministatore approvatore
        /// </summary>
        /// <param name="model"></param>
        /// <param name="isSubProcess"></param>
        /// <returns></returns>
        public virtual async Task<GenericResult<Az_SediReparto_Get4AdminApproval_OutModel>> Get4AdminApproval(GenericRequest<Az_SediReparto_Get4AdminApproval_InModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                Az_SediReparto_Get4AdminApproval_OutModel retVal = new Az_SediReparto_Get4AdminApproval_OutModel();

                int IdCompany;
                int.TryParse(this.CurrentCompany, out IdCompany);

                string userId = string.IsNullOrEmpty(model.Data.IdAspNetUsers) ? this.CurrentUserId : model.Data.IdAspNetUsers;

                Company_DATA_COMB_AzAna_AzSedi_AzReparto_Az_Cfg company_DATA_COMB_AzAna_AzSedi_AzReparto = await _gestionePresenzeUserUtility.Get_AzAna_AzSedi_AzReparto_Az_Cfg(IdCompany, true);

                if (company_DATA_COMB_AzAna_AzSedi_AzReparto != null && company_DATA_COMB_AzAna_AzSedi_AzReparto.az_Sedi != null)
                {
                    GenericRequest<UserRolesInModel> reqRoles = new GenericRequest<UserRolesInModel>();
                    reqRoles.Data.IdAspNetUsers = userId;//this.CurrentUserId;
                    var resUserRoles = await _accountService.UserRoles(reqRoles, true);
                    if (resUserRoles.Success && resUserRoles.Data != null)
                    {
                        var userRoles = resUserRoles.Data.Roles.Select(x => x.Name).ToList();
                        if (userRoles.Contains("CompanyPowerAdmin") || userRoles.Contains("CompanyAdmin"))
                        {
                            var idAz_SediReparto = _az_RepartoUserRepository.FindAll(x => x.IdAspNetUsers == userId /*this.CurrentUserId*/ &&
                                                                                          x.EnabledToApproval == true &&
                                                                                          x.EnabledToAdmin == true)
                                                                            .Select(x => x.IdAz_SediReparto).ToList();

                            var az_Rep = _az_SediRepartoRepository.FindAll(x => idAz_SediReparto.Contains(x.Id)).ToList();



                            retVal.Az_SediReparto = _mapper.Map<List<Az_SediRepartoModel>>(az_Rep);
                        }
                    }
                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }


        public virtual async Task<GenericResult<Az_SediRepartoGetOutModel>> Az_SediRepartoGet(GenericRequest<Az_SediRepartoGetInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {

                Az_SediRepartoGetOutModel retVal = new Az_SediRepartoGetOutModel();

                var az_SediReparto = await _az_SediRepartoRepository.FindByIdAsync(model.Data.Id);
                if (az_SediReparto == null)
                {
                    az_SediReparto = new Az_SediReparto()
                    {
                        IdAz_Sedi = model.Data.IdAz_Sedi
                    };
                }


                retVal.Az_SediReparto = _mapper.Map<Az_SediRepartoModel>(az_SediReparto);

                var az_SediAttivita = _az_SediAttivitaRepository.FindAll(x => x.IdAz_Sedi == model.Data.IdAz_Sedi).ToList();

                retVal.Az_SediAttivita = _mapper.Map<List<Az_SediAttivitaModel>>(az_SediAttivita);

                GenericRequest<Az_SediRepartoUser_GetAll_InModel> req1 = new GenericRequest<Az_SediRepartoUser_GetAll_InModel>();
                req1.Data.IdAz_SediReparto = retVal.Az_SediReparto.Id;

                var res1 = await _az_SediRepartoUserService.GetAll(req1, true);
                if (res1.Success && res1.Data != null)
                {
                    ApplicationRole? userRole = _aspNetRolesRepository.FindAll(x => x.Code == RoleCode.User).FirstOrDefault();
                    ApplicationRole? companyAdminRole = _aspNetRolesRepository.FindAll(x => x.Code == RoleCode.CompanyAdmin).FirstOrDefault();
                    ApplicationRole? companyPowerAdminRole = _aspNetRolesRepository.FindAll(x => x.Code == RoleCode.CompanyPowerAdmin).FirstOrDefault();

                    foreach (var item in res1.Data.Az_RepartoUser)
                    {
                        var applicationUser = await _userManager.FindByIdAsync(item.IdAspNetUsers);
                        if (applicationUser != null)
                        {
                            var roles = await _userManager.GetRolesAsync(applicationUser);
                            if (roles != null)
                            {
                                //user
                                if (userRole != null && userRole.Name != null && item.UserInDepartment)
                                {
                                    if (roles.Contains(userRole.Name))
                                    {
                                        retVal.SelectedUser.Add(new CheckObjOn_Id_Text_4ApprovalZorder()
                                        {
                                            Id = item.IdAspNetUsers,
                                            Checked = true
                                        });
                                    }
                                }
                                //admin
                                if (companyAdminRole != null && companyAdminRole.Name != null && companyPowerAdminRole != null && companyPowerAdminRole.Name != null && item.EnabledToAdmin)
                                {
                                    if (roles.Contains(companyAdminRole.Name) || roles.Contains(companyPowerAdminRole.Name))
                                    {
                                        retVal.SelectedAdmin.Add(new CheckObjOn_Id_Text_4ApprovalZorder()
                                        {
                                            Id = item.IdAspNetUsers,
                                            Checked = true,
                                            ApprovalZOrder = item.ApprovalZOrder,
                                            EnabledToApproval = item.EnabledToApproval
                                        });
                                    }
                                }
                            }
                        }
                    }
                }


                GenericRequest<Az_SediRepartoAttivita_Selected_GetInModel> az_SediRepartoAttivita_Selected_GetInModel = new GenericRequest<Az_SediRepartoAttivita_Selected_GetInModel>();
                az_SediRepartoAttivita_Selected_GetInModel.Data.IdAz_SediReparto = retVal.Az_SediReparto.Id;

                var res2 = await _az_SediRepartoAttivitaService.GetSelected_On_Az_SediReparto(az_SediRepartoAttivita_Selected_GetInModel, true);
                if (res2.Success && res2.Data != null)
                {
                    res2.Data.Az_SediRepartoAttivita.ForEach(item =>
                    {
                        retVal.Az_SediRepartoAttivita.Add(new CheckObjOn_Id_Number()
                        {
                            Id = item.IdPar_Attivita,
                            Checked = true
                        });
                    });
                }



                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }
        public virtual async Task<GenericResult<Az_SediRepartoPutOutModel>> Az_SediRepartoPut(GenericRequest<Az_SediRepartoPutInModel> model, Boolean isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                Az_SediRepartoPutOutModel retVal = new Az_SediRepartoPutOutModel();
                retVal.Az_SediReparto = model.Data.Az_SediReparto;
                retVal.SelectedUser = model.Data.SelectedUser;
                retVal.SelectedAdmin = model.Data.SelectedAdmin;


                int IdCompany;
                int.TryParse(this.CurrentCompany, out IdCompany);

                Company_DATA_COMB_AzAna_AzSedi_AzReparto_Az_Cfg company_DATA_COMB_AzAna_AzSedi_AzReparto = await _gestionePresenzeUserUtility.Get_AzAna_AzSedi_AzReparto_Az_Cfg(IdCompany, true);

                if (company_DATA_COMB_AzAna_AzSedi_AzReparto != null && company_DATA_COMB_AzAna_AzSedi_AzReparto.az_Sedi != null)
                {
                    Az_SediReparto? az_SediReparto = await _az_SediRepartoRepository.FindByIdAsync(model.Data.Az_SediReparto.Id);
                    if (az_SediReparto == null)
                    {
                        // limite di reparti del piano (ANALISI_INFRASTRUCTURE_LICENZE.md §5.5)
                        await _licenseGuard.EnsureCanAddDepartmentAsync(IdCompany);
                        az_SediReparto = _mapper.Map<Az_SediReparto>(model.Data.Az_SediReparto);
                        az_SediReparto.IdAz_Sedi = model.Data.Az_SediReparto.IdAz_Sedi;
                    }
                    else
                    {
                        //update 
                        az_SediReparto = _mapper.Map<Az_SediReparto>(model.Data.Az_SediReparto);
                    }

                    //aggiurna il valore ritornato al client
                    az_SediReparto = await _az_SediRepartoRepository.UpsertAsync(az_SediReparto);
                    retVal.Az_SediReparto = _mapper.Map<Az_SediRepartoModel>(az_SediReparto);


                    //Az_SediRepartoUser 
                    GenericRequest<Az_SediRepartoUser_GetAll_InModel> req1 = new GenericRequest<Az_SediRepartoUser_GetAll_InModel>();
                    req1.Data.IdAz_SediReparto = retVal.Az_SediReparto.Id;

                    var res1 = await _az_SediRepartoUserService.GetAll(req1, true);
                    if (res1.Success && res1.Data != null)
                    {
                        //cancellazione
                        foreach (var item in res1.Data.Az_RepartoUser)
                        {
                            // ciclo i valori originali, se non presente nei valori ritornati (o Checked=falso) dal client
                            // allora è stato eliminato e procedo alla cancellazione (logica)

                            var recDB = _az_RepartoUserRepository.FindAll(x => x.IdAz_SediReparto == model.Data.Az_SediReparto.Id &&
                                                                               x.IdAspNetUsers == item.IdAspNetUsers).FirstOrDefault();

                            if (recDB != null)
                            {
                                Boolean updateRec = false;

                                var selAdmi = model.Data.SelectedAdmin.Where(x => x.Id == item.IdAspNetUsers && x.Checked).FirstOrDefault();
                                if (selAdmi == null && recDB.EnabledToAdmin)
                                {
                                    recDB.EnabledToAdmin = false;
                                    recDB.EnabledToApproval = false;
                                    recDB.ApprovalZOrder = 0;
                                    updateRec = true;
                                }

                                var selUser = model.Data.SelectedUser.Where(x => x.Id == item.IdAspNetUsers && x.Checked).FirstOrDefault();
                                if (selUser == null && recDB.UserInDepartment)
                                {
                                    recDB.UserInDepartment = false;
                                    updateRec = true;
                                }

                                if (updateRec)
                                    await _az_RepartoUserRepository.UpsertAsync(recDB);

                            }

                        }


                        //aggiornamento
                        var AllAdmin = model.Data.SelectedAdmin.Where(x => x.Checked == true).ToList();
                        foreach (var item in AllAdmin)
                        {
                            var recDB = _az_RepartoUserRepository.FindAll(x => x.IdAz_SediReparto == retVal.Az_SediReparto.Id &&
                                                                               x.IdAspNetUsers == item.Id).FirstOrDefault();

                            if (recDB == null)
                            {
                                recDB = new Az_SediRepartoUser()
                                {
                                    IdAspNetUsers = item.Id,
                                    IdAz_SediReparto = retVal.Az_SediReparto.Id
                                };
                            }

                            recDB.EnabledToAdmin = true;
                            recDB.EnabledToApproval = item.EnabledToApproval;
                            recDB.ApprovalZOrder = item.ApprovalZOrder;
                            await _az_RepartoUserRepository.UpsertAsync(recDB);
                        }

                        var AllUser = model.Data.SelectedUser.Where(x => x.Checked == true).ToList();
                        foreach (var item in AllUser)
                        {
                            var recDB = _az_RepartoUserRepository.FindAll(x => x.IdAz_SediReparto == retVal.Az_SediReparto.Id &&
                                                                               x.IdAspNetUsers == item.Id).FirstOrDefault();

                            if (recDB == null)
                            {
                                recDB = new Az_SediRepartoUser()
                                {
                                    IdAspNetUsers = item.Id,
                                    IdAz_SediReparto = retVal.Az_SediReparto.Id
                                };
                            }

                            recDB.UserInDepartment = true;
                            await _az_RepartoUserRepository.UpsertAsync(recDB);
                        }

                    }


                    //Az_SediRepartoAttivita
                    GenericRequest<Az_SediRepartoAttivita_Selected_PutInModel> az_SediRepartoAttivita_Selected_PutInModel = new GenericRequest<Az_SediRepartoAttivita_Selected_PutInModel>();
                    az_SediRepartoAttivita_Selected_PutInModel.Data.IdAz_SediReparto = retVal.Az_SediReparto.Id;

                    foreach (var item in model.Data.Az_SediRepartoAttivita.Where(x=>x.Checked).ToList())
                    {
                        az_SediRepartoAttivita_Selected_PutInModel.Data.Az_SediRepartoAttivita.Add(new Az_SediRepartoAttivitaModel()
                        {
                             IdPar_Attivita= item.Id,
                             IdAz_SediReparto = retVal.Az_SediReparto.Id
                        });
                    }

                    var res2 = await _az_SediRepartoAttivitaService.PutSelected_On_Az_SediReparto(az_SediRepartoAttivita_Selected_PutInModel, true);
                    if (res2.Success && res2.Data != null){}
                }

                //eliminare
                // Nessun 'await' qui
                await Task.Delay(DelayAsyncMethod);

                return retVal;
            }, isSubProcess);
        }

        public virtual async Task<GenericResult<Az_SediRepartoDeleteOutModel>> Az_SediRepartoDelete(GenericRequest<Az_SediRepartoDeleteInModel> model, bool isSubProcess)
        {
            return await ExecuteAction(model, async () =>
            {
                Az_SediRepartoDeleteOutModel retVal = new Az_SediRepartoDeleteOutModel();

                var entity = await _az_SediRepartoRepository.FindByIdAsync(model.Data.Id);
                if (entity != null)
                {
                    await _az_SediRepartoRepository.DeleteAsync(entity);
                    retVal.Az_SediReparto = _mapper.Map<Az_SediRepartoModel>(entity);
                }
                else
                {
                    retVal.Messages.Add(new Message(AttendanceTrackingMessages.Get("DepartmentNotFound"), MessageType.Error));
                }

                await Task.Delay(DelayAsyncMethod);
                return retVal;
            }, isSubProcess);
        }

    }

    public interface IAz_SediRepartoService : IServiceBase
    {
        public Task<GenericResult<Az_SediReparto_GetAll_OutModel>> GetAll(GenericRequest<Az_SediReparto_GetAll_InModel> model, Boolean isSubProcess);
        public Task<GenericResult<Az_SediReparto_Get4User_OutModel>> Get4User(GenericRequest<Az_SediReparto_Get4User_InModel> model, Boolean isSubProcess);
        public Task<GenericResult<Az_SediReparto_Get4Admin_OutModel>> Get4Admin(GenericRequest<Az_SediReparto_Get4Admin_InModel> model, Boolean isSubProcess);
        public Task<GenericResult<Az_SediReparto_Get4AdminApproval_OutModel>> Get4AdminApproval(GenericRequest<Az_SediReparto_Get4AdminApproval_InModel> model, Boolean isSubProcess);
        public Task<GenericResult<Az_SediRepartoGetOutModel>> Az_SediRepartoGet(GenericRequest<Az_SediRepartoGetInModel> model, Boolean isSubProcess);
        public Task<GenericResult<Az_SediRepartoPutOutModel>> Az_SediRepartoPut(GenericRequest<Az_SediRepartoPutInModel> model, Boolean isSubProcess);
        public Task<GenericResult<Az_SediRepartoDeleteOutModel>> Az_SediRepartoDelete(GenericRequest<Az_SediRepartoDeleteInModel> model, bool isSubProcess);
    }




}
