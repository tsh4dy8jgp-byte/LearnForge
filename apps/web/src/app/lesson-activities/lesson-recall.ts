import { DatePipe } from '@angular/common';
import { Component, computed, effect, inject, input, linkedSignal, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { FlashcardStatusDto, FlashcardUnit, ReviewRating } from '../api-contracts';
import { ApiClient } from '../http/api-client';
import { ApiError, message } from '../http/api-error';
import { LessonActivityStore, LessonPlace } from './lesson-activity-store';

const ratings: { id: ReviewRating; title: string }[] = [
  { id: 'again', title: 'Again' },
  { id: 'hard', title: 'Hard' },
  { id: 'good', title: 'Good' },
  { id: 'easy', title: 'Easy' },
];

// A flashcard inside a lesson, on the learner's ordinary review schedule. The next date always comes from the server.
@Component({
  selector: 'lf-lesson-recall',
  imports: [RouterLink, DatePipe],
  template: `
    @let c = card();
    <div class="lesson-recall">
      <p class="card-front" [lang]="c.language">{{ c.front }}</p>
      @if (revealed()) {
        <div [lang]="c.language" role="status">
          <p class="card-back">{{ c.back }}</p>
          <p class="muted">{{ c.explanation }}</p>
        </div>
      } @else {
        <button class="button secondary" (click)="revealed.set(true)">Show the answer</button>
      }
      @if (error()) {
        <p class="alert error" role="alert">{{ error() }}</p>
      }
      @if (preview()) {
        <p class="muted small">Learners rate the card here. Previews are not saved.</p>
      } @else if (!store.signedIn()) {
        <p class="muted small">
          <a class="text-link" routerLink="/sign-in">Sign in</a> to have this card come back for
          review.
        </p>
      } @else if (status(); as s) {
        @if (s.suspended) {
          <p class="muted small">You suspended this card. Unsuspend it under Flashcards.</p>
        } @else if (waiting()) {
          <p role="status">
            Next review: <strong>{{ s.dueAt | date: 'medium' }}</strong>. It will be waiting under
            Flashcards.
          </p>
        } @else if (revealed()) {
          <fieldset [disabled]="busy()">
            <legend>How well did you recall it?</legend>
            <div class="row recall-ratings">
              @for (r of ratings; track r.id) {
                <button
                  type="button"
                  class="button"
                  [class.secondary]="r.id !== 'good'"
                  (click)="rate(r.id)"
                >
                  {{ r.title }}
                </button>
              }
            </div>
          </fieldset>
        }
      }
    </div>
  `,
})
export class LessonRecall {
  readonly place = input.required<LessonPlace>();
  readonly card = input.required<FlashcardUnit>();
  readonly preview = input(false);
  protected readonly store = inject(LessonActivityStore);
  private readonly api = inject(ApiClient);
  protected readonly ratings = ratings;
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly revealed = linkedSignal({
    source: () => this.card().id,
    computation: () => false,
  });
  protected readonly status = linkedSignal<FlashcardStatusDto | undefined>(() =>
    this.store.value()?.cards.find((c) => c.unitId === this.card().id),
  );
  protected readonly waiting = computed(() => {
    const s = this.status();
    return !!s?.introduced && !!s.dueAt && Date.parse(s.dueAt) > Date.now();
  });
  private pending: { rating: ReviewRating; requestId: string } | null = null;

  constructor() {
    effect(() => {
      if (!this.preview()) this.store.open(this.place());
    });
  }
  protected async rate(rating: ReviewRating) {
    if (this.pending?.rating !== rating) this.pending = { rating, requestId: crypto.randomUUID() };
    this.busy.set(true);
    this.error.set('');
    try {
      this.status.set(
        await this.api.post<FlashcardStatusDto>(
          `/me/courses/${this.place().packId}/flashcards/recall`,
          { ...this.pending, unitId: this.card().id },
        ),
      );
      this.pending = null;
    } catch (e) {
      if (e instanceof ApiError && e.status && e.status < 500) {
        this.pending = null;
        this.store.activities.reload();
      }
      this.error.set(message(e));
    } finally {
      this.busy.set(false);
    }
  }
}
