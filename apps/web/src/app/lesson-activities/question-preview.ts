import { Component, input, linkedSignal } from '@angular/core';
import type { Answer, Question } from '../api-contracts';
import { QuestionInput } from '../assessment/question-input';

// How a lesson question looks and feels in the Studio, without grading.
@Component({
  selector: 'lf-question-preview',
  imports: [QuestionInput],
  template: `
    @if (question(); as q) {
      <p class="prompt-text lesson-prompt">{{ q.prompt }}</p>
      <lf-question-input
        [question]="q"
        [answer]="answer()"
        [saves]="false"
        (changed)="answer.set($event)"
      />
      <p class="muted small">Learners check their answer here. Previews are not graded.</p>
    }
  `,
})
export class QuestionPreview {
  readonly question = input<Question>();
  protected readonly answer = linkedSignal<Question | undefined, Answer>({
    source: this.question,
    computation: () => ({ selected: [], slots: {} }),
  });
}
