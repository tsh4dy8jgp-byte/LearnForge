import { Component, computed, input, output } from '@angular/core';
import type { CaseLabView, TestCase } from '../api-contracts';
import { Icon } from '../icons/icon';

// A table of test cases. Rows may be half-filled while the learner works; the caller keeps only complete ones.
@Component({
  selector: 'lf-case-lab-input',
  imports: [Icon],
  template: `
    <fieldset [disabled]="disabled()">
      <legend>
        Choose up to {{ lab().maxCases }} cases. {{ lab().faultCount }} broken
        {{ lab().faultCount === 1 ? 'version is' : 'versions are' }} hidden.
      </legend>
      <ol class="case-rows">
        @for (row of rows(); track $index; let i = $index) {
          <li>
            <label
              >{{ lab().inputLabel }}<span class="sr-only"> for case {{ i + 1 }}</span
              ><select (change)="edit(i, { input: chosen($event) })">
                <option value="" [selected]="!row.input">Choose…</option>
                @for (value of lab().inputs; track value) {
                  <option
                    [value]="value"
                    [selected]="value === row.input"
                    [disabled]="value !== row.input && used().has(value)"
                  >
                    {{ value }}
                  </option>
                }
              </select></label
            >
            <label
              >{{ lab().outcomeLabel }}<span class="sr-only"> for case {{ i + 1 }}</span
              ><select (change)="edit(i, { expected: chosen($event) })">
                <option value="" [selected]="!row.expected">Choose…</option>
                @for (value of lab().outcomes; track value) {
                  <option [value]="value" [selected]="value === row.expected">{{ value }}</option>
                }
              </select></label
            >
            <button
              type="button"
              class="icon-button"
              [disabled]="rows().length === 1"
              [attr.aria-label]="'Remove case ' + (i + 1)"
              (click)="remove(i)"
            >
              <lf-icon name="close" />
            </button>
          </li>
        }
      </ol>
      <button
        type="button"
        class="button secondary"
        [disabled]="rows().length >= lab().maxCases"
        (click)="add()"
      >
        Add a case
      </button>
    </fieldset>
  `,
})
export class CaseLabInput {
  readonly lab = input.required<CaseLabView>();
  readonly cases = input.required<TestCase[]>();
  readonly disabled = input(false);
  readonly changed = output<TestCase[]>();
  protected readonly rows = computed<TestCase[]>(() =>
    this.cases().length ? this.cases() : [{ input: '', expected: '' }],
  );
  protected readonly used = computed(() => new Set(this.rows().map((r) => r.input)));

  protected chosen(event: Event) {
    return (event.target as HTMLSelectElement).value;
  }
  protected edit(index: number, change: Partial<TestCase>) {
    this.changed.emit(this.rows().map((r, i) => (i === index ? { ...r, ...change } : r)));
  }
  protected add() {
    this.changed.emit([...this.rows(), { input: '', expected: '' }]);
  }
  protected remove(index: number) {
    this.changed.emit(this.rows().filter((_, i) => i !== index));
  }
}
