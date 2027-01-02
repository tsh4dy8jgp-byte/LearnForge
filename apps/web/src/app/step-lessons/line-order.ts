import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  output,
  signal,
} from '@angular/core';
import type { Answer, InlineResultDto, Question } from '../api-contracts';
import { Icon } from '../icons/icon';

// A program whose lines the learner puts in order. The server judges the order and names the first line that is wrong.
@Component({
  selector: 'lf-line-order',
  imports: [Icon],
  host: { class: 'step-scope' },
  template: `
    <div class="step-two step-order" [style.--row]="wrongAt() < 0 ? 0 : wrongAt() + before()">
      <div class="step-say" aria-live="polite">
        <p class="step-band" [class.quiet]="!verdict()">
          <strong>{{ says().title }}</strong>
        </p>
        <div class="step-text">
          <p>{{ says().text }}</p>
        </div>
      </div>
      <div class="step-code" role="group" aria-label="Your lines">
        @if (question().order?.before; as line) {
          <div class="step-line">
            <code>{{ line }}</code>
          </div>
        }
        @for (line of lines(); track line.id; let i = $index) {
          <div class="step-line" [class.on]="i === wrongAt()">
            <code [style.--indent]="line.indent">{{ line.text }}</code>
            <button
              type="button"
              [id]="'up-' + line.id"
              [disabled]="busy() || i === 0"
              [attr.aria-label]="'Move up: ' + line.text.trim()"
              (click)="move(i, -1)"
            >
              <lf-icon name="arrow-up" />
            </button>
            <button
              type="button"
              [id]="'down-' + line.id"
              [disabled]="busy() || i === lines().length - 1"
              [attr.aria-label]="'Move down: ' + line.text.trim()"
              (click)="move(i, 1)"
            >
              <lf-icon name="arrow-down" />
            </button>
          </div>
        }
      </div>
    </div>
    <p class="sr-only" role="status">{{ moved() }}</p>
    <div class="step-controls">
      <button type="button" class="step-button" [attr.aria-disabled]="busy()" (click)="check()">
        {{ busy() ? 'Checking…' : 'Run it' }}
      </button>
      <strong role="status">{{
        !verdict()
          ? 'Not run yet'
          : verdict()!.fullyCorrect
            ? 'Every line is in its place'
            : 'Not right yet. Look at the yellow line.'
      }}</strong>
    </div>
  `,
})
export class LineOrder {
  readonly question = input.required<Question>();
  readonly result = input<InlineResultDto>();
  readonly busy = input(false);
  readonly run = output<Answer>();
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  protected readonly order = linkedSignal(() => {
    const tried = this.result()?.answer.selected;
    return tried?.length === this.question().options.length
      ? tried
      : this.question().options.map((o) => o.id);
  });
  protected readonly lines = computed(() =>
    this.order().map((id) => {
      const text = this.question().options.find((o) => o.id === id)?.text ?? '';
      return { id, text, indent: text.length - text.trimStart().length };
    }),
  );
  protected readonly before = computed(() => (this.question().order?.before ? 1 : 0));
  /** The verdict belongs to the order that was run, so moving a line puts it away. */
  protected readonly verdict = linkedSignal(() => this.result()?.grade);
  protected readonly wrongAt = computed(
    () => this.verdict()?.details?.findIndex((line) => !line.right) ?? -1,
  );
  protected readonly moved = signal('');
  protected readonly says = computed(() => {
    const verdict = this.verdict();
    if (!verdict)
      return {
        title: 'Your lines',
        text: 'Use the arrows to move a line. Run it when you are ready.',
      };
    if (verdict.fullyCorrect) return { title: 'It works', text: verdict.explanation };
    const wrong = verdict.details?.[this.wrongAt()];
    return { title: wrong?.title ?? 'Not yet', text: wrong?.feedback ?? '' };
  });

  protected check() {
    if (!this.busy()) this.run.emit({ selected: this.order(), slots: {} });
  }
  protected move(from: number, by: 1 | -1) {
    const order = [...this.order()];
    const [id] = order.splice(from, 1);
    order.splice(from + by, 0, id);
    this.order.set(order);
    this.verdict.set(undefined);
    this.moved.set(`Now line ${from + by + 1} of ${order.length}`);
    // Moving a row takes the focus from its button. At either end, the other arrow is the one that still works.
    afterNextRender(
      () => {
        const button = (way: string) =>
          this.element.nativeElement.querySelector<HTMLButtonElement>(`[id="${way}-${id}"]`);
        const [same, other] = by < 0 ? ['up', 'down'] : ['down', 'up'];
        (button(same)?.disabled ? button(other) : button(same))?.focus();
      },
      { injector: this.injector },
    );
  }
}
