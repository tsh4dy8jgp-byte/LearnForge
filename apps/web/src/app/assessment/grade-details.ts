import { Component, input } from '@angular/core';
import type { Grade } from '../api-contracts';

// The line-by-line verdict of a lab or a writing task. State is in words, not only in colour.
@Component({
  selector: 'lf-grade-details',
  template: `
    @if (grade().details; as details) {
      <ul class="grade-details" role="list">
        @for (line of details; track $index) {
          <li [class.right]="line.right">
            <strong>{{ line.right ? 'Right' : 'Not yet' }}: {{ line.title }}</strong>
            <span>{{ line.feedback }}</span>
          </li>
        }
      </ul>
    }
  `,
})
export class GradeDetails {
  readonly grade = input.required<Grade>();
}
