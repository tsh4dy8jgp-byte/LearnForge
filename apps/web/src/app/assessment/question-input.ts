import { Component, computed, input, linkedSignal, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CdkDrag, CdkDropList, CdkDragDrop, moveItemInArray } from '@angular/cdk/drag-drop';
import { Answer, Question, StrokePoint, TestCase } from '../api-contracts';
import { Icon } from '../icons/icon';
import { CaseLabInput } from './case-lab-input';
import { StrokePad } from './stroke-pad';

const complete = (cases: TestCase[]) => cases.filter((c) => c.input && c.expected);
const same = (a: unknown, b: unknown) => JSON.stringify(a) === JSON.stringify(b);

@Component({
  selector: 'lf-question-input',
  imports: [FormsModule, CdkDrag, CdkDropList, Icon, CaseLabInput, StrokePad],
  templateUrl: './question-input.html',
})
export class QuestionInput {
  readonly question = input.required<Question>();
  readonly answer = input<Answer>({ selected: [], slots: {} });
  readonly disabled = input(false);
  /** False where one check grades and stores the answer, so there is nothing to save on the way. */
  readonly saves = input(true);
  readonly changed = output<Answer>();
  protected readonly picked = signal<string | null>(null);
  protected readonly announcement = signal('');
  protected readonly sequence = computed(() => {
    const q = this.question();
    const ids = this.answer().selected;
    return ids.length === q.options.length
      ? ids.map((id) => q.options.find((o) => o.id === id)!).filter(Boolean)
      : q.options;
  });
  protected readonly targetIds = computed(() => this.question().slots.map((s) => 'target-' + s.id));
  // Typed answers are saved explicitly, like a sequence, so each keystroke is not a revision.
  protected readonly draft = linkedSignal({
    source: () => ({ id: this.question().id, text: this.answer().text }),
    computation: ({ text }) => text ?? '',
  });
  // A saved copy of the same complete cases keeps the rows that are still half-filled.
  protected readonly cases = linkedSignal<{ id: string; saved: TestCase[] }, TestCase[]>({
    source: () => ({ id: this.question().id, saved: this.answer().cases ?? [] }),
    computation: ({ id, saved }, previous) =>
      previous?.source.id === id && same(complete(previous.value), saved) ? previous.value : saved,
  });
  protected readonly strokes = linkedSignal<StrokePoint[][]>(() => this.answer().strokes ?? []);
  readonly answerForCheck = computed<Answer>(() => {
    const kind = this.question().kind;
    if (kind === 'caseLab') return { selected: [], slots: {}, cases: complete(this.cases()) };
    if (kind === 'writing') return { selected: [], slots: {}, strokes: this.strokes() };
    // The order on screen is the answer when nothing else asks for it to be saved.
    if (kind === 'sequence' && !this.saves()) return { selected: this.sequenceIds(), slots: {} };
    return kind === 'numeric' || kind === 'codeOutput' || kind === 'shortAnswer'
      ? { selected: [], slots: {}, text: this.draft() }
      : this.answer();
  });
  protected readonly canSaveText = computed(
    () => !this.disabled() && !!this.draft().trim() && this.draft() !== (this.answer().text ?? ''),
  );
  protected readonly canSaveWork = computed(() => {
    const { cases, strokes } = this.answerForCheck();
    return (
      !this.disabled() &&
      !same([cases ?? [], strokes ?? []], [this.answer().cases ?? [], this.answer().strokes ?? []])
    );
  });
  protected saveWork() {
    if (!this.canSaveWork()) return;
    this.changed.emit(this.answerForCheck());
    this.announcement.set('Answer saved');
  }
  protected updateText(event: Event) {
    this.draft.set((event.target as HTMLInputElement | HTMLTextAreaElement).value);
  }
  protected saveText() {
    if (!this.canSaveText()) return;
    this.changed.emit({ selected: [], slots: {}, text: this.draft() });
    this.announcement.set('Answer saved');
  }
  // Common Latin-script characters that many keyboards lack, offered for short typed answers.
  protected readonly characters = [...'àâæçéèêëîïôœùûüÿäößñ«»’'];
  protected insert(input: HTMLInputElement, character: string) {
    if (this.disabled()) return;
    const start = input.selectionStart ?? input.value.length;
    const end = input.selectionEnd ?? start;
    input.value = input.value.slice(0, start) + character + input.value.slice(end);
    input.setSelectionRange(start + character.length, start + character.length);
    input.focus();
    this.draft.set(input.value);
  }
  protected letter(i: number) {
    return String.fromCharCode(65 + i);
  }
  protected sequenceIds() {
    return this.sequence().map((o) => o.id);
  }
  protected optionText(id: string) {
    return this.question().options.find((o) => o.id === id)?.text;
  }
  protected choose(id: string) {
    let selected = [...this.answer().selected];
    if (this.question().kind === 'single') selected = [id];
    else if (selected.includes(id)) selected = selected.filter((x) => x !== id);
    else if (selected.length < this.question().selectCount) selected.push(id);
    else return;
    this.changed.emit({ selected, slots: {} });
  }
  protected setSlot(id: string, value: string) {
    const slots = { ...this.answer().slots };
    if (value) slots[id] = value;
    else delete slots[id];
    this.changed.emit({ selected: [], slots });
  }
  protected place(id: string, value: string) {
    if (this.disabled() || !value) return;
    const slots = { ...this.answer().slots };
    if (!this.question().reuse)
      for (const key of Object.keys(slots)) if (slots[key] === value) delete slots[key];
    slots[id] = value;
    this.changed.emit({ selected: [], slots });
    this.picked.set(null);
    this.announcement.set('Placed ' + this.optionText(value));
  }
  protected move(index: number, delta: number) {
    const ids = this.sequenceIds();
    moveItemInArray(ids, index, index + delta);
    this.changed.emit({ selected: ids, slots: {} });
    this.announcement.set('Moved to position ' + (index + delta + 1));
  }
  protected drop(event: CdkDragDrop<unknown>) {
    const ids = this.sequenceIds();
    moveItemInArray(ids, event.previousIndex, event.currentIndex);
    this.changed.emit({ selected: ids, slots: {} });
  }
}
