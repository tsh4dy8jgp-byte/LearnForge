import { Component, input, output } from '@angular/core';
import type { Confidence } from '../api-contracts';
import { confidenceLevels, confidenceWords } from './confidence';

// Optional, and never part of the score. It shows learners where they were sure and wrong.
@Component({
  selector: 'lf-confidence-picker',
  template: `
    <fieldset class="confidence" [disabled]="disabled()">
      <legend>How sure are you? <span class="muted">Optional, never scored.</span></legend>
      @for (level of levels; track level) {
        <label
          ><input
            type="radio"
            [name]="'confidence-' + name()"
            [checked]="value() === level"
            (change)="changed.emit(level)"
          />{{ words[level] }}</label
        >
      }
    </fieldset>
  `,
})
export class ConfidencePicker {
  readonly name = input.required<string>();
  readonly value = input<Confidence | null>();
  readonly disabled = input(false);
  readonly changed = output<Confidence>();
  protected readonly levels = confidenceLevels;
  protected readonly words = confidenceWords;
}
