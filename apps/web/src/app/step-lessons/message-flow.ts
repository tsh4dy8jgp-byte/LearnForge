import { Component, computed, input } from '@angular/core';
import type { FlowStep, LessonFlow, Question } from '../api-contracts';
import type { LessonPlace } from '../lesson-activities/lesson-activity-store';
import { StepFrame } from './step-frame';

// Who sends what to whom. Wide screens draw one lane for each actor; phones show the same messages as a list.
@Component({
  selector: 'lf-message-flow',
  imports: [StepFrame],
  template: `
    <lf-step-frame
      #f
      [place]="place()"
      [preview]="preview()"
      [title]="title()"
      [heading]="heading()"
      [casesLabel]="flow().casesLabel"
      [parts]="flow().parts"
      [cases]="cases()"
      [rows]="longest()"
    >
      @let steps = flow().cases[f.run()].steps;
      @let now = steps[f.index()];
      <div
        picture
        class="step-lanes"
        role="region"
        tabindex="0"
        aria-label="Who talks to whom"
        [style.--rows]="longest()"
      >
        <div class="step-actors" aria-hidden="true">
          @for (actor of flow().actors; track actor) {
            <span>{{ actor }}</span>
          }
        </div>
        <div class="step-slide" aria-hidden="true"></div>
        <ol role="list">
          @for (s of steps; track $index; let i = $index) {
            @let b = box(s);
            <li
              [class.on]="i === f.index()"
              [class.later]="i > f.index()"
              [attr.aria-hidden]="i > f.index() || null"
              [attr.aria-current]="i === f.index() ? 'step' : null"
            >
              <span
                class="step-message"
                [class.back]="s.to < s.from"
                [class.self]="s.to === s.from"
                [style.--left]="b.left + '%'"
                [style.--width]="b.width + '%'"
              >
                @if (i <= f.index()) {
                  <span class="who">{{ who(s) }}</span><span>{{ s.message }}</span>
                }
              </span>
            </li>
          }
        </ol>
      </div>
      <div facts class="step-facts">
        @if (flow().codeLabel; as label) {
          <section>
            <h3>{{ label }}</h3>
            <pre tabindex="0">{{ now.code || 'No code' }}</pre>
          </section>
        }
        @if (flow().cardLabel; as label) {
          <section>
            <h3>{{ label }}</h3>
            @if (now.card; as card) {
              <p class="step-card">
                <strong>{{ card.title }}</strong> {{ card.text }}<br /><b>{{ card.status }}</b>
              </p>
            } @else {
              <p>Nothing yet</p>
            }
          </section>
        }
      </div>
    </lf-step-frame>
  `,
})
export class MessageFlow {
  readonly flow = input.required<LessonFlow>();
  readonly title = input.required<string>();
  readonly heading = input<1 | 2>(2);
  readonly place = input.required<LessonPlace>();
  readonly preview = input<Question[]>();
  protected readonly longest = computed(() =>
    Math.max(...this.flow().cases.map((c) => c.steps.length)),
  );
  protected readonly cases = computed(() =>
    this.flow().cases.map((c) => ({
      title: c.title,
      steps: c.steps.map((s, row) => ({ ...s, row })),
    })),
  );
  protected who(s: FlowStep) {
    const actors = this.flow().actors;
    return s.from === s.to ? `${actors[s.from]}: ` : `${actors[s.from]} to ${actors[s.to]}: `;
  }
  protected box(s: FlowStep) {
    const lane = 100 / this.flow().actors.length;
    const middle = (Math.min(s.from, s.to) + 0.5) * lane;
    if (s.from !== s.to) return { left: middle + 0.5, width: Math.abs(s.to - s.from) * lane - 1 };
    const width = lane * 1.3;
    return { left: Math.max(0.5, Math.min(middle - width / 2, 99.5 - width)), width };
  }
}
