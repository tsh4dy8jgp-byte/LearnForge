import { Component, computed, inject, input } from '@angular/core';
import { CourseCatalogDto, Lesson, Question } from '../api-contracts';
import { LessonActivityStore } from '../lesson-activities/lesson-activity-store';
import { LessonQuestion } from '../lesson-activities/lesson-question';
import { LessonRecall } from '../lesson-activities/lesson-recall';
import { QuestionPreview } from '../lesson-activities/question-preview';
import { PackLooks } from '../pack-design/pack-look';
import { StepBlock } from '../step-lessons/step-block';
import { StepLesson } from '../step-lessons/step-lesson';

const stepKinds = new Set(['key', 'walk', 'flow', 'beside', 'stages', 'timeline', 'levels']);
// These show their title themselves.
const ownTitle = new Set(['key', 'walk', 'flow', 'stages']);

// Shared by published lessons and private authoring previews.
@Component({
  selector: 'lf-lesson-content',
  imports: [LessonQuestion, LessonRecall, QuestionPreview, StepBlock, StepLesson],
  providers: [LessonActivityStore],
  template: `
    @if (steps()) {
      <lf-step-lesson [lesson]="lesson()" [course]="course()" [preview]="preview()" />
    } @else {
      <h2>{{ lesson().title }}</h2>
      <p class="lead">{{ lesson().summary }}</p>
      @for (block of lesson().blocks; track lesson().id + $index) {
        <section [class]="'content-block ' + block.kind">
          @if (block.title && !ownTitle.has(block.kind)) {
            <h3>{{ block.title }}</h3>
          }
          @if (block.kind === 'code') {
            <pre><code>{{ block.text }}</code></pre>
          } @else if (block.kind === 'question') {
            @if (block.text) {
              <p>{{ block.text }}</p>
            }
            @if (preview(); as questions) {
              <lf-question-preview [question]="previewed(questions, block.questionId)" />
            } @else {
              <lf-lesson-question [place]="place()" [questionId]="block.questionId!" />
            }
          } @else if (block.kind === 'recall') {
            @if (block.text) {
              <p>{{ block.text }}</p>
            }
            @if (card(block.cardId); as unit) {
              <lf-lesson-recall [place]="place()" [card]="unit" [preview]="!!preview()" />
            }
          } @else if (block.kind === 'table' && block.rows; as rows) {
            <!-- A wide table scrolls inside its own named, focusable region instead of widening the page. -->
            <div
              class="table-wrap lesson-table"
              role="region"
              tabindex="0"
              [attr.aria-label]="block.title || 'Table'"
            >
              <table>
                @if (block.title) {
                  <caption class="sr-only">
                    {{
                      block.title
                    }}
                  </caption>
                }
                <thead>
                  <tr>
                    @for (cell of rows[0]; track $index) {
                      <th scope="col">{{ cell }}</th>
                    }
                  </tr>
                </thead>
                <tbody>
                  @for (row of rows.slice(1); track $index) {
                    <tr>
                      @for (cell of row; track $index) {
                        @if ($first) {
                          <th scope="row">{{ cell }}</th>
                        } @else {
                          <td>{{ cell }}</td>
                        }
                      }
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            @if (block.text) {
              <p>{{ block.text }}</p>
            }
          } @else if (stepKinds.has(block.kind)) {
            @if (block.kind === 'levels' && block.text) {
              <p>{{ block.text }}</p>
            }
            <lf-step-block [block]="block" [place]="place()" [preview]="preview()" />
          } @else {
            <p>{{ block.text }}</p>
          }
        </section>
      }
    }
  `,
})
export class LessonContent {
  readonly lesson = input.required<Lesson>();
  /** Needed by lessons that contain questions or flashcards. */
  readonly course = input<CourseCatalogDto>();
  /** A draft's questions: activities can be tried, but nothing is graded or saved. */
  readonly preview = input<Question[]>();
  private readonly looks = inject(PackLooks);
  protected readonly stepKinds = stepKinds;
  protected readonly ownTitle = ownTitle;
  protected readonly steps = computed(
    () => this.looks.resolve(this.course()?.design)?.lessons === 'steps',
  );
  protected readonly place = computed(() => ({
    packId: this.course()?.id ?? '',
    lessonId: this.lesson().id,
  }));
  protected card(id?: string | null) {
    return this.course()?.flashcards?.find((c) => c.id === id);
  }
  protected previewed(questions: Question[], id?: string | null) {
    return questions.find((q) => q.id === id);
  }
}
