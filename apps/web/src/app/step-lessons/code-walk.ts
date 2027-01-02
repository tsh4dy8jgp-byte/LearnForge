import { Component, computed, input } from '@angular/core';
import type { LessonWalk, Question } from '../api-contracts';
import type { LessonPlace } from '../lesson-activities/lesson-activity-store';
import { codeLines } from './code-lines';
import { StepFrame } from './step-frame';

// A program explained line by line. The author worked out every value; nothing runs here.
@Component({
  selector: 'lf-code-walk',
  imports: [StepFrame],
  template: `
    <lf-step-frame
      #f
      [place]="place()"
      [preview]="preview()"
      [title]="title()"
      [heading]="heading()"
      [casesLabel]="walk().casesLabel"
      [parts]="walk().parts"
      [cases]="cases()"
      [rows]="longest()"
    >
      @let run = walk().cases[f.run()];
      @let now = run.steps[f.index()];
      @let shown = f.waiting() ? run.steps[f.index() - 1] : now;
      <div picture class="step-code" role="region" tabindex="0" aria-label="Code">
        <div class="step-slide" aria-hidden="true"></div>
        @for (line of lines()[f.run()]; track $index; let i = $index) {
          <div
            class="step-line"
            [class.on]="i + 1 === now.line"
            [class.skipped]="!f.waiting() && now.skipped?.includes(i + 1)"
            [attr.aria-current]="i + 1 === now.line ? 'step' : null"
          >
            <span aria-hidden="true">{{ i + 1 }}</span><code [style.--indent]="line.indent">{{
              line.text
            }}</code>
          </div>
        }
      </div>
      <div facts class="step-facts">
        @if (walk().valuesLabel; as label) {
          <section>
            <h3>{{ label }}</h3>
            @for (v of shown?.values; track v.name) {
              <p class="step-value" [class.changed]="v.changed && !f.waiting()">
                <span>{{ v.name }}</span><span>{{ v.value }}</span>
              </p>
            } @empty {
              <p>Empty</p>
            }
          </section>
        }
        @if (walk().outputLabel; as label) {
          <section>
            <h3>{{ label }}</h3>
            <pre>{{ shown?.output || 'Nothing yet' }}</pre>
          </section>
        }
        @if (walk().totalLabel; as label) {
          <section>
            <h3>{{ label }}</h3>
            <p class="step-total" [class.wrong]="shown?.wrong">{{ shown?.total || '0' }}</p>
          </section>
        }
      </div>
    </lf-step-frame>
  `,
})
export class CodeWalk {
  readonly walk = input.required<LessonWalk>();
  readonly title = input.required<string>();
  readonly heading = input<1 | 2>(2);
  readonly place = input.required<LessonPlace>();
  readonly preview = input<Question[]>();
  protected readonly lines = computed(() =>
    this.walk().cases.map((c) => codeLines(c.source ?? this.walk().code.source)),
  );
  protected readonly longest = computed(() => Math.max(...this.lines().map((l) => l.length)));
  protected readonly cases = computed(() =>
    this.walk().cases.map((c) => ({
      title: c.title,
      steps: c.steps.map((s) => ({ ...s, row: s.line - 1 })),
    })),
  );
}
