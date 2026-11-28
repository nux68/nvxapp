import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { AccountService } from '../../../ClientServer-Service/Infrastructure/Account/account.service';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { NavController } from '@ionic/angular';
import { UserNavigationService } from '../../../Utility/infrastructure/user-navigation.service';
import { ButtonItem, UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { TranslocoService } from '@jsverse/transloco';
import { OfflineService } from '../../../Utility/infrastructure/offline.service';

@Component({
  selector: 'app-logout-page',
  templateUrl: './logout-page.component.html',
  styleUrls: ['./logout-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class LogoutPageComponent  implements OnInit {

  public title!: string;
  logoutForm: FormGroup;
  public buttonbar: ButtonItem[] = [];

  constructor(private accountService: AccountService,
              private fb: FormBuilder,
              protected userInterfaceService: UserInterfaceService,
              private navCtrl: NavController,
              private userNavigationService: UserNavigationService,
              private transloco: TranslocoService,
              private offlineService: OfflineService
  ) {
    this.title = this.transloco.translate('pages.logout.title');

    this.buttonbar = userInterfaceService.Btn_LogOutAnnulla;
    this.buttonbar[0].event = this._handleButtonConfirmClick;
    this.buttonbar[1].event = this._handleButtonCancelClick;

    this.logoutForm = this.fb.group({      
    });

  }


  ionViewWillEnter() {
  }

  ngOnInit() {
    this.logoutForm.statusChanges.subscribe(() => {
      this.buttonbar[0].disabled = !this.logoutForm.valid;
    });
  }

  async logout() {
    // lavoro senza rete: la credenziale di questo dispositivo si revoca PRIMA di uscire (serve ancora il login); i dati in coda dei moduli restano
    await this.offlineService.RevokeOnLogout();
    this.userNavigationService.LogOut();
    this.navCtrl.navigateForward('/home');
  }

  private _handleButtonConfirmClick = (param: object) => {

    this.logout()

  }

  private _handleButtonCancelClick = (param: object) => {
    this.navCtrl.navigateForward('/home');
  }

}
