import { Component, computed, input, output, signal } from '@angular/core';
import type { StrokePoint, WritingView } from '../api-contracts';

const size = 1000;
const step = 50;
const maxPoints = 200;
const maxStrokes = 40;

let pads = 0;

const clamp = (n: number) => Math.min(size, Math.max(0, Math.round(n)));
const line = (points: StrokePoint[]) => points.map((p) => `${p.x},${p.y}`).join(' ');

// Records strokes; the server judges them. A stroke can be drawn, tapped point by point, or steered with the keyboard.
@Component({
  selector: 'lf-stroke-pad',
  template: `
    <div class="stroke-pad">
      @if (task().reading; as reading) {
        <p><span class="muted">Reading:</span> {{ reading }}</p>
      }
      @if (task().character; as character) {
        <p class="stroke-model">
          <span class="muted">Copy this:</span> <b [lang]="task().language">{{ character }}</b>
        </p>
      }
      <svg
        #pad
        viewBox="0 0 1000 1000"
        role="application"
        aria-label="Writing square"
        [attr.aria-describedby]="helpId"
        [attr.tabindex]="disabled() ? -1 : 0"
        [attr.aria-disabled]="disabled()"
        [class.disabled]="disabled()"
        (pointerdown)="down($event, pad)"
        (pointermove)="track($event, pad)"
        (pointerup)="up($event, pad)"
        (pointercancel)="trace.set([])"
        (keydown)="key($event)"
      >
        <path class="stroke-guide" d="M500 0V1000M0 500H1000" />
        @for (stroke of strokes(); track $index) {
          <polyline [attr.points]="points(stroke)" />
          <text [attr.x]="stroke[0].x" [attr.y]="stroke[0].y" dx="-45" dy="-12">
            {{ $index + 1 }}
          </text>
        }
        @if (open().length) {
          <polyline class="stroke-open" [attr.points]="points(open())" />
        }
        @if (trace().length) {
          <polyline class="stroke-open" [attr.points]="points(trace())" />
        }
        @if (!disabled()) {
          <circle
            class="stroke-cursor"
            [attr.cx]="cursor().x"
            [attr.cy]="cursor().y"
            [attr.r]="open().length ? 22 : 14"
          />
        }
      </svg>
      <p [id]="helpId" class="muted small">
        Draw each stroke, or tap its points and choose End stroke. With a keyboard, move with the
        arrow keys (hold Shift for small steps), press Space to put the pen down and again to lift
        it, and press Escape to drop the stroke.
      </p>
      <div class="row stroke-actions">
        <button
          type="button"
          class="button secondary"
          [disabled]="disabled() || open().length < 2"
          (click)="finish()"
        >
          End stroke
        </button>
        <button
          type="button"
          class="button secondary"
          [disabled]="disabled() || (!strokes().length && !open().length)"
          (click)="undo()"
        >
          Undo
        </button>
        <button
          type="button"
          class="text-button"
          [disabled]="disabled() || (!strokes().length && !open().length)"
          (click)="clear()"
        >
          Clear
        </button>
        <span class="muted small">{{ count() }}</span>
      </div>
      <p class="sr-only" aria-live="polite">{{ announcement() }}</p>
    </div>
  `,
})
export class StrokePad {
  readonly task = input.required<WritingView>();
  readonly strokes = input.required<StrokePoint[][]>();
  readonly disabled = input(false);
  readonly changed = output<StrokePoint[][]>();
  // A lesson can hold several squares.
  protected readonly helpId = `stroke-help-${pads++}`;
  protected readonly points = line;
  /** A stroke being tapped or steered. */
  protected readonly open = signal<StrokePoint[]>([]);
  /** The path under a pressed pointer. */
  protected readonly trace = signal<StrokePoint[]>([]);
  protected readonly cursor = signal<StrokePoint>({ x: 500, y: 500 });
  protected readonly announcement = signal('');
  protected readonly count = computed(() => {
    const n = this.strokes().length;
    return n === 1 ? '1 stroke' : `${n} strokes`;
  });

  private at(event: PointerEvent, pad: Element): StrokePoint {
    const box = pad.getBoundingClientRect();
    return {
      x: clamp(((event.clientX - box.left) / (box.width || 1)) * size),
      y: clamp(((event.clientY - box.top) / (box.height || 1)) * size),
    };
  }
  protected down(event: PointerEvent, pad: Element) {
    if (this.disabled() || !event.isPrimary || event.button !== 0) return;
    pad.setPointerCapture?.(event.pointerId);
    this.trace.set([this.at(event, pad)]);
  }
  protected track(event: PointerEvent, pad: Element) {
    const trace = this.trace();
    if (!trace.length || !event.isPrimary) return;
    const p = this.at(event, pad);
    const last = trace[trace.length - 1];
    if (Math.hypot(p.x - last.x, p.y - last.y) >= 8) this.trace.set([...trace, p]);
  }
  protected up(event: PointerEvent, pad: Element) {
    if (!this.trace().length || !event.isPrimary) return;
    this.track(event, pad);
    const trace = this.trace();
    this.trace.set([]);
    const [first] = trace;
    if (trace.some((p) => Math.hypot(p.x - first.x, p.y - first.y) > 30)) {
      this.open.set([]);
      this.commit(trace);
    } else {
      this.cursor.set(first);
      this.extend(first);
    }
  }
  protected key(event: KeyboardEvent) {
    if (this.disabled()) return;
    const by = event.shiftKey ? step / 5 : step;
    const moves: Record<string, [number, number]> = {
      ArrowLeft: [-by, 0],
      ArrowRight: [by, 0],
      ArrowUp: [0, -by],
      ArrowDown: [0, by],
    };
    const move = moves[event.key];
    if (move) {
      const from = this.cursor();
      const to = { x: clamp(from.x + move[0]), y: clamp(from.y + move[1]) };
      this.cursor.set(to);
      if (this.open().length) this.extend(to);
      this.announcement.set(`${to.x / 10}% across, ${to.y / 10}% down`);
    } else if (event.key === ' ' || event.key === 'Enter') {
      if (this.open().length) this.finish();
      else {
        this.open.set([this.cursor()]);
        this.announcement.set('Pen down');
      }
    } else if (event.key === 'Escape' && this.open().length) {
      this.open.set([]);
      this.announcement.set('Stroke dropped');
    } else return;
    event.preventDefault();
  }
  private extend(p: StrokePoint) {
    const open = this.open();
    const last = open[open.length - 1];
    if (last && last.x === p.x && last.y === p.y) return;
    if (open.length < maxPoints) this.open.set([...open, p]);
  }
  protected finish() {
    const open = this.open();
    this.open.set([]);
    if (open.length < 2) this.announcement.set('Pen up. That stroke had no length.');
    else this.commit(open);
  }
  private commit(stroke: StrokePoint[]) {
    if (this.strokes().length >= maxStrokes) return;
    // Long strokes are thinned evenly; both ends stay where they were.
    const count = Math.min(stroke.length, maxPoints);
    const thinned = Array.from(
      { length: count },
      (_, i) => stroke[Math.round((i * (stroke.length - 1)) / (count - 1))],
    );
    const strokes = [...this.strokes(), thinned];
    this.changed.emit(strokes);
    this.announcement.set(`Stroke ${strokes.length} finished`);
  }
  protected undo() {
    if (this.open().length) this.open.set([]);
    else this.changed.emit(this.strokes().slice(0, -1));
    this.announcement.set('Last stroke removed');
  }
  protected clear() {
    this.open.set([]);
    this.changed.emit([]);
    this.announcement.set('Square cleared');
  }
}
