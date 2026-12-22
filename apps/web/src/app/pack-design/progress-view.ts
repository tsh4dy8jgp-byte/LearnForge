import { Component, computed, input, output } from '@angular/core';
import type { CourseCatalogDto, CourseProgressDto, DesignSummary } from '../api-contracts';

/** Whether the pack has what a view draws. Otherwise the ordinary course tabs are enough. */
export function supportsView(course: CourseCatalogDto, view: DesignSummary['view'] | undefined) {
  return view === 'cards'
    ? !!course.flashcardDecks?.length
    : view === 'path' || view === 'workbook'
      ? course.lessons.length > 0
      : false;
}

// The path, workbook and cards views: a summary of the course above its tabs.
@Component({
  selector: 'lf-progress-view',
  template: `
    @let c = course();
    @if (view() === 'cards') {
      <ul class="deck-cards" role="list">
        @for (deck of c.flashcardDecks ?? []; track deck.id) {
          <li>
            <button type="button" (click)="openCards.emit()">
              <strong>{{ deck.notes.length }}</strong>
              <span>{{ deck.title }}</span>
            </button>
          </li>
        }
      </ul>
      @if (progress()?.flashcards; as f) {
        <p>
          <span class="due-tag">{{ f.due }} due today</span>
        </p>
      }
    } @else {
      @if (view() === 'path') {
        <div class="path-bar" aria-hidden="true"><i [style.width.%]="percent()"></i></div>
      } @else {
        <ol class="workbook-squares" role="list">
          @for (l of c.lessons; track l.id) {
            <li>
              <button
                type="button"
                [class.done]="completed().has(l.id)"
                [class.next]="l.id === next()"
                [attr.aria-label]="
                  l.title + (completed().has(l.id) ? ', done' : l.id === next() ? ', next' : '')
                "
                (click)="openLesson.emit(l.id)"
              ></button>
            </li>
          }
        </ol>
      }
      <p>{{ done() }} of {{ c.lessons.length }} lessons</p>
    }
  `,
})
export class ProgressView {
  readonly course = input.required<CourseCatalogDto>();
  readonly view = input.required<DesignSummary['view']>();
  readonly progress = input<CourseProgressDto>();
  readonly openLesson = output<string>();
  readonly openCards = output<void>();
  protected readonly completed = computed(() => new Set(this.progress()?.completedLessons ?? []));
  protected readonly done = computed(
    () => this.course().lessons.filter((l) => this.completed().has(l.id)).length,
  );
  protected readonly percent = computed(
    () => (this.done() * 100) / Math.max(1, this.course().lessons.length),
  );
  protected readonly next = computed(
    () => this.course().lessons.find((l) => !this.completed().has(l.id))?.id,
  );
}
