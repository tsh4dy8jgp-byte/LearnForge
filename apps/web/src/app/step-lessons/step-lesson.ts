import {
  afterNextRender,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  signal,
  untracked,
} from '@angular/core';
import type { ContentBlock, CourseCatalogDto, Lesson, Question } from '../api-contracts';
import { LessonActivityStore } from '../lesson-activities/lesson-activity-store';
import { LessonQuestion } from '../lesson-activities/lesson-question';
import { LessonRecall } from '../lesson-activities/lesson-recall';
import { QuestionPreview } from '../lesson-activities/question-preview';
import { codeLines, splitOutput } from './code-lines';
import { textParts } from './lesson-text';
import { StepBlock } from './step-block';
import { StepPosition, StepPositions } from './step-positions';

// From this many titled sections on, a lesson gets a list of them.
const manySections = 6;

/** A walk or a flow brings its own title, cases and progress, so it stands alone at the top of its lesson. */
export const walks = (block?: ContentBlock) => block?.kind === 'walk' || block?.kind === 'flow';

// A whole lesson in the step-by-step design: explanations on the left, what they explain on the right, and yellow
// bands for the sentences to remember. Used only where a course's design asks for it.
@Component({
  selector: 'lf-step-lesson',
  imports: [LessonQuestion, LessonRecall, QuestionPreview, StepBlock],
  providers: [LessonActivityStore],
  host: { class: 'step-scope' },
  template: `
    @if (!walk()) {
      <header class="step-head" [class.read]="!asks()">
        <div>
          @if (heading() === 1) {
            <h1 class="step-title">{{ title() || lesson().title }}</h1>
          } @else {
            <h2 class="step-title">{{ title() || lesson().title }}</h2>
          }
          @if (!asks()) {
            <p class="step-lead">{{ lesson().summary }}</p>
          }
        </div>
        @if (hasKeys()) {
          <fieldset class="step-choice">
            <legend>How much do you want to read?</legend>
            <div>
              <button type="button" [attr.aria-pressed]="!short()" (click)="short.set(false)">
                Everything
              </button>
              <button type="button" [attr.aria-pressed]="short()" (click)="short.set(true)">
                Only the main points
              </button>
            </div>
          </fieldset>
        }
        @if (hasPlain()) {
          <fieldset class="step-choice">
            <legend>Show the lesson</legend>
            <div>
              <button type="button" [attr.aria-pressed]="!plain()" (click)="plain.set(false)">
                With code
              </button>
              <button type="button" [attr.aria-pressed]="plain()" (click)="plain.set(true)">
                Without code
              </button>
            </div>
          </fieldset>
        }
      </header>
      @if (!short() && sections().length >= manySections) {
        <nav class="step-sections" aria-label="Sections of this lesson">
          <details>
            <summary>{{ sections().length }} sections</summary>
            <ol>
              @for (s of sections(); track s.index) {
                <li>
                  <button type="button" (click)="show(s.index)">{{ s.title }}</button>
                </li>
              }
            </ol>
          </details>
          @if (resume(); as r) {
            <button type="button" class="step-resume" (click)="show(r.at)">
              Continue at “{{ r.section }}”
            </button>
          }
        </nav>
      }
    }
    @for (row of rows(); track lesson().id + row.index) {
      @let b = row.block;
      <section
        [class]="'step-row ' + b.kind"
        [class.untitled]="!b.title"
        [id]="'section-' + row.index"
        tabindex="-1"
      >
        @switch (b.kind) {
          @case ('text') {
            <h3>{{ b.title }}</h3>
            <div class="step-white">
              @for (p of row.text; track $index) {
                @if ('items' in p) {
                  <ol [start]="p.start">
                    @for (item of p.items; track $index) {
                      <li>{{ item }}</li>
                    }
                  </ol>
                } @else {
                  <p>{{ p.text }}</p>
                }
              }
            </div>
          }
          @case ('code') {
            <h3>{{ b.title }}</h3>
            <div class="step-white">
              @if (plain() && b.plain; as view) {
                @if (view.text) {
                  <p>{{ view.text }}</p>
                }
                @if (view.bars; as bars) {
                  <ul class="step-bars" role="list">
                    @for (bar of bars; track bar.title) {
                      <li>
                        <span>{{ bar.title }}</span>
                        <span
                          ><i
                            aria-hidden="true"
                            [class.most]="$first"
                            [style.width.%]="(bar.percent / longest(bars)) * 75"
                          ></i
                          ><strong>{{ bar.percent }} %</strong></span
                        >
                      </li>
                    }
                  </ul>
                }
              } @else {
                <div
                  class="step-code"
                  role="region"
                  tabindex="0"
                  [attr.aria-label]="b.title || 'Code'"
                >
                  @for (line of row.lines; track $index) {
                    <div class="step-line">
                      <code [style.--indent]="line.indent">{{ line.text }}</code>
                    </div>
                  }
                </div>
                @if (row.output) {
                  <div class="step-output">
                    <strong>It prints</strong>
                    <pre>{{ row.output }}</pre>
                  </div>
                }
              }
            </div>
          }
          @case ('table') {
            <h3>{{ b.title }}</h3>
            <div class="step-white">
              <div
                class="step-table"
                role="region"
                tabindex="0"
                [attr.aria-label]="b.title || 'Table'"
              >
                <table>
                  <thead>
                    <tr>
                      @for (cell of b.rows![0]; track $index) {
                        <th scope="col">{{ cell }}</th>
                      }
                    </tr>
                  </thead>
                  <tbody>
                    @for (cells of b.rows!.slice(1); track $index) {
                      <tr>
                        @for (cell of cells; track $index) {
                          @if ($first) {
                            <th scope="row">{{ cell }}</th>
                          } @else {
                            <td>{{ cell }}</td>
                          }
                        }
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
              @if (b.text) {
                <p>{{ b.text }}</p>
              }
            </div>
          }
          @case ('levels') {
            <h3>{{ b.title }}</h3>
            <div class="step-white">
              @if (b.text) {
                <p>{{ b.text }}</p>
              }
              <lf-step-block [block]="b" [place]="place()" />
            </div>
          }
          @case ('question') {
            <h3>{{ b.title === 'Try it' ? 'Stop and think' : b.title }}</h3>
            <div class="step-ask">
              @if (b.text) {
                <p>{{ b.text }}</p>
              }
              @if (preview(); as questions) {
                <lf-question-preview [question]="previewed(questions, b.questionId)" />
              } @else {
                <lf-lesson-question [place]="place()" [questionId]="b.questionId!" />
              }
            </div>
          }
          @case ('recall') {
            <h3>{{ b.title === 'Remember it' ? 'One thing to remember' : b.title }}</h3>
            <div class="step-ask">
              @if (b.text) {
                <p>{{ b.text }}</p>
              }
              @if (card(b.cardId); as unit) {
                <lf-lesson-recall [place]="place()" [card]="unit" [preview]="!!preview()" />
              }
            </div>
          }
          @case ('callout') {
            <h3>{{ b.title }}</h3>
            <div class="step-white">
              @for (p of row.text; track $index) {
                @if ('text' in p) {
                  <p>{{ p.text }}</p>
                }
              }
            </div>
          }
          @case ('example') {
            <h3>{{ b.title }}</h3>
            <div class="step-white">
              @for (p of row.text; track $index) {
                @if ('text' in p) {
                  <p>{{ p.text }}</p>
                }
              }
            </div>
          }
          @default {
            <lf-step-block
              [block]="b"
              [place]="place()"
              [preview]="preview()"
              [heading]="heading()"
              [code]="!plain()"
            />
          }
        }
      </section>
    }
  `,
})
export class StepLesson {
  readonly lesson = input.required<Lesson>();
  readonly course = input<CourseCatalogDto>();
  readonly preview = input<Question[]>();
  /** Level of the lesson's title: 1 where the lesson is the page. */
  readonly heading = input<1 | 2>(2);
  /** Shown instead of the lesson's own title. */
  readonly title = input<string>();

  private readonly positions = inject(StepPositions);
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);
  protected readonly manySections = manySections;
  protected readonly short = signal(false);
  protected readonly plain = signal(false);
  protected readonly resume = signal<StepPosition | null>(null);
  protected readonly place = computed(() => ({
    packId: this.course()?.id ?? '',
    lessonId: this.lesson().id,
  }));
  protected readonly walk = computed(() => walks(this.lesson().blocks[0]));
  /** An exercise says itself what to do. */
  protected readonly asks = computed(() => this.lesson().blocks[0]?.kind === 'question');
  protected readonly hasKeys = computed(() => this.lesson().blocks.some((b) => b.kind === 'key'));
  protected readonly hasPlain = computed(() => this.lesson().blocks.some((b) => b.plain));
  protected readonly sections = computed(() =>
    this.lesson()
      .blocks.map((b, index) => ({ index, title: b.title, kind: b.kind }))
      .filter((b) => b.title && b.kind !== 'key'),
  );
  protected readonly rows = computed(() =>
    this.lesson()
      .blocks.map((block, index) => {
        const { code, output } = splitOutput(block.kind === 'code' ? block.text : '');
        return { block, index, text: textParts(block.text), lines: codeLines(code), output };
      })
      .filter((row) => !this.short() || row.block.kind === 'key'),
  );
  private observer?: IntersectionObserver;

  constructor() {
    effect(() => {
      const place = this.place();
      const watch = !this.walk() && !this.preview() && this.sections().length >= manySections;
      untracked(() => {
        const saved = watch ? this.positions.get(place) : null;
        this.resume.set(saved?.section && saved.at > 0 ? saved : null);
      });
      // Rows come and go with the short view.
      this.rows();
      this.observer?.disconnect();
      if (watch) afterNextRender(() => this.follow(), { injector: this.injector });
    });
    inject(DestroyRef).onDestroy(() => this.observer?.disconnect());
  }
  protected card(id?: string | null) {
    return this.course()?.flashcards?.find((c) => c.id === id);
  }
  protected previewed(questions: Question[], id?: string | null) {
    return questions.find((q) => q.id === id);
  }
  protected longest(bars: { percent: number }[]) {
    return Math.max(1, ...bars.map((b) => b.percent));
  }
  protected show(index: number) {
    const section = this.element.nativeElement.querySelector<HTMLElement>(`#section-${index}`);
    section?.scrollIntoView({ block: 'start' });
    section?.focus({ preventScroll: true });
    this.resume.set(null);
  }
  // Remembers the section that crosses the upper part of the window.
  private follow() {
    if (this.short() || typeof IntersectionObserver === 'undefined') return;
    this.observer?.disconnect();
    const sections = this.sections();
    this.observer = new IntersectionObserver(
      (entries) => {
        const entry = entries.filter((e) => e.isIntersecting).at(-1);
        const at = Number(entry?.target.id.replace('section-', ''));
        const section = sections.find((s) => s.index === at);
        if (!section?.title || at === 0) return;
        this.positions.set(this.place(), {
          at,
          of: this.lesson().blocks.length,
          section: section.title,
        });
      },
      { rootMargin: '-15% 0px -75% 0px' },
    );
    for (const s of sections) {
      const row = this.element.nativeElement.querySelector(`#section-${s.index}`);
      if (row) this.observer.observe(row);
    }
  }
}
