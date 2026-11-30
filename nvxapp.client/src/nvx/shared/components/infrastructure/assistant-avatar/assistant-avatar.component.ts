import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** stato del personaggio: spento (a riposo, "dorme"), in ascolto, pensa (attende la risposta), parla */
export type AssistantAvatarState = 'off' | 'listening' | 'thinking' | 'speaking';

/*
 Personaggio dell'assistente (originale, disegnato in SVG): una goccia tonda con una fogliolina in testa, occhi grandi e guance.
 Solo disegno: lo stato arriva da fuori (AssistantWidgetComponent). Da spento e' grigio e ha gli occhi chiusi.
 Movimento ridotto (prefers-reduced-motion): niente animazioni, cambia solo l'espressione.
*/
@Component({
  selector: 'app-assistant-avatar',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <svg viewBox="0 0 200 200" xmlns="http://www.w3.org/2000/svg" aria-hidden="true" focusable="false" [class]="'av av-' + state()">
      <ellipse class="av-shadow" cx="100" cy="186" rx="52" ry="7" />
      <g class="av-breathe">
        <path class="av-stem" d="M100 46 C100 34 98 28 94 22" />
        <path class="av-leaf" d="M94 22 C80 14 72 22 74 32 C86 34 92 30 94 22 Z" />
        <path class="av-body" d="M100 40 C150 40 180 76 180 116 C180 156 146 176 100 176 C54 176 20 156 20 116 C20 76 50 40 100 40 Z" />
        <ellipse class="av-shine" cx="64" cy="70" rx="18" ry="9" transform="rotate(-28 64 70)" />

        @if (state() === 'listening') {
          <path class="av-ear" d="M10 96 C4 112 4 128 10 142" />
          <path class="av-ear" d="M190 96 C196 112 196 128 190 142" />
        }

        @if (state() === 'off') {
          <!-- occhi chiusi -->
          <path class="av-eye-closed" d="M54 106 Q72 120 90 106" />
          <path class="av-eye-closed" d="M110 106 Q128 120 146 106" />
          <path class="av-z" d="M150 56 h16 l-16 18 h16" />
        } @else {
          <g class="av-eyes">
            <ellipse class="av-eye" cx="72" cy="102" [attr.rx]="state() === 'listening' ? 19 : 17" [attr.ry]="state() === 'listening' ? 24 : 21" />
            <ellipse class="av-eye" cx="128" cy="102" [attr.rx]="state() === 'listening' ? 19 : 17" [attr.ry]="state() === 'listening' ? 24 : 21" />
            <circle class="av-pupil" [attr.cx]="72 + px()" [attr.cy]="102 + py()" r="8" />
            <circle class="av-pupil" [attr.cx]="128 + px()" [attr.cy]="102 + py()" r="8" />
            <circle class="av-glint" [attr.cx]="75 + px()" [attr.cy]="98 + py()" r="2.6" />
            <circle class="av-glint" [attr.cx]="131 + px()" [attr.cy]="98 + py()" r="2.6" />
          </g>
        }

        <ellipse class="av-cheek" cx="48" cy="134" rx="11" ry="7" />
        <ellipse class="av-cheek" cx="152" cy="134" rx="11" ry="7" />

        @switch (state()) {
          @case ('off') { <path class="av-mouth-line" d="M88 142 Q100 146 112 142" /> }
          @case ('listening') { <ellipse class="av-mouth-fill" cx="100" cy="143" rx="8" ry="6" /> }
          @case ('thinking') { <path class="av-mouth-line" d="M82 144 Q91 136 100 144 T118 144" /> }
          @case ('speaking') { <ellipse class="av-mouth-fill av-talk" cx="100" cy="144" rx="12" ry="9" /> }
        }

        @if (state() === 'thinking') {
          <g class="av-dots">
            <circle cx="150" cy="52" r="4" /><circle cx="164" cy="44" r="5" /><circle cx="180" cy="34" r="6" />
          </g>
        }
      </g>
    </svg>
  `,
  styles: [`
    :host { display: inline-block; line-height: 0; width: 100%; height: 100%; }
    svg { width: 100%; height: 100%; overflow: visible; }
    .av-shadow { fill: rgba(0, 0, 0, .12); }
    .av-body { fill: var(--nvx-avatar-body, #3d7bf0); transition: fill .25s ease; }
    .av-off .av-body { fill: var(--nvx-avatar-off, #9aa3b2); }
    .av-shine { fill: rgba(255, 255, 255, .28); }
    .av-stem { fill: none; stroke: var(--nvx-avatar-leaf, #2f9e63); stroke-width: 5; stroke-linecap: round; }
    .av-leaf { fill: var(--nvx-avatar-leaf, #2f9e63); }
    .av-off .av-stem { stroke: #7d8696; }
    .av-off .av-leaf { fill: #7d8696; }
    .av-eye { fill: #fff; }
    .av-pupil { fill: #14233f; }
    .av-glint { fill: #fff; }
    .av-eye-closed, .av-z, .av-mouth-line { fill: none; stroke: #14233f; stroke-width: 5; stroke-linecap: round; stroke-linejoin: round; }
    .av-z { stroke: #fff; stroke-width: 6; }
    .av-mouth-line { stroke: #fff; }
    .av-mouth-fill { fill: #14233f; }
    .av-cheek { fill: #ff9fb5; opacity: .55; }
    .av-off .av-cheek { opacity: .25; }
    .av-ear { fill: none; stroke: var(--nvx-avatar-body, #3d7bf0); stroke-width: 5; stroke-linecap: round; opacity: .85; }
    .av-dots circle { fill: var(--nvx-avatar-body, #3d7bf0); }

    .av-breathe { transform-box: fill-box; transform-origin: center bottom; animation: av-breathe 4s ease-in-out infinite; }
    .av-off .av-breathe { animation-duration: 7s; }
    .av-listening .av-ear { animation: av-pulse 1.2s ease-in-out infinite; }
    .av-thinking .av-dots circle { animation: av-dot 1.2s ease-in-out infinite; }
    .av-thinking .av-dots circle:nth-child(2) { animation-delay: .2s; }
    .av-thinking .av-dots circle:nth-child(3) { animation-delay: .4s; }
    .av-talk { transform-box: fill-box; transform-origin: center; animation: av-talk .45s ease-in-out infinite; }

    @keyframes av-breathe { 0%, 100% { transform: scale(1, 1); } 50% { transform: scale(1.025, 1.04); } }
    @keyframes av-pulse { 0%, 100% { opacity: .35; } 50% { opacity: 1; } }
    @keyframes av-dot { 0%, 100% { opacity: .25; } 50% { opacity: 1; } }
    @keyframes av-talk { 0%, 100% { transform: scaleY(.45); } 50% { transform: scaleY(1); } }

    @media (prefers-reduced-motion: reduce) {
      .av-breathe, .av-ear, .av-dots circle, .av-talk { animation: none !important; }
      .av-body { transition: none; }
    }
  `]
})
export class AssistantAvatarComponent {
  readonly state = input<AssistantAvatarState>('off');

  protected px(): number { return this.state() === 'thinking' ? 6 : 0; }
  protected py(): number { return this.state() === 'thinking' ? -8 : this.state() === 'speaking' ? 2 : 0; }
}
