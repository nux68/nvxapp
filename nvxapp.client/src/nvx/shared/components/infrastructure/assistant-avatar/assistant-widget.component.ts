import { ChangeDetectionStrategy, ChangeDetectorRef, Component, ElementRef, HostListener, OnDestroy, OnInit, Output, EventEmitter, Input, inject } from '@angular/core';
import { IS_BROWSER } from '../../../../Utility/infrastructure/platform';
import { TranslocoPipe } from '@jsverse/transloco';
import { Subscription, merge } from 'rxjs';
import { AssistantAvatarComponent, AssistantAvatarState } from './assistant-avatar.component';
import { ChatPreferenceStateService } from '../../../../Utility/infrastructure/chat-preference-state.service';
import { SpeechOutputService } from '../../../../Utility/infrastructure/speech-output.service';
import { UserNavigationService } from '../../../../Utility/infrastructure/user-navigation.service';
import {
  AvatarSizePx, DragGesture, Point, clampPosition, defaultPosition, fromRatio, loadStoredRatio, moveByKey, positionUserKey, saveStoredRatio, toRatio
} from '../../../../Utility/infrastructure/assistant-drag';

/*
 Personaggio dell'assistente (passo 2 del percorso "Chat e voce"), visibile solo in modalita' "Assistente".
 - Un clic (o Invio/Spazio) fa la stessa cosa del tasto dell'assistente nel FAB: ChatPreferenceStateService.toggleAssistant().
   Mentre l'assistente parla un clic ne interrompe la voce (invece di spegnerlo).
   Lo stato acceso/spento e la sincronia con i comandi vocali stanno in FabMenuComponent, che usa gli stessi oggetti
   dei comandi vocali (SpeechService, bozza con il pulsante Invia, protezione dall'eco).
 - Spostabile: trascinamento con mouse e touch (soglia di 5 px tra clic e trascinamento), Alt + frecce da tastiera;
   sempre dentro la finestra; posizione ricordata per utente nel browser; all'inizio sopra il FAB, senza coprirlo.
 - position (output): posizione e lato del tondo, perche' il riquadro del testo dettato si apra vicino al personaggio.
*/
@Component({
  selector: 'app-assistant-widget',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AssistantAvatarComponent, TranslocoPipe],
  template: `
    @if (chatPreference.showAssistantToggle && pos) {
      <button type="button" class="nvx-assistant"
              [class.nvx-assistant-on]="chatPreference.assistantActive" [class.nvx-assistant-dragging]="dragging"
              [style.left.px]="pos.x" [style.top.px]="pos.y" [style.width.px]="size" [style.height.px]="size"
              [attr.aria-pressed]="chatPreference.assistantActive"
              [attr.aria-label]="(chatPreference.assistantActive ? 'components.fabMenu.assistantOn' : 'components.fabMenu.assistantOff') | transloco"
              [title]="((chatPreference.assistantActive ? 'components.fabMenu.assistantOn' : 'components.fabMenu.assistantOff') | transloco) + ' - ' + ('components.fabMenu.assistantMoveHint' | transloco)"
              aria-keyshortcuts="Alt+ArrowLeft Alt+ArrowRight Alt+ArrowUp Alt+ArrowDown"
              (pointerdown)="onPointerDown($event)" (pointermove)="onPointerMove($event)"
              (pointerup)="onPointerUp($event)" (pointercancel)="onPointerUp($event)"
              (click)="onClick($event)" (keydown)="onKeyDown($event)">
        <app-assistant-avatar [state]="avatarState" />
        <!-- anello di avanzamento dell'invio automatico: si svuota mentre scorre l'attesa -->
        @if (countdown !== null) {
          <svg class="nvx-assistant-ring" viewBox="0 0 100 100" aria-hidden="true" focusable="false">
            <circle class="nvx-assistant-ring-track" cx="50" cy="50" [attr.r]="ringRadius" />
            <circle class="nvx-assistant-ring-bar" cx="50" cy="50" [attr.r]="ringRadius" transform="rotate(-90 50 50)"
                    [attr.stroke-dasharray]="ringCircumference" [attr.stroke-dashoffset]="ringCircumference * (1 - countdown)" />
          </svg>
        }
      </button>
    }
  `,
  styles: [`
    .nvx-assistant {
      position: fixed;
      z-index: 20000;               /* sopra il contenuto, sotto la modale della chat e il riquadro del testo dettato (30000) */
      padding: 0;
      border: 0;
      border-radius: 50%;
      background: transparent;      /* sfondo trasparente: si vede solo il personaggio (richiesta dell'utente) */
      box-shadow: none;
      cursor: grab;
      touch-action: none;           /* il trascinamento col dito non fa scorrere la pagina */
      user-select: none;
      -webkit-user-select: none;
      transition: filter .2s ease;
    }
    .nvx-assistant-ring { position: absolute; inset: -8px; width: calc(100% + 16px); height: calc(100% + 16px); pointer-events: none; overflow: visible; }
    .nvx-assistant-ring circle { fill: none; stroke-width: 5; }
    .nvx-assistant-ring-track { stroke: rgba(var(--ion-color-primary-rgb), 0.22); }
    .nvx-assistant-ring-bar { stroke: var(--ion-color-primary); stroke-linecap: round; }
    .nvx-assistant:focus-visible { outline: 3px solid var(--ion-color-primary); outline-offset: 3px; }
    /* acceso: alone verde attorno alla sagoma del personaggio (non un disco) */
    .nvx-assistant.nvx-assistant-on { filter: drop-shadow(0 0 4px var(--ion-color-success)) drop-shadow(0 0 2px var(--ion-color-success)); }
    .nvx-assistant.nvx-assistant-dragging { cursor: grabbing; }
    @media (prefers-reduced-motion: reduce) { .nvx-assistant { transition: none; } }
  `]
})
export class AssistantWidgetComponent implements OnInit, OnDestroy {
  public readonly chatPreference = inject(ChatPreferenceStateService);
  private readonly speechOutput = inject(SpeechOutputService);
  private readonly userNavigation = inject(UserNavigationService);
  private readonly cdRef = inject(ChangeDetectorRef);
  private readonly host = inject(ElementRef<HTMLElement>);

  /** l'assistente sta aspettando la risposta del motore (chat in corso): il personaggio "pensa" */
  @Input() thinking = false;

  /** quota di attesa rimasta dell'invio automatico (1 -> 0): l'anello attorno al personaggio; null = nessun conto alla rovescia */
  @Input() countdown: number | null = null;

  public readonly ringRadius = 46;
  public readonly ringCircumference = 2 * Math.PI * 46;

  /** posizione e lato del tondo (null = non visibile) */
  @Output() positionChange = new EventEmitter<{ x: number; y: number; size: number } | null>();

  public readonly size = AvatarSizePx;
  public pos: Point | null = null;
  public dragging = false;

  private readonly gesture = new DragGesture();
  private suppressClick = false;
  private subs = new Subscription();

  get avatarState(): AssistantAvatarState {
    if (!this.chatPreference.assistantActive) return 'off';
    if (this.speechOutput.isSpeaking) return 'speaking';
    if (this.thinking) return 'thinking';
    return 'listening';
  }

  ngOnInit(): void {
    this.pos = this.initialPosition();
    this.emit();
    // la posizione ricordata e' dell'utente del login: quando la cronologia utenti si aggiorna si rilegge
    this.subs.add(this.userNavigation.userCronology$.subscribe(() => {
      this.pos = this.initialPosition();
      this.emit();
      this.cdRef.markForCheck();
    }));
    this.subs.add(merge(this.chatPreference.mode$, this.chatPreference.assistantActive$, this.speechOutput.Speaking$).subscribe(() => {
      this.emit();
      this.cdRef.markForCheck();
    }));
  }

  ngOnDestroy(): void {
    this.subs.unsubscribe();
  }

  // ---- posizione -------------------------------------------------------------------------------

  private viewport(): { w: number; h: number } {
    if (!IS_BROWSER) return { w: 1280, h: 800 }; // prerender (fase F3 SEO): dimensioni di riferimento
    return { w: window.innerWidth, h: window.innerHeight };
  }

  private userKey(): string {
    return positionUserKey(this.userNavigation as any);
  }

  private initialPosition(): Point {
    const { w, h } = this.viewport();
    const stored = loadStoredRatio(this.userKey());
    return stored ? fromRatio(stored, w, h) : defaultPosition(w, h);
  }

  private emit(): void {
    this.positionChange.emit(this.chatPreference.showAssistantToggle && this.pos ? { x: this.pos.x, y: this.pos.y, size: this.size } : null);
  }

  private moveTo(p: Point, save: boolean): void {
    const { w, h } = this.viewport();
    this.pos = clampPosition(p, w, h);
    if (save) saveStoredRatio(this.userKey(), toRatio(this.pos, w, h));
    this.emit();
    this.cdRef.markForCheck();
  }

  // la finestra cambia (ridimensionamento, rotazione): il tondo resta dentro
  @HostListener('window:resize')
  onResize(): void {
    if (this.pos) this.moveTo(this.pos, false);
  }

  // ---- gesti -----------------------------------------------------------------------------------

  onPointerDown(e: PointerEvent): void {
    if (!this.pos || (e.pointerType === 'mouse' && e.button !== 0)) return;
    this.gesture.down({ x: e.clientX, y: e.clientY }, this.pos);
    try { (e.currentTarget as HTMLElement).setPointerCapture(e.pointerId); } catch { }
  }

  onPointerMove(e: PointerEvent): void {
    const p = this.gesture.move({ x: e.clientX, y: e.clientY });
    if (!p) return;
    if (!this.dragging) { this.dragging = true; }
    this.moveTo(p, false);
  }

  onPointerUp(e: PointerEvent): void {
    try { (e.currentTarget as HTMLElement).releasePointerCapture(e.pointerId); } catch { }
    const wasDrag = this.gesture.up();
    this.dragging = false;
    if (wasDrag) {
      this.suppressClick = true;            // il clic che segue il rilascio non deve accendere/spegnere
      setTimeout(() => this.suppressClick = false, 0);
      if (this.pos) this.moveTo(this.pos, true);
    }
    this.cdRef.markForCheck();
  }

  onClick(e: Event): void {
    if (this.suppressClick) { e.preventDefault(); return; }
    // l'assistente sta parlando: il clic interrompe la voce (a voce non si distingue dall'eco); il microfono riapre dopo il margine
    if (this.chatPreference.assistantActive && this.speechOutput.isSpeaking) {
      this.speechOutput.cancel();
      return;
    }
    this.chatPreference.toggleAssistant();
  }

  onKeyDown(e: KeyboardEvent): void {
    if (!e.altKey || !this.pos) return;
    const { w, h } = this.viewport();
    const p = moveByKey(this.pos, e.key, e.shiftKey, w, h);
    if (!p) return;
    e.preventDefault();
    this.moveTo(p, true);
  }
}
