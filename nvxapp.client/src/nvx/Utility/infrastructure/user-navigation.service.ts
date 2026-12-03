import { Injectable } from '@angular/core';
import { UserDataModel, UserLoadInModel } from '../../ClientServer-Service/Infrastructure/Account/Models/user-load-model';
import { AuthService } from './auth.service';
import { BehaviorSubject, Observable } from 'rxjs';
import { NavController } from '@ionic/angular';
import { AccountService } from '../../ClientServer-Service/Infrastructure/Account/account.service';
import { GenericRequest } from '../../ClientServer-Service/ModelsBase/generic-request';

@Injectable({
  providedIn: 'root'
})
export class UserNavigationService {

  constructor(private accountService: AccountService,
              private authService: AuthService,
              private navCtrl: NavController) { }

  private _userCronology: UserCronologyModel[] | null = [];

  private _userCronology$: BehaviorSubject<UserCronologyModel[] | null> = new BehaviorSubject<UserCronologyModel[]>(null);

  public get userCronology$(): Observable<UserCronologyModel[]> {
    return this._userCronology$.asObservable();
  }

  public get userCronology(): UserCronologyModel[] | null {
    return this._userCronology;
  }

  public UserPush(userData: UserDataModel, dataAdditional: UserDataAdditionalModel|null): void {

    

    const idx = this._userCronology.findIndex(x => x.userData.id == userData.id);
    if (idx == -1) {

      let usrCrono: UserCronologyModel = new UserCronologyModel();
      usrCrono.userData = userData;
      usrCrono.userDataAdditional = dataAdditional;

      this._userCronology.push(usrCrono);

      this.authService.setRole(userData.roles);
      this.authService.setActiveApplications(userData.activeApplications);
      this.authService.setFinancialAdvisorApplications(userData.financialAdvisorApplications);
      this.authService.setMenuRestrictions(userData.menuRestrictions);
      this.authService.setLicense(userData.license);
      // documenti legali da accettare (solo per chi accede con il proprio login: durante l'impersonificazione il server non li chiede)
      this.authService.setLegalPending(userData.legalPending);
    }

    
  }

  // rilegge dal server lo stato delle licenze dell'utente corrente (es. dopo una sottoscrizione o un rinnovo)
  public RefreshLicense(): void {
    const corrente = this._userCronology?.[this._userCronology.length - 1];
    if (!corrente?.userData?.id)
      return;
    const request = new GenericRequest<UserLoadInModel>(UserLoadInModel);
    request.data.id = corrente.userData.id;
    this.accountService.UserLoad(request).subscribe(usl => {
      if (usl.success && usl.data?.userData) {
        corrente.userData.license = usl.data.userData.license;
        this.authService.setLicense(usl.data.userData.license);
        // gli applicativi del menu dipendono dalla licenza (e una sottoscrizione dell'azienda li attiva)
        corrente.userData.activeApplications = usl.data.userData.activeApplications;
        corrente.userData.financialAdvisorApplications = usl.data.userData.financialAdvisorApplications;
        this.authService.setActiveApplications(usl.data.userData.activeApplications);
        this.authService.setFinancialAdvisorApplications(usl.data.userData.financialAdvisorApplications);
      }
    });
  }

  // l'utente del login (il primo della cronologia) e' SuperUser, anche mentre ne impersona un altro
  public get LoginIsSuperUser(): boolean {
    const login = this._userCronology?.[0];
    return login ? (login.userData?.roles ?? []).some(r => r.name === 'SuperUser') : this.authService.IsSuperUser;
  }

  public get UserCanGoBack(): boolean {
    return ( this._userCronology.length > 1 );
  }

  public UserGoBack(): void {

    if (this._userCronology.length > 1) {
      this._userCronology.pop();

      let request: GenericRequest<UserLoadInModel> = new GenericRequest<UserLoadInModel>(UserLoadInModel);
      request.data.id = this._userCronology[this._userCronology.length - 1].userData.id;
      this.accountService.UserLoad(request).subscribe(usl => {
        if (usl.success) {
          this.authService.setRole(this._userCronology[this._userCronology.length - 1].userData.roles);
          // applicativi letti di nuovo dal server: possono essere cambiati nel frattempo
          this._userCronology[this._userCronology.length - 1].userData.activeApplications = usl.data.userData.activeApplications;
          this._userCronology[this._userCronology.length - 1].userData.financialAdvisorApplications = usl.data.userData.financialAdvisorApplications;
          this.authService.setActiveApplications(usl.data.userData.activeApplications);
          this.authService.setFinancialAdvisorApplications(usl.data.userData.financialAdvisorApplications);
          this._userCronology[this._userCronology.length - 1].userData.menuRestrictions = usl.data.userData.menuRestrictions;
          this.authService.setMenuRestrictions(usl.data.userData.menuRestrictions);
          this._userCronology[this._userCronology.length - 1].userData.license = usl.data.userData.license;
          this.authService.setLicense(usl.data.userData.license);
          this.authService.setLegalPending(usl.data.userData.legalPending);

          if (this._userCronology[this._userCronology.length - 1].userDataAdditional.gotoBackPage != null)
            this.navCtrl.navigateForward(this._userCronology[this._userCronology.length - 1].userDataAdditional.gotoBackPage);
        }
      });
      
    }

  }

  public UserGoTo(idUser: string): void {
    if (this._userCronology.length > 0) {

      let gotoBackPage = '/home';

      var idx = this._userCronology.findIndex(x => x.userData.id == idUser);
      if (idx >= 0) {

        let idxBackPage = idx + 1;
        if (idxBackPage == this._userCronology.length) {
          gotoBackPage = '/home';
        }
        else {
          gotoBackPage = this._userCronology[idxBackPage].userDataAdditional.gotoBackPage;;
        }

        this._userCronology.splice(idx+1);

        


        let request: GenericRequest<UserLoadInModel> = new GenericRequest<UserLoadInModel>(UserLoadInModel);
        request.data.id = this._userCronology[this._userCronology.length - 1].userData.id;
        this.accountService.UserLoad(request).subscribe(usl => {
          if (usl.success) {
            this.authService.setRole(this._userCronology[idx].userData.roles);
            // applicativi letti di nuovo dal server: possono essere cambiati nel frattempo
            this._userCronology[idx].userData.activeApplications = usl.data.userData.activeApplications;
            this._userCronology[idx].userData.financialAdvisorApplications = usl.data.userData.financialAdvisorApplications;
            this.authService.setActiveApplications(usl.data.userData.activeApplications);
            this.authService.setFinancialAdvisorApplications(usl.data.userData.financialAdvisorApplications);
            this._userCronology[idx].userData.menuRestrictions = usl.data.userData.menuRestrictions;
            this.authService.setMenuRestrictions(usl.data.userData.menuRestrictions);
            this._userCronology[idx].userData.license = usl.data.userData.license;
            this.authService.setLicense(usl.data.userData.license);
            this.authService.setLegalPending(usl.data.userData.legalPending);

            if (this._userCronology[this._userCronology.length - 1].userDataAdditional.gotoBackPage != null)
              this.navCtrl.navigateForward(gotoBackPage);
            
          }
        });

        
      }



    }
  }

  public LogOut(): void {
    this._userCronology = [];
    this.authService.LogOut();
  }

}

export class UserCronologyModel {

  public userData: UserDataModel;
  public userDataAdditional: UserDataAdditionalModel ;

}


// dati aggintivi che mi permettono di tornare alla situazione precedente in caso di back
export class UserDataAdditionalModel {

  public gotoBackPage: string | null;

}
