import { ModelResult } from '../../../ModelsBase/model-result';

// documento legale con la versione corrente decisa dal server (id = parte finale di /legal/<id>)
export class LegalDocumentVersionModel {
  public id: string = '';
  public version: string = '';
  /** data di aggiornamento aaaa-mm-gg */
  public updated: string = '';
}

// cosa l'utente deve ancora accettare per usare l'app (da UserLoad): mode 0 = niente, 1 = accettazione (amministratore dell'azienda),
// 2 = presa visione dell'informativa
export enum LegalPendingMode { None = 0, Acceptance = 1, Receipt = 2 }

export class LegalPendingModel {
  public mode: number = LegalPendingMode.None;
  public documents: LegalDocumentVersionModel[] = [];
}

// lettura anonima: versioni correnti di condizioni, informativa e DPA
export class LegalVersionsGetInModel { }
export class LegalVersionsGetOutModel extends ModelResult {
  public documents: LegalDocumentVersionModel[] = [];
}

export class LegalAcceptPutInModel {
  /** documenti confermati, con la versione che l'utente ha visto (il server la confronta con quella corrente) */
  public documents: LegalDocumentVersionModel[] = [];
}
export class LegalAcceptPutOutModel extends ModelResult {
  public pending: LegalPendingModel = new LegalPendingModel();
}
