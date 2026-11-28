import { Component, ChangeDetectionStrategy } from '@angular/core';
import { UserCronologyModel, UserNavigationService } from '../../../Utility/infrastructure/user-navigation.service';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { NavController } from '@ionic/angular';
import { ButtonItem, UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { TranslocoService } from '@jsverse/transloco';
import { OfflineService } from '../../../Utility/infrastructure/offline.service';

@Component({
  selector: 'app-user-impersonate-page',
  templateUrl: './user-impersonate-page.component.html',
  styleUrls: ['./user-impersonate-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class UserImpersonatePageComponent {

  public title!: string;
  public selectedValue: string|null = null;

  public userCronology: UserCronologyModel[] | null = null;

  public buttonbarGoTo:  ButtonItem;
  public buttonbarLogOut: ButtonItem;
  public buttonbar: ButtonItem[] = [];

  constructor(public userNavigationService: UserNavigationService,
              private navCtrl: NavController,
              protected userInterfaceService: UserInterfaceService,
              private fb: FormBuilder,
              private transloco: TranslocoService,
              private offlineService: OfflineService) {

    this.title = this.transloco.translate('pages.userImpersonate.title');

    this.buttonbarGoTo = userInterfaceService.Btn_Impersona;
    this.buttonbarGoTo.event = this._handleUserGoBackClick;
    this.buttonbar.push(this.buttonbarGoTo);

    this.buttonbarLogOut = userInterfaceService.Btn_LogOut;
    this.buttonbarLogOut.event = this._handleLogOutClick;
    this.buttonbar.push(this.buttonbarLogOut);



  }

  ionViewWillEnter() {
    this.userCronology = this.userNavigationService.userCronology;
    this.selectedValue = this.userCronology[this.userCronology.length - 1].userData.id;
  }


  UserGoBack() {
    this.userNavigationService.UserGoTo(this.selectedValue);
  }

  async LogOut() {
    // lavoro senza rete: revoca della credenziale di questo dispositivo prima di uscire (come nella pagina di logout)
    await this.offlineService.RevokeOnLogout();
    this.userNavigationService.LogOut();
    this.navCtrl.navigateForward('/home');
  }

  private _handleLogOutClick = (param: object) => {

    this.LogOut()

  }
  private _handleUserGoBackClick = (param: object) => {

    this.UserGoBack()

  }

}
