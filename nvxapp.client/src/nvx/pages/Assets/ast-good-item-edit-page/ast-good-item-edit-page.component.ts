import { Component, ChangeDetectionStrategy } from '@angular/core';
import { ModalController, NavController } from '@ionic/angular';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { TranslocoService } from '@jsverse/transloco';
import { Observable, catchError, map, of } from 'rxjs';
import { GenericRequest } from '../../../ClientServer-Service/ModelsBase/generic-request';
import { AstService } from '../../../ClientServer-Service/Assets/ast.service';
import * as F from '../../../ClientServer-Service/Assets/Models/ast-flotta-model';
import * as B from '../../../ClientServer-Service/Assets/Models/ast-beni-model';
import { AstEmptyInModel } from '../../../ClientServer-Service/Assets/Models/ast-model';
import { astNumero, astOggi } from '../../../Utility/Assets/ast-format.service';
import { RecordNavigazione } from '../../../Utility/infrastructure/record-navigazione';
import { UserInterfaceService } from '../../../Utility/infrastructure/user-interface.service';
import { BasePageConfirmCancelComponent } from '../../_BASE/base-page-confirm-cancel/base-page-confirm-cancel.component';

export type AstGoodItemKind = 'categoria' | 'consegna' | 'restituzione';

@Component({
  selector: 'app-ast-good-item-edit-page',
  templateUrl: './ast-good-item-edit-page.component.html',
  styleUrls: ['./ast-good-item-edit-page.component.scss'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
/*
 Beni (AST-BENI): categoria, consegna di un bene a un dipendente o restituzione. Consegna e restituzione chiedono al dipendente
 la presa visione del verbale (con il documentale attivo diventa il verbale di consegna da firmare).
*/
export class AstGoodItemEditPageComponent extends BasePageConfirmCancelComponent<any> {

  public kind: AstGoodItemKind = 'categoria';
  public bene: B.AstBeneModel | null = null;
  public dipendenti: F.AstDipendenteModel[] = [];
  private item: any = null;
  public readonly statiRientro = [0, 2, 3];

  /** navigazione tra le categorie (solo per kind 'categoria', stesso ordine e criteri dell'elenco delle categorie) */
  public readonly nav: RecordNavigazione;
  /** dopo un cambio di categoria il record si rilegge dal server, non dallo stato della cronologia */
  private rileggi = false;

  constructor(protected override navCtrl: NavController,
              protected override userInterfaceService: UserInterfaceService,
              protected override fb: FormBuilder,
              private service: AstService,
              private transloco: TranslocoService,
              modalCtrl: ModalController) {
    super(navCtrl, userInterfaceService, fb);
    const st = history.state ?? {};
    this.kind = st.kind ?? 'categoria';
    this.item = st.item;
    this.bene = st.bene ?? null;
    // si consegna a dipendenti in forza
    this.dipendenti = (st.dipendenti ?? []).filter((d: F.AstDipendenteModel) => d.attivo && !d.dataCessazione);
    this.nav = new RecordNavigazione({
      modalCtrl, transloco: this.transloco,
      titolo: 'ast.nav.categoria',
      // come l'elenco delle categorie (ordine del server): restano fuori le non attive, tranne quella aperta
      loadItems: () => this.leggiCategorie().pipe(map(righe => righe
        .filter(c => c.attivo || String(c.id) === String(this.nav.currentId))
        .map(c => ({ id: c.id, descrizione: c.descrizione })))),
      form: () => this._editForm, model: () => this._editModel,
      save: () => this.ButtonConfirmClickEv({}),
      reload: () => this.ionViewWillEnter(),
      resetOnNavigate: () => { this.rileggi = true; }
    });
  }

  override ionViewWillEnter() {
    this.nav.enter();
    super.ionViewWillEnter();
  }

  private leggiCategorie(): Observable<B.AstCategoriaModel[]> {
    return this.service.CategoriaList(new GenericRequest<AstEmptyInModel>(AstEmptyInModel)).pipe(
      map(res => res.success && res.data ? res.data.categoria : []));
  }

  get Title(): string {
    const t = this.transloco.translate('ast.pages.goodItem.' + this.kind + (this.kind === 'categoria' && !this.item?.id ? 'New' : ''));
    return this.bene ? t + ' - ' + this.bene.codiceInventario : t;
  }

  get EditForm(): FormGroup {
    const req = (k: AstGoodItemKind) => this.kind === k ? [Validators.required] : [];
    return this.fb.group({
      descrizione: [null, [...req('categoria'), Validators.maxLength(100)]],
      attivo: [true],
      ordine: [0],
      idDip_Anagrafica: [null, req('consegna')],
      data: [null, this.kind !== 'categoria' ? [Validators.required] : []],
      condizioni: [null, [Validators.maxLength(500)]],
      note: [null, [Validators.maxLength(500)]],
      statoBene: [0],
    });
  }

  LoadData = (): Observable<any> => {
    if (this.rileggi && this.kind === 'categoria') {
      this.rileggi = false;
      const id = history.state?.id;
      return this.leggiCategorie().pipe(
        catchError(() => of([] as B.AstCategoriaModel[])),
        map(righe => {
          this.item = righe.find(c => String(c.id) === String(id)) ?? this.item;
          return { ...new B.AstCategoriaModel(), ...this.item };
        }),
        this.nav.afterLoad());
    }
    return this.caricaElemento().pipe(this.nav.afterLoad());
  };

  private caricaElemento(): Observable<any> {
    const x = this.item ?? {};
    switch (this.kind) {
      case 'categoria': return of({ ...new B.AstCategoriaModel(), ...x });
      case 'consegna': return of({ data: astOggi(), idDip_Anagrafica: null, condizioni: null, note: null });
      default: return of({ data: astOggi(), condizioni: null, statoBene: 0 });
    }
  }

  SaveData = (m: any): Observable<boolean> => {
    const ok = (o: Observable<{ success: boolean }>) => o.pipe(map(res => res.success), catchError(() => of(false)));
    switch (this.kind) {
      case 'categoria': {
        const r = new GenericRequest<B.AstCategoriaPutInModel>(B.AstCategoriaPutInModel);
        r.data.categoria = { ...new B.AstCategoriaModel(), id: this.item?.id ?? 0, descrizione: m.descrizione, attivo: !!m.attivo, ordine: astNumero(m.ordine) ?? 0 };
        return ok(this.service.CategoriaPut(r));
      }
      case 'consegna': {
        const r = new GenericRequest<B.AstConsegnaPutInModel>(B.AstConsegnaPutInModel);
        r.data = { idAst_Bene: this.bene?.id ?? 0, idDip_Anagrafica: m.idDip_Anagrafica, dataConsegna: m.data, condizioniConsegna: m.condizioni, note: m.note };
        return ok(this.service.ConsegnaPut(r));
      }
      default: {
        const r = new GenericRequest<B.AstRestituzionePutInModel>(B.AstRestituzionePutInModel);
        r.data = { idAst_BeneAssegnazione: this.item?.id ?? 0, dataRestituzione: m.data, condizioniRestituzione: m.condizioni, statoBene: m.statoBene };
        return ok(this.service.RestituzionePut(r));
      }
    }
  };

  override AfterSave(saved: boolean): void {
    if (this.nav.handleAfterSave(saved)) return;
    if (saved) this.navCtrl.back();
  }
}
