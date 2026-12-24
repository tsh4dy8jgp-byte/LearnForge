import { Component, input } from '@angular/core';
import type { ContentBlock, Question } from '../api-contracts';
import type { LessonPlace } from '../lesson-activities/lesson-activity-store';
import { BesideCode } from './beside-code';
import { CodeWalk } from './code-walk';
import { LevelPicker } from './level-picker';
import { MessageFlow } from './message-flow';
import { RunTimeline } from './run-timeline';

// The step-by-step block kinds. The ordinary lesson view shows them too, so a pack never loses content with its design.
@Component({
  selector: 'lf-step-block',
  imports: [BesideCode, CodeWalk, LevelPicker, MessageFlow, RunTimeline],
  host: { class: 'step-scope' },
  template: `
    @let b = block();
    @if (b.walk) {
      <lf-code-walk
        [walk]="b.walk"
        [title]="b.title ?? ''"
        [heading]="heading()"
        [place]="place()"
        [preview]="preview()"
      />
    } @else if (b.flow) {
      <lf-message-flow
        [flow]="b.flow"
        [title]="b.title ?? ''"
        [heading]="heading()"
        [place]="place()"
        [preview]="preview()"
      />
    } @else if (b.beside) {
      <lf-beside-code [beside]="b.beside" />
    } @else if (b.timeline) {
      <lf-run-timeline [timeline]="b.timeline" [title]="b.title ?? ''" [code]="code()" />
    } @else if (b.levels) {
      <lf-level-picker [levels]="b.levels" />
    } @else if (b.kind === 'key') {
      <p class="step-key">
        <strong>{{ b.title || 'Remember' }}</strong><span>{{ b.text }}</span>
      </p>
    } @else if (b.kind === 'stages' && b.rows) {
      <section class="step-dark step-stages">
        <h3>{{ b.title }}</h3>
        <ol role="list">
          @for (row of b.rows.slice(1); track $index) {
            <li>
              <strong>{{ row[0] }}</strong> <span>{{ row[1] }}</span>
              @if (row[2]) {
                <small>{{ row[2] }}</small>
              }
            </li>
          }
        </ol>
      </section>
    }
  `,
})
export class StepBlock {
  readonly block = input.required<ContentBlock>();
  readonly place = input.required<LessonPlace>();
  readonly preview = input<Question[]>();
  readonly heading = input<1 | 2>(2);
  readonly code = input(true);
}
