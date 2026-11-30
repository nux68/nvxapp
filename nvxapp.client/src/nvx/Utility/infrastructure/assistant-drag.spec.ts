import {
  AvatarSizePx, DragGesture, DragThresholdPx, KeyStepPx, clampPosition, defaultPosition, fromRatio, loadStoredRatio, moveByKey, noticePlacement, saveStoredRatio, toRatio
} from './assistant-drag';

describe('assistant-drag: clic o trascinamento', () => {
  it('uno spostamento entro la soglia e\' un clic: non sposta e non e\' trascinamento', () => {
    const g = new DragGesture();
    g.down({ x: 100, y: 100 }, { x: 50, y: 60 });
    expect(g.move({ x: 100 + DragThresholdPx, y: 100 })).toBeNull();
    expect(g.up()).toBeFalse();
  });

  it('oltre la soglia e\' un trascinamento: la posizione segue il puntatore', () => {
    const g = new DragGesture();
    g.down({ x: 100, y: 100 }, { x: 50, y: 60 });
    expect(g.move({ x: 130, y: 90 })).toEqual({ x: 80, y: 50 });
    expect(g.dragging).toBeTrue();
    // tornando vicino al punto di partenza resta trascinamento (non diventa un clic)
    expect(g.move({ x: 101, y: 100 })).toEqual({ x: 51, y: 60 });
    expect(g.up()).toBeTrue();
    expect(g.dragging).toBeFalse();
  });

  it('senza pressione i movimenti non fanno nulla', () => {
    const g = new DragGesture();
    expect(g.move({ x: 10, y: 10 })).toBeNull();
    expect(g.up()).toBeFalse();
  });
});

describe('assistant-drag: limiti nella finestra', () => {
  it('il tondo non esce mai dalla finestra', () => {
    expect(clampPosition({ x: -30, y: -5 }, 1000, 700)).toEqual({ x: 0, y: 0 });
    expect(clampPosition({ x: 5000, y: 5000 }, 1000, 700)).toEqual({ x: 1000 - AvatarSizePx, y: 700 - AvatarSizePx });
    expect(clampPosition({ x: 300, y: 200 }, 1000, 700)).toEqual({ x: 300, y: 200 });
  });

  it('finestra piu\' piccola del tondo: resta a 0', () => {
    expect(clampPosition({ x: 40, y: 40 }, 50, 50)).toEqual({ x: 0, y: 0 });
  });

  it('posizione iniziale: sopra il FAB, a destra, senza sovrapporsi', () => {
    const w = 1200, h = 800;
    const p = defaultPosition(w, h);
    // il FAB sta in basso a destra (margine 16, lato 52): il tondo finisce sopra
    expect(p.y + AvatarSizePx).toBeLessThanOrEqual(h - 16 - 52);
    expect(p.x + AvatarSizePx).toBeLessThanOrEqual(w);
    expect(p.x).toBeGreaterThan(w - 120);
  });

  it('con la rotazione la posizione ricordata (proporzione) resta dentro', () => {
    const ratio = toRatio({ x: 900, y: 600 }, 1000, 700);
    const rotated = fromRatio(ratio, 700, 1000);
    expect(rotated.x).toBeLessThanOrEqual(700 - AvatarSizePx);
    expect(rotated.y).toBeLessThanOrEqual(1000 - AvatarSizePx);
    expect(rotated.x).toBeGreaterThan(0);
  });
});

describe('assistant-drag: posizione ricordata per utente', () => {
  beforeEach(() => { localStorage.removeItem('nvx-assistant-pos:u1'); localStorage.removeItem('nvx-assistant-pos:u2'); });
  afterEach(() => { localStorage.removeItem('nvx-assistant-pos:u1'); localStorage.removeItem('nvx-assistant-pos:u2'); });

  it('si salva e si rilegge per lo stesso utente, non per un altro', () => {
    saveStoredRatio('u1', { x: 0.25, y: 0.75 });
    expect(loadStoredRatio('u1')).toEqual({ x: 0.25, y: 0.75 });
    expect(loadStoredRatio('u2')).toBeNull();
  });

  it('il ripristino cancella la scelta', () => {
    saveStoredRatio('u1', { x: 0.5, y: 0.5 });
    saveStoredRatio('u1', null);
    expect(loadStoredRatio('u1')).toBeNull();
  });

  it('valori rovinati o fuori scala non fanno danni', () => {
    localStorage.setItem('nvx-assistant-pos:u1', 'non json');
    expect(loadStoredRatio('u1')).toBeNull();
    localStorage.setItem('nvx-assistant-pos:u1', JSON.stringify({ x: 7, y: -3 }));
    expect(loadStoredRatio('u1')).toEqual({ x: 1, y: 0 });
  });

  it('localStorage non disponibile: nessun errore', () => {
    const spy = spyOn(Storage.prototype, 'getItem').and.throwError('bloccato');
    expect(loadStoredRatio('u1')).toBeNull();
    spy.and.stub();
    spyOn(Storage.prototype, 'setItem').and.throwError('bloccato');
    expect(() => saveStoredRatio('u1', { x: 0, y: 0 })).not.toThrow();
  });
});

describe('assistant-drag: tastiera', () => {
  it('Alt + freccia sposta di un passo, Maiusc il triplo, sempre dentro la finestra', () => {
    expect(moveByKey({ x: 100, y: 100 }, 'ArrowLeft', false, 1000, 700)).toEqual({ x: 100 - KeyStepPx, y: 100 });
    expect(moveByKey({ x: 100, y: 100 }, 'ArrowDown', true, 1000, 700)).toEqual({ x: 100, y: 100 + KeyStepPx * 3 });
    expect(moveByKey({ x: 2, y: 2 }, 'ArrowUp', false, 1000, 700)).toEqual({ x: 2, y: 0 });
    expect(moveByKey({ x: 2, y: 2 }, 'a', false, 1000, 700)).toBeNull();
  });
});

describe('assistant-drag: riquadro del testo dettato vicino al personaggio', () => {
  it('personaggio in basso: il riquadro si apre sopra, dentro la finestra', () => {
    const p = noticePlacement({ x: 900, y: 600, size: AvatarSizePx }, 1000, 700);
    expect(p.bottom).toBe(700 - 600 + 8);
    expect(p.top).toBeUndefined();
    expect(p.left + p.width).toBeLessThanOrEqual(1000 - 12);
    expect(p.left).toBeGreaterThanOrEqual(12);
  });

  it('personaggio in alto: il riquadro si apre sotto', () => {
    const p = noticePlacement({ x: 20, y: 20, size: AvatarSizePx }, 1000, 700);
    expect(p.top).toBe(20 + AvatarSizePx + 8);
    expect(p.bottom).toBeUndefined();
    expect(p.left).toBe(12);
  });

  it('schermo stretto: il riquadro occupa la larghezza meno i margini', () => {
    const p = noticePlacement({ x: 100, y: 300, size: AvatarSizePx }, 360, 700);
    expect(p.width).toBe(360 - 24);
    expect(p.left).toBe(12);
  });
});
