import { Component, ChangeDetectionStrategy } from '@angular/core';
import { FormBuilder, FormGroup } from '@angular/forms';
import { NavController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { Observable, catchError, map, of } from 'rxjs';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { ChatPreferenceGetInModel, ChatPreferenceModel, ChatPreferencePutInModel, ModalitaChatVoce } from '../../../ClientServer-Service/Infrastructure/ChatPreference/Models/chat-preference-model';
import { ChatPreferenceService } from '../../../ClientServer-Service/Infrastructure/ChatPreference/chat-preference.service';
import { ChatPreferenceStateService } from '../../../Utility/infrastructure/chat-preference-state.service';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';

/*
 Preferenze "Chat e voce" dell'utente collegato (ANALISI_INFRASTRUCTURE_CHAT_AI_ASSISTENTE.md, piano passo passo, passo 1).
 Una sola variabile, la Modalita': Nessuna, Chat, Chat + vocale (predefinita), Assistente. Si salva sul server (vale su ogni
 dispositivo) e il FAB reagisce subito, senza ricaricare: dopo il salvataggio la modalita' si passa a ChatPreferenceStateService.
*/
@Component({
  selector: 'app-chat-preference-page',
  templateUrl: './chat-preference-page.component.html',
  styleUrls: ['./chat-preference-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class ChatPreferencePageComponent extends BasePageConfirmCancelComponent<ChatPreferenceModel> {

  public readonly modes: ModalitaChatVoce[] = [
    ModalitaChatVoce.Nessuna, ModalitaChatVoce.Chat, ModalitaChatVoce.ChatVocale, ModalitaChatVoce.Assistente
  ];

  constructor(protected override navCtrl: NavController,
              protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              private chatPreferenceService: ChatPreferenceService,
              private chatPreferenceState: ChatPreferenceStateService,
              private transloco: TranslocoService) {
    super(navCtrl, userInterfaceService, fb);
  }

  get Title(): string { return this.transloco.translate('pages.chatPreference.title'); }

  get EditForm(): FormGroup {
    return this.fb.group({
      modalita: [ModalitaChatVoce.ChatVocale],
    });
  }

  // descrizione della modalita' scelta
  get modeNote(): string {
    const m = this._editForm?.get('modalita')?.value;
    return this.transloco.translate('pages.chatPreference.modeNote.' + (m ?? ModalitaChatVoce.ChatVocale));
  }

  LoadData = (): Observable<ChatPreferenceModel | null> =>
    this.chatPreferenceService.ChatPreferenceGet(new GenericRequest<ChatPreferenceGetInModel>(ChatPreferenceGetInModel)).pipe(
      map(res => res.success && res.data ? (res.data.chatPreference ?? new ChatPreferenceModel()) : null),
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return of(null);
      })
    );

  SaveData = (editModel: ChatPreferenceModel): Observable<boolean> => {
    const request = new GenericRequest<ChatPreferencePutInModel>(ChatPreferencePutInModel);
    request.data.chatPreference = { modalita: editModel.modalita };
    return this.chatPreferenceService.ChatPreferencePut(request).pipe(
      map(res => {
        if (res.success)
          this.chatPreferenceState.setMode(res.data?.chatPreference?.modalita ?? editModel.modalita);
        return res.success;
      }),
      catchError((error) => {
        console.error('Errore durante la chiamata API:', error);
        return of(false);
      })
    );
  };

  // in caso di errore si resta sulla pagina
  override AfterSave(saved: boolean): void {
    if (saved)
      this.navCtrl.back();
  }
}
