import { Injectable } from '@angular/core';
import { AlertController } from '@ionic/angular';
import { TranslocoService } from '@jsverse/transloco';
import { OfflineStoreService } from './offline-store.service';

/*
 PIN locale del lavoro senza rete (ANALISI_INFRASTRUCTURE_OFFLINE.md, sezione 2.4).
 Se l'azienda lo attiva (OfflineCompanySetting.PinRequired), chi registra il dispositivo sceglie un PIN di 4-6 cifre che,
 sul dispositivo, serve per aprire la pagina "Lavoro senza rete" e le pagine offline dei moduli.
   - sul dispositivo si salva SOLO un'impronta con sale (PBKDF2-SHA256 con WebCrypto), mai il PIN; il server non lo conosce
   - e' un unico punto per tutti: lo chiedono le guardie comuni (offline-guard.ts), i moduli non lo reimplementano
   - dopo MaxAttempts tentativi sbagliati l'identita' offline si cancella e serve di nuovo il login con la rete;
     le code dei moduli NON si toccano (sono dei moduli)
   - lo sblocco vale finche' la pagina resta aperta (non si salva): a ogni riapertura dell'app il PIN si richiede di nuovo
   - il PIN e' dell'utente della credenziale: resta dopo il logout e si toglie se entra un altro utente, se l'azienda non lo
     richiede piu' o dopo il blocco per tentativi
 Il PIN protegge l'uso dell'app da parte di altri sul dispositivo; non e' una cifratura dei dati in coda (restano nel browser).
*/

interface PinRecord {
  /** utente a cui appartiene il PIN */
  userId: string;
  /** sale (base64) */
  salt: string;
  /** impronta PBKDF2 (base64) */
  hash: string;
  iterations: number;
  /** tentativi sbagliati di seguito */
  failed: number;
}

/** esito della richiesta del PIN: 'ok' puo' proseguire, 'cancelled' l'utente ha rinunciato, 'locked' troppi tentativi (identita' cancellata) */
export type PinUnlockResult = 'ok' | 'cancelled' | 'locked';

@Injectable({
  providedIn: 'root'
})
export class OfflinePinService {

  /** tentativi sbagliati ammessi prima di cancellare l'identita' offline */
  public static readonly MaxAttempts = 5;
  private static readonly Key = 'nvx-offline-pin';
  private static readonly Iterations = 210000;

  private unlocked = false;
  private declined = false;
  private pending: Promise<PinUnlockResult> | null = null;

  constructor(private store: OfflineStoreService,
              private alertController: AlertController,
              private transloco: TranslocoService) {
    // identita' tolta (logout, revoca, scadenza, blocco): al prossimo uso ci si deve sbloccare di nuovo
    this.store.Identity$.subscribe(identity => {
      if (!identity)
        this.unlocked = false;
    });
  }

  /** il browser offre WebCrypto (serve un contesto sicuro: https o localhost) */
  public get Available(): boolean {
    return typeof crypto !== 'undefined' && !!crypto.subtle;
  }

  /** il PIN valido per l'identita' offline salvata esiste su questo dispositivo */
  public get HasPin(): boolean {
    const identity = this.store.Identity;
    return !!identity && this.read()?.userId === identity.userId;
  }

  /** esiste un PIN di questo utente (anche senza identita' offline valida) */
  public HasPinOf(userId: string): boolean {
    return this.read()?.userId === userId;
  }

  /** c'e' un'identita' offline protetta da PIN e non ancora sbloccata in questa sessione */
  public get NeedsUnlock(): boolean {
    return this.HasPin && !this.unlocked;
  }

  /** l'utente ha rinunciato a inserire il PIN: la pagina di login non deve rimandarlo subito al lavoro senza rete */
  public get Declined(): boolean {
    return this.declined;
  }

  public IsValidFormat(pin: string): boolean {
    return /^\d{4,6}$/.test(pin);
  }

  /** l'utente si e' appena autenticato con la rete: non serve sbloccare */
  public MarkUnlocked(): void {
    this.unlocked = true;
    this.declined = false;
    const record = this.read();
    if (record && record.failed !== 0)
      this.write({ ...record, failed: 0 });
  }

  /**
   * Punto unico per le guardie: se serve, chiede il PIN (una sola richiesta anche con piu' guardie contemporanee).
   * Con 'locked' l'identita' offline e' gia' stata cancellata.
   */
  public EnsureUnlocked(): Promise<PinUnlockResult> {
    if (!this.NeedsUnlock)
      return Promise.resolve('ok');
    if (!this.pending)
      this.pending = this.askToUnlock().finally(() => { this.pending = null; });
    return this.pending;
  }

  /** toglie il PIN dal dispositivo */
  public Remove(): void {
    try { localStorage.removeItem(OfflinePinService.Key); } catch { /* storage non disponibile */ }
  }

  /** toglie il PIN se non e' dell'utente indicato (entra un utente diverso) */
  public RemoveIfOtherUser(userId: string): void {
    const record = this.read();
    if (record && record.userId !== userId)
      this.Remove();
  }

  /**
   * Fa scegliere (con conferma) un PIN di 4-6 cifre e ne salva l'impronta. Restituisce false se l'utente rinuncia o se
   * il browser non puo' calcolarla. Non lancia mai.
   */
  public async ChooseAndSave(userId: string): Promise<boolean> {
    if (!this.Available)
      return false;
    let message = '';
    for (;;) {
      const values = await this.prompt(
        this.transloco.translate('pages.offlinePin.chooseTitle'),
        this.transloco.translate('pages.offlinePin.chooseMessage') + (message ? '\n\n' + message : ''),
        [
          { name: 'pin', placeholder: this.transloco.translate('pages.offlinePin.pinPlaceholder') },
          { name: 'confirm', placeholder: this.transloco.translate('pages.offlinePin.confirmPlaceholder') }
        ],
        this.transloco.translate('pages.offlinePin.save'));
      if (!values)
        return false;
      const pin = String(values['pin'] ?? '').trim();
      if (!this.IsValidFormat(pin))
        message = this.transloco.translate('pages.offlinePin.invalidFormat');
      else if (pin !== String(values['confirm'] ?? '').trim())
        message = this.transloco.translate('pages.offlinePin.mismatch');
      else {
        try {
          await this.save(userId, pin);
          this.MarkUnlocked();
          return true;
        } catch (error) {
          console.warn('Salvataggio del PIN non riuscito', error);
          return false;
        }
      }
    }
  }

  /** messaggio semplice (un solo pulsante) */
  public async Info(header: string, message: string): Promise<void> {
    const alert = await this.alertController.create({ header, message, backdropDismiss: false, buttons: [this.transloco.translate('pages.offlinePin.ok')] });
    await alert.present();
    await alert.onDidDismiss();
  }

  // ---------------------------------------------------------------------------------------------

  private async askToUnlock(): Promise<PinUnlockResult> {
    this.declined = false;
    let message = '';
    for (;;) {
      const values = await this.prompt(
        this.transloco.translate('pages.offlinePin.unlockTitle'),
        this.transloco.translate('pages.offlinePin.unlockMessage') + (message ? '\n\n' + message : ''),
        [{ name: 'pin', placeholder: this.transloco.translate('pages.offlinePin.pinPlaceholder') }],
        this.transloco.translate('pages.offlinePin.unlock'));
      if (!values) {
        this.declined = true;
        return 'cancelled';
      }
      const result = await this.verify(String(values['pin'] ?? '').trim());
      if (result.state === 'ok') {
        this.unlocked = true;
        return 'ok';
      }
      if (result.state === 'locked') {
        await this.Info(this.transloco.translate('pages.offlinePin.lockedTitle'), this.transloco.translate('pages.offlinePin.lockedMessage'));
        return 'locked';
      }
      message = this.transloco.translate('pages.offlinePin.wrong', { remaining: result.remaining });
    }
  }

  /** controlla il PIN; conta i tentativi sbagliati e, all'ultimo, cancella l'identita' offline (mai le code dei moduli) */
  private async verify(pin: string): Promise<{ state: 'ok' | 'wrong' | 'locked'; remaining: number }> {
    const record = this.read();
    if (!record || !this.Available) {
      this.wipe();
      return { state: 'locked', remaining: 0 };
    }
    let ok = false;
    if (this.IsValidFormat(pin)) {
      try {
        ok = this.sameText(await this.derive(pin, this.fromBase64(record.salt), record.iterations), record.hash);
      } catch {
        ok = false;
      }
    }
    if (ok) {
      if (record.failed !== 0)
        this.write({ ...record, failed: 0 });
      return { state: 'ok', remaining: OfflinePinService.MaxAttempts };
    }
    record.failed++;
    if (record.failed >= OfflinePinService.MaxAttempts) {
      this.wipe();
      return { state: 'locked', remaining: 0 };
    }
    this.write(record);
    return { state: 'wrong', remaining: OfflinePinService.MaxAttempts - record.failed };
  }

  /** troppi tentativi: l'identita' offline va via (serve il login con la rete) e con lei il PIN; le code dei moduli restano */
  private wipe(): void {
    this.Remove();
    this.unlocked = false;
    this.store.Clear();
  }

  private async save(userId: string, pin: string): Promise<void> {
    const salt = crypto.getRandomValues(new Uint8Array(16));
    this.write({
      userId,
      salt: this.toBase64(salt),
      hash: await this.derive(pin, salt, OfflinePinService.Iterations),
      iterations: OfflinePinService.Iterations,
      failed: 0
    });
  }

  private async derive(pin: string, salt: Uint8Array, iterations: number): Promise<string> {
    const key = await crypto.subtle.importKey('raw', new TextEncoder().encode(pin), 'PBKDF2', false, ['deriveBits']);
    const bits = await crypto.subtle.deriveBits({ name: 'PBKDF2', hash: 'SHA-256', salt: salt as BufferSource, iterations }, key, 256);
    return this.toBase64(new Uint8Array(bits));
  }

  // confronto senza uscite anticipate
  private sameText(a: string, b: string): boolean {
    let diff = a.length ^ b.length;
    for (let i = 0; i < Math.max(a.length, b.length); i++)
      diff |= (a.charCodeAt(i) || 0) ^ (b.charCodeAt(i) || 0);
    return diff === 0;
  }

  private toBase64(bytes: Uint8Array): string {
    let text = '';
    bytes.forEach(b => text += String.fromCharCode(b));
    return btoa(text);
  }

  private fromBase64(value: string): Uint8Array {
    return Uint8Array.from(atob(value), c => c.charCodeAt(0));
  }

  private read(): PinRecord | null {
    try {
      const text = localStorage.getItem(OfflinePinService.Key);
      if (!text)
        return null;
      const record = JSON.parse(text) as PinRecord;
      return record?.userId && record.salt && record.hash && record.iterations > 0 ? record : null;
    } catch {
      return null;
    }
  }

  private write(record: PinRecord): void {
    try { localStorage.setItem(OfflinePinService.Key, JSON.stringify(record)); } catch { /* storage non disponibile */ }
  }

  /** dialogo con campi numerici nascosti; null = annullato */
  private async prompt(header: string, message: string, inputs: { name: string; placeholder: string }[], confirmText: string): Promise<Record<string, any> | null> {
    const alert = await this.alertController.create({
      header,
      message,
      backdropDismiss: false,
      cssClass: 'nvx-offline-pin-alert',
      inputs: inputs.map(i => ({
        name: i.name, type: 'password' as const, placeholder: i.placeholder,
        attributes: { inputmode: 'numeric', maxlength: 6, autocomplete: 'off' }
      })),
      buttons: [
        { text: this.transloco.translate('pages.offlinePin.cancel'), role: 'cancel' },
        { text: confirmText, role: 'confirm' }
      ]
    });
    await alert.present();
    const result = await alert.onDidDismiss();
    return result.role === 'confirm' ? (result.data?.values ?? {}) : null;
  }
}
