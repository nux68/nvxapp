import { Pipe, PipeTransform } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TranslocoPipe } from '@jsverse/transloco';
import { BehaviorSubject } from 'rxjs';
import { AssistantWidgetComponent } from './assistant-widget.component';
import { AuthService } from '../../../../Utility/infrastructure/auth.service';
import { ChatPreferenceService } from '../../../../ClientServer-Service/Infrastructure/ChatPreference/chat-preference.service';
import { ChatPreferenceStateService } from '../../../../Utility/infrastructure/chat-preference-state.service';
import { ModalitaChatVoce } from '../../../../ClientServer-Service/Infrastructure/ChatPreference/Models/chat-preference-model';
import { SpeechOutputService } from '../../../../Utility/infrastructure/speech-output.service';
import { DragThresholdPx } from '../../../../Utility/infrastructure/assistant-drag';

@Pipe({ name: 'transloco', standalone: true })
class FakeTranslocoPipe implements PipeTransform {
  transform(value: string): string { return value; }
}

describe('AssistantWidgetComponent', () => {
  let fixture: ComponentFixture<AssistantWidgetComponent>;
  let state: ChatPreferenceStateService;

  beforeEach(() => {
    try { Object.keys(localStorage).filter(k => k.startsWith('nvx-assistant-pos:')).forEach(k => localStorage.removeItem(k)); } catch { }
    const token$ = new BehaviorSubject<string | null>(null);
    TestBed.configureTestingModule({
      imports: [AssistantWidgetComponent],
      providers: [
        { provide: AuthService, useValue: { Token$: token$.asObservable(), Token: null } },
        { provide: ChatPreferenceService, useValue: { ChatPreferenceGet: () => new BehaviorSubject({ success: true, data: { chatPreference: { modalita: ModalitaChatVoce.ChatVocale } } }) } },
      ]
    }).overrideComponent(AssistantWidgetComponent, { remove: { imports: [TranslocoPipe] }, add: { imports: [FakeTranslocoPipe] } });
    state = TestBed.inject(ChatPreferenceStateService);
    fixture = TestBed.createComponent(AssistantWidgetComponent);
    fixture.detectChanges();
  });

  const button = (): HTMLButtonElement | null => fixture.nativeElement.querySelector('button.nvx-assistant');
  const refresh = () => { fixture.detectChanges(); };

  function pointer(type: string, x: number, y: number) {
    button()!.dispatchEvent(new PointerEvent(type, { clientX: x, clientY: y, pointerId: 1, pointerType: 'mouse', button: 0, bubbles: true }));
  }

  it('il personaggio si vede solo in modalita Assistente', () => {
    const casi: [ModalitaChatVoce, boolean][] = [
      [ModalitaChatVoce.Nessuna, false], [ModalitaChatVoce.Chat, false], [ModalitaChatVoce.ChatVocale, false], [ModalitaChatVoce.Assistente, true]
    ];
    for (const [m, visibile] of casi) {
      state.setMode(m);
      refresh();
      expect(!!button()).withContext('modalita ' + m).toBe(visibile);
    }
  });

  it('un clic accende e spegne l assistente (come il tasto del FAB), parte spento', () => {
    state.setMode(ModalitaChatVoce.Assistente);
    refresh();
    expect(state.assistantActive).toBeFalse();
    expect(button()!.getAttribute('aria-pressed')).toBe('false');
    button()!.click();
    refresh();
    expect(state.assistantActive).toBeTrue();
    expect(button()!.getAttribute('aria-pressed')).toBe('true');
    button()!.click();
    expect(state.assistantActive).toBeFalse();
  });

  it('il trascinamento sposta il personaggio senza accendere l assistente; sotto la soglia e un clic', () => {
    state.setMode(ModalitaChatVoce.Assistente);
    refresh();
    const prima = { ...fixture.componentInstance.pos! };

    // piccolo spostamento: clic
    pointer('pointerdown', 100, 100);
    pointer('pointermove', 100 + DragThresholdPx, 100);
    pointer('pointerup', 100 + DragThresholdPx, 100);
    button()!.click();
    expect(state.assistantActive).toBeTrue();
    expect(fixture.componentInstance.pos).toEqual(prima);
    state.setAssistantActive(false);

    // trascinamento: sposta, non accende
    pointer('pointerdown', 100, 100);
    pointer('pointermove', 60, 70);
    pointer('pointerup', 60, 70);
    button()!.click(); // il clic dopo il rilascio e ignorato
    expect(state.assistantActive).toBeFalse();
    expect(fixture.componentInstance.pos).toEqual({ x: Math.max(0, prima.x - 40), y: Math.max(0, prima.y - 30) });
  });

  it('la posizione resta dentro la finestra e si ricorda', () => {
    state.setMode(ModalitaChatVoce.Assistente);
    refresh();
    pointer('pointerdown', 100, 100);
    pointer('pointermove', -5000, -5000);
    pointer('pointerup', -5000, -5000);
    expect(fixture.componentInstance.pos).toEqual({ x: 0, y: 0 });
    expect(Object.keys(localStorage).some(k => k.startsWith('nvx-assistant-pos:'))).toBeTrue();
  });

  it('Alt + freccia sposta, senza Alt no', () => {
    state.setMode(ModalitaChatVoce.Assistente);
    refresh();
    const prima = { ...fixture.componentInstance.pos! };
    button()!.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft', bubbles: true }));
    expect(fixture.componentInstance.pos).toEqual(prima);
    button()!.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft', altKey: true, bubbles: true }));
    expect(fixture.componentInstance.pos!.x).toBe(prima.x - 16);
  });

  it('lo stato del personaggio: a riposo da spento, in ascolto da acceso, pensa se la chat e in corso', () => {
    state.setMode(ModalitaChatVoce.Assistente);
    expect(fixture.componentInstance.avatarState).toBe('off');
    state.setAssistantActive(true);
    expect(fixture.componentInstance.avatarState).toBe('listening');
    fixture.componentInstance.thinking = true;
    expect(fixture.componentInstance.avatarState).toBe('thinking');
  });
  it('mentre l assistente parla un clic interrompe la voce senza spegnerlo; poi il clic lo spegne', () => {
    state.setMode(ModalitaChatVoce.Assistente);
    state.setAssistantActive(true);
    refresh();
    const out = TestBed.inject(SpeechOutputService);
    const parla = spyOnProperty(out, 'isSpeaking').and.returnValue(true);
    const cancel = spyOn(out, 'cancel');
    button()!.click();
    expect(cancel).toHaveBeenCalledTimes(1);
    expect(state.assistantActive).toBeTrue();
    parla.and.returnValue(false);
    button()!.click();
    expect(state.assistantActive).toBeFalse();
  });
  it('anello di avanzamento attorno al personaggio solo mentre il conto alla rovescia e attivo', () => {
    state.setMode(ModalitaChatVoce.Assistente);
    refresh();
    expect(fixture.nativeElement.querySelector('.nvx-assistant-ring')).toBeNull();
    fixture.componentRef.setInput('countdown', 0.25);
    refresh();
    const bar = fixture.nativeElement.querySelector('.nvx-assistant-ring-bar') as SVGCircleElement;
    expect(bar).not.toBeNull();
    const c = fixture.componentInstance.ringCircumference;
    expect(Number(bar.getAttribute('stroke-dashoffset'))).toBeCloseTo(c * 0.75, 3);   // resta un quarto: l anello e pieno al 25%
    fixture.componentRef.setInput('countdown', null);
    refresh();
    expect(fixture.nativeElement.querySelector('.nvx-assistant-ring')).toBeNull();
  });
});
