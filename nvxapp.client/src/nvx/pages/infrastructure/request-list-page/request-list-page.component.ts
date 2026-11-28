import { Component, ChangeDetectionStrategy } from '@angular/core';
import { formatDate } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { ActionSheetController, AlertController, NavController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { Subscription } from 'rxjs';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { RequestActionInModel, RequestActionOutModel, RequestFilter, RequestItemModel, RequestListInModel, RequestState, RequestCancelKind } from '../../../ClientServer-Service/Infrastructure/Request/Models/request-model';
import { RequestService } from '../../../ClientServer-Service/Infrastructure/Request/request.service';
import { GenericResult } from '../../../ClientServer-Service/ModelsBase/generic-result';
import { NvxListAction, NvxListColumn } from '../../../shared/components/infrastructure/nvx-list/nvx-list.component';
import { CollectionDialogService } from '../../../shared/components/infrastructure/generic-dialog/collection-dialog.service';
import { FabMenuItem, FabMenuService } from '../../../Utility/infrastructure/fab-menu.service';
import { LanguageService } from '../../../Utility/infrastructure/language.service';
import { RequestNotifierService } from '../../../Utility/infrastructure/request-notifier.service';
import { RequestUiService } from '../../../Utility/infrastructure/request-ui.service';
import { RequestNewItem, RequestRouteData } from '../../../Utility/infrastructure/request-ui.model';
import { ButtonItem, UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';

/*
 Richieste comuni a tutti gli applicativi (ANALISI_INFRASTRUCTURE_RICHIESTE.md, RICH-INF.3):
   - /requests: "Le mie richieste" (richieste dell'utente: in attesa / tutte), con le voci "Nuova richiesta" dei moduli
   - /requestsadmin: "Richieste da approvare" (amministratori dell'azienda: da approvare / tutte / approvate)
 Le richieste arrivano dai moduli attivi (Presenze, Risorse aziendali...): approva, rifiuta e annulla li decide il modulo;
 i rami possono aggiungere azioni sulle righe (RequestUiService). Si ricarica all'evento SignalR "RequestNotifier".
*/
@Component({
  selector: 'app-request-list-page',
  templateUrl: './request-list-page.component.html',
  styleUrls: ['./request-list-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class RequestListPageComponent {

  public readonly admin: boolean;
  public title: string;
  public searchText!: string;
  public richieste: RequestItemModel[] | null = null;
  public applicativi: number[] = [];
  /** applicativo scelto nel filtro (null = tutti) */
  public applicativo: number | null = null;
  /** pagina aperta dalla route di un modulo (RequestRouteData): solo le richieste di quell'applicativo, senza filtro */
  public readonly applicativoFisso: number | null;

  public filtro: RequestFilter = RequestFilter.DaApprovare;
  public readonly filtri: { value: RequestFilter, key: string }[];

  public columns: NvxListColumn<RequestItemModel>[] = [];
  public actions: NvxListAction<RequestItemModel>[] = [];
  public readonly highlight = (item: RequestItemModel) => item.canApprove || item.canReject;
  public readonly iconOf = (item: RequestItemModel) => RequestListPageComponent.icona(item.stato);
  /** richiesta ancora da decidere: barra del dettaglio spessa */
  public readonly inAttesa = (item: RequestItemModel) => item.stato === RequestState.InAttesa || item.stato === RequestState.InApprovazione;
  /** richiesta su cui si puo' agire (approva, rifiuta, annulla, chiedi o ritira l'annullamento) */
  private static conAzione(item: RequestItemModel): boolean {
    return item.canApprove || item.canReject || item.canCancel;
  }
  /** dalla piu' recente; nella sezione "Tutte" prima le richieste su cui si puo' agire */
  public readonly sortByDal = (a: RequestItemModel, b: RequestItemModel) =>
    (this.filtro === RequestFilter.Tutte ? Number(RequestListPageComponent.conAzione(b)) - Number(RequestListPageComponent.conAzione(a)) : 0) ||
    (b.dal ?? '').localeCompare(a.dal ?? '');

  private changedSub: Subscription | null = null;

  constructor(router: Router,
              route: ActivatedRoute,
              private navCtrl: NavController,
              private alertController: AlertController,
              private actionSheetCtrl: ActionSheetController,
              private requestService: RequestService,
              private requestNotifierService: RequestNotifierService,
              private requestUiService: RequestUiService,
              private collectionDialogService: CollectionDialogService,
              private userInterfaceService: UserInterfaceService,
              private fabMenuService: FabMenuService,
              private languageService: LanguageService,
              private transloco: TranslocoService) {

    const dati = route.snapshot.data as RequestRouteData;
    this.admin = dati.requestAdmin ?? router.url.split('?')[0].toLowerCase().startsWith('/requestsadmin');
    this.applicativoFisso = dati.requestApplication ?? null;
    this.applicativo = this.applicativoFisso;
    this.title = this.transloco.translate(this.admin ? 'pages.requestList.titleAdmin' : 'pages.requestList.title');
    this.filtri = this.admin
      ? [
          { value: RequestFilter.DaApprovare, key: 'pages.requestList.filter.toApprove' },
          { value: RequestFilter.Tutte, key: 'pages.requestList.filter.all' },
          { value: RequestFilter.Approvate, key: 'pages.requestList.filter.approved' },
        ]
      : [
          { value: RequestFilter.DaApprovare, key: 'pages.requestList.filter.pending' },
          { value: RequestFilter.Tutte, key: 'pages.requestList.filter.all' },
        ];
  }

  ionViewWillEnter() {
    this.preparaColonne();
    this.preparaAzioni();
    this.preparaNuove();
    this.load();
    this.changedSub?.unsubscribe();
    this.changedSub = this.requestNotifierService.changed$.subscribe(() => this.load());
  }

  ionViewWillLeave() {
    this.changedSub?.unsubscribe();
    this.changedSub = null;
    this.fabMenuService.fabMenuItem = [];
  }

  load() {
    const request = new GenericRequest<RequestListInModel>(RequestListInModel);
    request.data.admin = this.admin;
    request.data.filtro = this.filtro;
    this.requestService.RequestList(request).subscribe(res => {
      this.richieste = res.success && res.data ? res.data.richieste : [];
      this.applicativi = res.success && res.data ? res.data.applicativi : [];
      if (this.applicativoFisso === null && this.applicativo !== null && !this.applicativi.includes(this.applicativo))
        this.applicativo = null;
      this.preparaColonne();
      if (res.success && res.data)
        this.requestNotifierService.set(res.data.daApprovare, res.data.inAttesa, res.data.perApplicativo);
    });
  }

  /** richieste dell'applicativo scelto */
  public get richiesteFiltrate(): RequestItemModel[] | null {
    if (this.richieste === null || this.applicativo === null)
      return this.richieste;
    return this.richieste.filter(x => x.application === this.applicativo);
  }

  onFiltroChange(value: any) {
    this.filtro = Number(value ?? RequestFilter.DaApprovare) as RequestFilter;
    this.richieste = null;
    this.load();
  }

  onApplicativoChange(value: any) {
    this.applicativo = value === null || value === undefined || value === '' || value === 'all' ? null : Number(value);
  }

  nomeApplicativo(application: number): string {
    return this.transloco.translate('pages.requestList.application.' + application);
  }

  Filter(CurrFilter: any) {
    this.searchText = CurrFilter;
  }

  // ---------------------------------------------------------------------------

  private preparaColonne() {
    const t = (k: string) => this.transloco.translate('pages.requestList.' + k);
    // con richieste di piu' applicativi il tipo dice anche da quale arriva
    this.columns = [
      ...(this.admin ? [{ key: 'richiedente', title: t('columnRequester'), mobile: 'title' } as NvxListColumn<RequestItemModel>] : []),
      { key: 'tipoTesto', title: t('columnType'), mobile: this.admin ? 'subtitle' : 'title',
        value: x => this.tipo(x) },
      { key: 'dal', title: t('columnPeriod'), width: '220px', mobile: 'note',
        value: x => this.periodo(x), sortValue: x => x.dal ? new Date(x.dal) : null },
      { key: 'dettaglio', title: t('columnDetail'), sortable: false },
      { key: 'statoTesto', title: t('columnState'), sortValue: x => x.stato },
    ];
  }

  private preparaAzioni() {
    const extra: NvxListAction<RequestItemModel>[] = this.requestUiService.Actions.map(a => {
      const btn = a.button();
      btn.event = (item: RequestItemModel) => a.run(item, this.admin);
      return { button: btn, visible: (item: RequestItemModel) => item.extra === a.extra };
    });

    const btnApri = this.userInterfaceService.Btn_Apri;
    btnApri.event = (item: RequestItemModel) => this.navCtrl.navigateForward(item.url!, { state: item.urlState ?? {} });

    const btnApprova = this.userInterfaceService.Btn_Approva;
    btnApprova.event = (item: RequestItemModel) => this.approva(item);
    const btnRifiuta = this.userInterfaceService.Btn_Rifiuta;
    btnRifiuta.event = (item: RequestItemModel) => this.rifiuta(item);
    // annulla del richiedente, con il ciclo unico delle richieste: ritira la richiesta in attesa, chiede l'annullamento
    // di quella approvata (una volta sola) o ritira l'annullamento in attesa (resta approvata, la pratica si chiude)
    const btnAnnulla = new ButtonItem(this.transloco.translate('pages.requestList.cancel'), 'close-circle-outline', 'danger', false,
                                      (item: RequestItemModel) => this.annulla(item));
    const btnChiedi = new ButtonItem(this.transloco.translate('common.requestAction.askCancellation'), 'close-circle-outline', 'danger', false,
                                     (item: RequestItemModel) => this.annulla(item));
    const btnRitira = new ButtonItem(this.transloco.translate('common.requestAction.withdrawCancellation'), 'arrow-undo-outline', 'warning', false,
                                     (item: RequestItemModel) => this.annulla(item));

    // bottoni rotondi con la sola icona, il testo nel popup (standard delle liste); su mobile restano le opzioni a scorrimento
    const azioni: NvxListAction<RequestItemModel>[] = [
      ...extra,
      { button: btnApri, visible: item => !!item.url },
      ...(this.admin
        ? [
            { button: btnApprova, visible: (item: RequestItemModel) => item.canApprove },
            { button: btnRifiuta, visible: (item: RequestItemModel) => item.canReject },
          ]
        : [
            { button: btnAnnulla, visible: (item: RequestItemModel) => item.canCancel && item.cancelKind === RequestCancelKind.Ritira },
            { button: btnChiedi, visible: (item: RequestItemModel) => item.canCancel && item.cancelKind === RequestCancelKind.ChiediAnnullamento },
            { button: btnRitira, visible: (item: RequestItemModel) => item.canCancel && item.cancelKind === RequestCancelKind.RitiraAnnullamento },
          ]),
    ];
    this.actions = azioni.map(a => ({ ...a, iconOnly: true }));
  }

  // "+" del fab (solo nella pagina dell'utente): un solo pulsante "Nuova richiesta" che apre l'elenco delle pagine di invio dei
  // moduli attivi in un action sheet, come nelle altre pagine dell'applicazione; con una sola voce apre direttamente la pagina
  private preparaNuove() {
    const nuove = this.admin ? [] : this.requestUiService.NewRequests
      .filter(n => this.applicativoFisso === null || n.application === this.applicativoFisso);
    this.fabMenuService.fabMenuItem = nuove.length === 0
      ? []
      : [new FabMenuItem(this.transloco.translate('pages.requestList.new'), 'add-circle-outline',
                         () => nuove.length === 1 ? this.navCtrl.navigateForward(nuove[0].url) : this.scegliNuova(nuove))];
  }

  private async scegliNuova(nuove: RequestNewItem[]) {
    const sheet = await this.actionSheetCtrl.create({
      header: this.transloco.translate('pages.requestList.new'),
      buttons: [
        ...nuove.map(n => ({ text: this.transloco.translate(n.title), icon: n.icon ?? 'add-circle-outline', handler: () => { this.navCtrl.navigateForward(n.url); } })),
        { text: this.transloco.translate('common.buttons.cancel'), role: 'cancel' },
      ],
    });
    await sheet.present();
  }

  private async approva(item: RequestItemModel) {
    if (!await this.collectionDialogService.ConfirmCancelDialog(this.transloco.translate('pages.requestList.confirmApprove')))
      return;
    const request = this.azione(item);
    this.requestService.RequestApprove(request).subscribe(res => this.dopoAzione(res));
  }

  private async rifiuta(item: RequestItemModel) {
    const alert = await this.alertController.create({
      header: this.transloco.translate('pages.requestList.confirmRejectTitle'),
      message: this.transloco.translate('pages.requestList.confirmReject'),
      inputs: [{ name: 'motivo', type: 'textarea', placeholder: this.transloco.translate('pages.requestList.rejectReason'), attributes: { maxlength: 500 } }],
      buttons: [
        { text: this.transloco.translate('common.buttons.cancel'), role: 'cancel' },
        { text: this.transloco.translate('pages.requestList.reject'), role: 'confirm' },
      ],
    });
    await alert.present();
    const esito = await alert.onDidDismiss();
    if (esito.role !== 'confirm')
      return;
    const request = this.azione(item);
    request.data.motivo = (esito.data?.values?.motivo ?? '').trim() || null;
    this.requestService.RequestReject(request).subscribe(res => this.dopoAzione(res));
  }

  private async annulla(item: RequestItemModel) {
    const key = item.cancelKind === RequestCancelKind.ChiediAnnullamento ? 'common.requestAction.confirmAskCancellation'
              : item.cancelKind === RequestCancelKind.RitiraAnnullamento ? 'common.requestAction.confirmWithdrawCancellation'
              : 'pages.requestList.confirmCancel';
    if (!await this.collectionDialogService.ConfirmCancelDialog(this.transloco.translate(key)))
      return;
    this.requestService.RequestCancel(this.azione(item)).subscribe(res => this.dopoAzione(res));
  }

  private azione(item: RequestItemModel): GenericRequest<RequestActionInModel> {
    const request = new GenericRequest<RequestActionInModel>(RequestActionInModel);
    request.data.key = item.key;
    return request;
  }

  private dopoAzione(res: GenericResult<RequestActionOutModel>) {
    if (res.success && res.data)
      this.requestNotifierService.set(res.data.daApprovare, res.data.inAttesa, res.data.perApplicativo);
    this.load();
  }

  // tipo della richiesta; con richieste di piu' applicativi dice anche da quale arriva
  public tipo(x: RequestItemModel): string {
    const conApplicativo = this.applicativoFisso === null && this.applicativi.length > 1;
    return conApplicativo ? `${x.tipoTesto} (${this.nomeApplicativo(x.application)})` : x.tipoTesto;
  }

  public periodo(x: RequestItemModel): string {
    const f = (v: string) => formatDate(v, x.soloData ? 'shortDate' : 'short', this.languageService.locale);
    if (!x.dal)
      return '';
    if (!x.al || x.al === x.dal)
      return f(x.dal);
    // stesso giorno con orari: "12/11/26, 10:00 - 11:00"
    if (!x.soloData && x.al.substring(0, 10) === x.dal.substring(0, 10))
      return `${f(x.dal)} - ${formatDate(x.al, 'shortTime', this.languageService.locale)}`;
    return `${f(x.dal)} - ${f(x.al)}`;
  }

  private static icona(stato: RequestState): string {
    switch (stato) {
      case RequestState.Approvata: return 'checkmark-circle-outline';
      case RequestState.Rifiutata: return 'close-circle-outline';
      case RequestState.Annullata: return 'remove-circle-outline';
      default: return 'hourglass-outline';
    }
  }
}
