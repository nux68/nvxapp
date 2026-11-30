/*
 Trascinamento del personaggio dell'assistente: logica pura (senza DOM) per poterla provare.
 - clic vero o trascinamento: sotto DragThresholdPx di spostamento e' un clic (accende/spegne l'assistente), oltre e' un trascinamento
 - posizione sempre dentro la finestra (anche al ridimensionamento e alla rotazione)
 - posizione ricordata per utente nel browser, come proporzione della finestra (cosi' resta sensata ruotando lo schermo)
*/

export const DragThresholdPx = 5;
/** lato del tondo */
export const AvatarSizePx = 68;
/** margine dal bordo e distanza dal FAB nella posizione iniziale */
export const EdgeMarginPx = 16;
const FabSizePx = 52;
const FabGapPx = 12;

export interface Point { x: number; y: number; }

/** tiene il tondo dentro la finestra */
export function clampPosition(p: Point, viewportW: number, viewportH: number, size: number = AvatarSizePx): Point {
  const maxX = Math.max(0, viewportW - size);
  const maxY = Math.max(0, viewportH - size);
  return { x: Math.min(maxX, Math.max(0, Math.round(p.x))), y: Math.min(maxY, Math.max(0, Math.round(p.y))) };
}

/** posizione iniziale: in basso a destra, sopra il FAB (stesso asse verticale), senza sovrapporsi */
export function defaultPosition(viewportW: number, viewportH: number, size: number = AvatarSizePx): Point {
  const fabCenterX = viewportW - EdgeMarginPx - FabSizePx / 2;
  const x = fabCenterX - size / 2;
  const y = viewportH - EdgeMarginPx - FabSizePx - FabGapPx - size;
  return clampPosition({ x, y }, viewportW, viewportH, size);
}

/** posizione come proporzione dello spazio disponibile (0-1) e ritorno */
export function toRatio(p: Point, viewportW: number, viewportH: number, size: number = AvatarSizePx): Point {
  const maxX = Math.max(1, viewportW - size);
  const maxY = Math.max(1, viewportH - size);
  return { x: p.x / maxX, y: p.y / maxY };
}

export function fromRatio(r: Point, viewportW: number, viewportH: number, size: number = AvatarSizePx): Point {
  return clampPosition({ x: r.x * (viewportW - size), y: r.y * (viewportH - size) }, viewportW, viewportH, size);
}

/** gesto con il puntatore: distingue il clic dal trascinamento */
export class DragGesture {
  private start: Point | null = null;
  private origin: Point = { x: 0, y: 0 };
  private _dragging = false;

  /** il gesto e' diventato un trascinamento (oltre la soglia) */
  public get dragging(): boolean { return this._dragging; }

  down(pointer: Point, currentPosition: Point): void {
    this.start = pointer;
    this.origin = currentPosition;
    this._dragging = false;
  }

  /** nuova posizione se si sta trascinando, altrimenti null (ancora un possibile clic) */
  move(pointer: Point): Point | null {
    if (!this.start) return null;
    const dx = pointer.x - this.start.x;
    const dy = pointer.y - this.start.y;
    if (!this._dragging && Math.hypot(dx, dy) <= DragThresholdPx) return null;
    this._dragging = true;
    return { x: this.origin.x + dx, y: this.origin.y + dy };
  }

  /** fine del gesto: vero se era un trascinamento (il clic che segue non deve accendere/spegnere l'assistente) */
  up(): boolean {
    const wasDrag = this._dragging;
    this.start = null;
    this._dragging = false;
    return wasDrag;
  }
}

const KeyPrefix = 'nvx-assistant-pos:';

/** chiave dell'utente che ha fatto il login (non l'impersonato): la posizione e' sua */
export function positionUserKey(userNavigation: { userCronology: { userData?: { id?: unknown } }[] | null }): string {
  return String(userNavigation.userCronology?.[0]?.userData?.id ?? 'anon');
}

/** posizione ricordata per l'utente (null = nessuna, o localStorage non disponibile) */
export function loadStoredRatio(userKey: string): Point | null {
  try {
    const raw = localStorage.getItem(KeyPrefix + userKey);
    if (!raw) return null;
    const v = JSON.parse(raw);
    return Number.isFinite(v?.x) && Number.isFinite(v?.y) ? { x: Math.min(1, Math.max(0, v.x)), y: Math.min(1, Math.max(0, v.y)) } : null;
  } catch { return null; }
}

export function saveStoredRatio(userKey: string, ratio: Point | null): void {
  try {
    if (ratio) localStorage.setItem(KeyPrefix + userKey, JSON.stringify(ratio));
    else localStorage.removeItem(KeyPrefix + userKey);
  } catch { }
}

/** passo dello spostamento da tastiera (Alt + frecce) */
export const KeyStepPx = 16;

/** spostamento da tastiera: Alt + freccia sposta di KeyStepPx (Maiusc: il triplo); null = tasto non gestito */
export function moveByKey(p: Point, key: string, shift: boolean, viewportW: number, viewportH: number, size: number = AvatarSizePx): Point | null {
  const step = shift ? KeyStepPx * 3 : KeyStepPx;
  const d = key === 'ArrowLeft' ? { x: -step, y: 0 } : key === 'ArrowRight' ? { x: step, y: 0 }
          : key === 'ArrowUp' ? { x: 0, y: -step } : key === 'ArrowDown' ? { x: 0, y: step } : null;
  return d ? clampPosition({ x: p.x + d.x, y: p.y + d.y }, viewportW, viewportH, size) : null;
}

export interface NoticePlacement { left: number; width: number; top?: number; bottom?: number; }

const NoticeMaxWidthPx = 460;
const NoticeGapPx = 8;
const NoticeEdgePx = 12;

/**
 * posizione del riquadro del testo dettato vicino al personaggio, verso l'interno dello schermo:
 * sopra il personaggio se questo sta nella meta' bassa della finestra, sotto se sta in quella alta;
 * orizzontalmente centrato sul personaggio e tenuto dentro la finestra.
 */
export function noticePlacement(avatar: { x: number; y: number; size: number }, viewportW: number, viewportH: number): NoticePlacement {
  const width = Math.max(0, Math.min(NoticeMaxWidthPx, viewportW - NoticeEdgePx * 2));
  const centerX = avatar.x + avatar.size / 2;
  const left = Math.min(Math.max(NoticeEdgePx, Math.round(centerX - width / 2)), Math.max(NoticeEdgePx, viewportW - width - NoticeEdgePx));
  const lower = avatar.y + avatar.size / 2 > viewportH / 2;
  return lower
    ? { left, width, bottom: Math.max(NoticeEdgePx, viewportH - avatar.y + NoticeGapPx) }
    : { left, width, top: Math.min(avatar.y + avatar.size + NoticeGapPx, Math.max(NoticeEdgePx, viewportH - NoticeEdgePx)) };
}
