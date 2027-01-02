import { Component, input, linkedSignal } from '@angular/core';
import type { LessonLevels } from '../api-contracts';

// A setting to try. The text of each cell says what the colour shows.
@Component({
  selector: 'lf-level-picker',
  template: `
    <div class="step-levels">
      <div class="step-choice" role="group" [attr.aria-label]="levels().label">
        <strong>{{ levels().label }}:</strong>
        @for (option of levels().options; track option.title; let i = $index) {
          <button type="button" [attr.aria-pressed]="i === chosen()" (click)="chosen.set(i)">
            {{ option.title }}
          </button>
        }
      </div>
      <ul role="list" aria-live="polite">
        @for (cell of levels().options[chosen()].cells; track cell.title) {
          <li [class.on]="cell.on">
            <strong>{{ cell.title }}</strong> {{ cell.text }}
          </li>
        }
      </ul>
    </div>
  `,
})
export class LevelPicker {
  readonly levels = input.required<LessonLevels>();
  // The last option is usually the strictest, which shows most.
  protected readonly chosen = linkedSignal(() => this.levels().options.length - 1);
}
