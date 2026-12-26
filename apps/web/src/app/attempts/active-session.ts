import { Component, computed, inject } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { AttemptState } from './attempt-state';
import { QuestionInput } from '../assessment/question-input';
import { describeExpected } from '../assessment/answer-description';
import { Answer, Confidence, QuestionKind } from '../api-contracts';
import { ConfidencePicker } from '../assessment/confidence-picker';
import { isLongText } from '../assessment/long-text';
import { GradeDetails } from '../assessment/grade-details';
import { Icon } from '../icons/icon';

const kindLabels: Record<QuestionKind, string> = {
  single: 'Single choice',
  multiple: 'Select multiple',
  sequence: 'Sequence',
  matching: 'Drag & match',
  dropdown: 'Dropdown blanks',
  numeric: 'Numeric answer',
  codeOutput: 'Program output',
  shortAnswer: 'Short answer',
  crossCheck: 'Cross-check',
  caseLab: 'Test cases',
  writing: 'Character writing',
};

@Component({
  selector: 'lf-active-session',
  imports: [DecimalPipe, QuestionInput, ConfidencePicker, GradeDetails, Icon],
  host: { style: 'display: contents' },
  templateUrl: './active-session.html',
})
export class ActiveSession {
  protected readonly state = inject(AttemptState);
  protected readonly expected = describeExpected;
  protected readonly kindLabels = kindLabels;
  protected readonly isLong = isLongText;
  // A list of at most one, tracked by its ID, so that each new case starts open.
  protected readonly cases = computed(() => {
    const scenario = this.state.scenario();
    return scenario ? [scenario] : [];
  });

  // Confidence is stored with the answer, so changing the answer keeps it.
  protected save(
    answer: Answer,
    check = false,
    confidence: Confidence | null | undefined = this.state.currentAnswer().confidence,
  ) {
    return this.state.save(confidence ? { ...answer, confidence } : answer, check);
  }
}
