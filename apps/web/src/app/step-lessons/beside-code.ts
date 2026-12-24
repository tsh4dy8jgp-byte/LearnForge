import { Component, computed, input } from '@angular/core';
import type { LessonBeside } from '../api-contracts';
import { codeLines } from './code-lines';
import { textParts } from './lesson-text';

// One long program that runs down the page with its explanation beside it.
@Component({
  selector: 'lf-beside-code',
  template: `
    @for (part of parts(); track $index) {
      <div class="step-beside" [class.key]="part.key">
        <div class="step-white">
          @if (part.title) {
            <h3>{{ part.title }}</h3>
          }
          @for (p of part.text; track $index) {
            @if ('text' in p) {
              <p>{{ p.text }}</p>
            }
          }
        </div>
        <div class="step-code" role="region" tabindex="0" [attr.aria-label]="part.label">
          @for (line of part.lines; track $index) {
            <div class="step-line">
              <span aria-hidden="true">{{ part.first + $index }}</span><code
                [style.--indent]="line.indent"
                >{{ line.text }}</code
              >
            </div>
          }
        </div>
      </div>
    }
  `,
})
export class BesideCode {
  readonly beside = input.required<LessonBeside>();
  protected readonly parts = computed(() => {
    const lines = codeLines(this.beside().code.source);
    let first = 1;
    return this.beside().parts.map((part) => {
      const from = first;
      first += part.lines;
      return {
        title: part.title,
        key: part.key,
        text: textParts(part.text),
        first: from,
        lines: lines.slice(from - 1, first - 1),
        label: part.lines === 1 ? `Code, line ${from}` : `Code, lines ${from} to ${first - 1}`,
      };
    });
  });
}
