import {
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  OnInit,
  signal,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import type { InlineResultDto, Question } from '../api-contracts';
import { ApiClient } from '../http/api-client';
import { message } from '../http/api-error';
import { LessonActivityStore, LessonPlace } from '../lesson-activities/lesson-activity-store';
import { StepPositions } from './step-positions';

export interface FrameStep {
  /** The row of the picture that this step explains, counted from 0. */
  row: number;
  part: number;
  title: string;
  text: string;
  questionId?: string | null;
}
export interface FrameCase {
  title: string;
  steps: FrameStep[];
}
type Guess = 'right' | 'wrong' | 'shown';

const playMs = 2600;

// What every walk shares: cases, the way through the steps, the band that joins an explanation to its row, and guesses.
// The picture and the facts below it are projected and read the current step from this component.
@Component({
  selector: 'lf-step-frame',
  imports: [RouterLink],
  template: `
    <div class="step-head">
      @if (heading() === 1) {
        <h1 class="step-title">{{ title() }}</h1>
      } @else {
        <h2 class="step-title">{{ title() }}</h2>
      }
      @if (cases().length > 1) {
        <fieldset class="step-choice">
          <legend>{{ casesLabel() || 'Choose a case' }}</legend>
          <div>
            @for (c of cases(); track c.title; let i = $index) {
              <button type="button" [attr.aria-pressed]="i === run()" (click)="choose(i)">
                {{ c.title }}
              </button>
            }
          </div>
        </fieldset>
      }
    </div>
    <div class="step-parts" role="group" aria-label="Steps">
      @for (part of ways(); track $index) {
        <div [style.flex-grow]="part.steps.length + 1">
          <span>{{ part.title }}</span>
          <div>
            @for (s of part.steps; track s.index) {
              <button
                type="button"
                [class.past]="s.index < index()"
                [attr.aria-current]="s.index === index() ? 'step' : null"
                [attr.aria-label]="'Step ' + (s.index + 1) + ': ' + s.label"
                (click)="stop(); go(s.index)"
              ></button>
            }
          </div>
        </div>
      }
    </div>
    <div class="step-two" [style.--row]="step().row" [class.low]="step().row >= rows() / 2">
      <div class="step-say" aria-live="polite">
        <p class="step-band" role="heading" [attr.aria-level]="heading() + 1">
          @for (shown of [run() + '.' + index() + waiting()]; track shown) {
            <span class="step-in">{{ waiting() ? 'What happens now?' : step().title }}</span>
          }
        </p>
        <div class="step-text">
          @if (!waiting()) {
            <p>{{ verdict() }}{{ step().text }}</p>
          } @else if (question(); as q) {
            <p>{{ q.prompt }}</p>
            <div class="step-guesses">
              @for (o of q.options; track o.id) {
                <button type="button" [disabled]="busy()" (click)="guess(q, o.id)">
                  {{ o.text }}
                </button>
              }
            </div>
          } @else if (!preview() && !store.signedIn()) {
            <p>
              Make a guess before you look.
              <a routerLink="/sign-in">Sign in</a> to have it checked.
            </p>
          } @else if (store.activities.isLoading()) {
            <p>Loading the question…</p>
          } @else {
            <p>Make a guess before you look.</p>
          }
          @if (error()) {
            <p class="step-error" role="alert">{{ error() }}</p>
          }
        </div>
      </div>
      <ng-content select="[picture]" />
    </div>
    <ng-content select="[facts]" />
    <div class="step-controls">
      <button type="button" class="step-button line" [disabled]="index() === 0" (click)="back()">
        Back
      </button>
      <button type="button" class="step-button" #forward (click)="stop(); next()">
        {{ waiting() ? 'Show me' : last() ? 'Start again' : 'Next step' }}
      </button>
      <button
        type="button"
        class="step-button plain"
        [attr.aria-pressed]="playing()"
        (click)="play()"
      >
        {{ playing() ? 'Pause' : 'Play it for me' }}
      </button>
    </div>
  `,
})
export class StepFrame implements OnInit {
  readonly place = input.required<LessonPlace>();
  readonly preview = input<Question[]>();
  readonly title = input.required<string>();
  readonly heading = input<1 | 2>(2);
  readonly casesLabel = input<string | null>();
  readonly parts = input.required<string[]>();
  readonly cases = input.required<FrameCase[]>();
  readonly rows = input.required<number>();

  protected readonly store = inject(LessonActivityStore);
  private readonly api = inject(ApiClient);
  private readonly positions = inject(StepPositions);
  private readonly forward = viewChild.required<ElementRef<HTMLButtonElement>>('forward');

  readonly run = signal(0);
  readonly index = signal(0);
  protected readonly playing = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  private readonly guesses = signal<Record<string, Guess>>({});
  private timer?: ReturnType<typeof setInterval>;

  protected readonly steps = computed(() => (this.cases()[this.run()] ?? this.cases()[0]).steps);
  readonly step = computed(() => this.steps()[Math.min(this.index(), this.steps().length - 1)]);
  private readonly made = computed(() => this.guesses()[`${this.run()}.${this.index()}`]);
  /** The step asks first: its explanation and its consequences stay hidden until the learner guesses or looks. */
  readonly waiting = computed(() => !!this.step().questionId && !this.made());
  protected readonly last = computed(
    () => !this.waiting() && this.index() === this.steps().length - 1,
  );
  protected readonly verdict = computed(
    () => ({ right: 'Yes. ', wrong: 'Not quite. ', shown: '' })[this.made() ?? 'shown'],
  );
  protected readonly question = computed(() => {
    const id = this.step().questionId;
    return this.preview()
      ? this.preview()!.find((q) => q.id === id)
      : this.store.value()?.questions.find((q) => q.id === id);
  });
  protected readonly ways = computed(() =>
    this.parts()
      .map((title, part) => ({
        title,
        steps: this.steps()
          .map((s, index) => ({
            index,
            part: s.part,
            // The name of a step can give a guess away.
            label: s.questionId ? 'What happens now?' : s.title,
          }))
          .filter((s) => s.part === part),
      }))
      .filter((p) => p.steps.length),
  );

  constructor() {
    effect(() => {
      if (!this.preview() && this.cases().some((c) => c.steps.some((s) => s.questionId)))
        this.store.open(this.place());
    });
    inject(DestroyRef).onDestroy(() => clearInterval(this.timer));
  }
  ngOnInit() {
    const saved = this.preview() ? null : this.positions.get(this.place());
    if (!saved || !this.cases()[saved.run ?? 0]) return;
    this.run.set(saved.run ?? 0);
    this.index.set(Math.max(0, Math.min(saved.at, this.steps().length - 1)));
  }
  protected choose(run: number) {
    this.stop();
    if (run === this.run()) return;
    // The cases share a beginning, so go to the first step that differs.
    const before = this.steps();
    this.run.set(run);
    const differs = this.steps().findIndex(
      (s, i) => JSON.stringify(s) !== JSON.stringify(before[i]),
    );
    this.go(Math.max(0, differs));
  }
  protected go(index: number) {
    this.error.set('');
    this.index.set(Math.max(0, Math.min(index, this.steps().length - 1)));
    if (!this.preview())
      this.positions.set(this.place(), {
        at: this.index(),
        of: this.steps().length,
        run: this.run(),
      });
  }
  protected back() {
    this.stop();
    this.go(this.index() - 1);
    // A disabled button would drop the keyboard focus.
    if (this.index() === 0) this.forward().nativeElement.focus();
  }
  protected next() {
    if (this.waiting()) this.settle('shown');
    else if (this.last()) {
      this.guesses.set({});
      this.go(0);
    } else this.go(this.index() + 1);
  }
  protected play() {
    if (this.playing()) return this.stop();
    if (this.last()) this.next();
    this.playing.set(true);
    this.timer = setInterval(() => {
      if (!this.waiting() && !this.last()) this.next();
      if (this.waiting() || this.last()) this.stop();
    }, playMs);
  }
  protected stop() {
    clearInterval(this.timer);
    this.playing.set(false);
  }
  /** Only the server knows the answer. A guess is feedback for the learner and never counts. */
  protected async guess(question: { id: string }, option: string) {
    this.error.set('');
    if (this.preview()) return this.settle('shown');
    const at = `${this.run()}.${this.index()}`;
    this.busy.set(true);
    try {
      const result = await this.api.post<InlineResultDto>(this.store.url() + '/answers', {
        requestId: crypto.randomUUID(),
        version: this.store.value()!.version,
        questionId: question.id,
        answer: { selected: [option], slots: {} },
      });
      this.settle(result.grade.fullyCorrect ? 'right' : 'wrong', at);
    } catch (e) {
      this.error.set(message(e));
    } finally {
      this.busy.set(false);
    }
  }
  private settle(guess: Guess, at = `${this.run()}.${this.index()}`) {
    this.guesses.update((all) => ({ ...all, [at]: guess }));
    this.forward().nativeElement.focus();
  }
}
