import { Component, inject } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { AttemptState } from './attempt-state';
import { QuestionInput } from '../assessment/question-input';
import { describeExpected } from '../assessment/answer-description';
import { QuestionKind } from '../api-contracts';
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
};

@Component({
  selector: 'lf-active-session',
  imports: [DecimalPipe, QuestionInput, Icon],
  host: { style: 'display: contents' },
  templateUrl: './active-session.html',
})
export class ActiveSession {
  protected readonly state = inject(AttemptState);
  protected readonly expected = describeExpected;
  protected readonly kindLabels = kindLabels;
}
