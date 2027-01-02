import { DecimalPipe } from '@angular/common';
import { Component, computed, effect, inject, input, linkedSignal, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { Answer, Confidence, InlineResultDto } from '../api-contracts';
import { describeExpected, hasResponse } from '../assessment/answer-description';
import { ConfidencePicker } from '../assessment/confidence-picker';
import { GradeDetails } from '../assessment/grade-details';
import { QuestionInput } from '../assessment/question-input';
import { ApiClient } from '../http/api-client';
import { ApiError, message } from '../http/api-error';
import { LineOrder } from '../step-lessons/line-order';
import { LessonActivityStore, LessonPlace } from './lesson-activity-store';

const empty: Answer = { selected: [], slots: {} };

// A question inside a lesson. The server grades it at once; only the first try counts.
@Component({
  selector: 'lf-lesson-question',
  imports: [RouterLink, DecimalPipe, QuestionInput, ConfidencePicker, GradeDetails, LineOrder],
  template: `
    @if (!store.signedIn()) {
      <p class="muted">
        <a class="text-link" routerLink="/sign-in">Sign in</a> to try this question.
      </p>
    } @else if (store.activities.error(); as e) {
      <p class="alert error" role="alert">{{ errorText(e) }}</p>
      <button class="button secondary" (click)="store.activities.reload()">Try again</button>
    } @else if (question()?.order && question(); as q) {
      <p class="prompt-text lesson-prompt">{{ q.prompt }}</p>
      <lf-line-order [question]="q" [result]="result()" [busy]="busy()" (run)="check($event)" />
      @if (error()) {
        <p class="alert error" role="alert">{{ error() }}</p>
      }
    } @else if (question(); as q) {
      <p class="prompt-text lesson-prompt">{{ q.prompt }}</p>
      <lf-question-input
        #questionInput
        [question]="q"
        [answer]="answer()"
        [disabled]="busy() || !!result()"
        [saves]="false"
        (changed)="answer.set($event)"
      />
      @if (result(); as r) {
        <div class="feedback" role="status" [class.correct]="r.grade.fullyCorrect">
          <strong
            >{{ r.grade.fullyCorrect ? 'Correct' : 'Keep building' }} ·
            {{ r.grade.earned | number: '1.0-2' }} / {{ r.grade.possible }}</strong
          >
          <lf-grade-details [grade]="r.grade" />
          <p>{{ r.grade.explanation }}</p>
          <p class="small">Expected: {{ expected(q, r.grade) }}</p>
          @if (!r.counted) {
            <p class="small">Your first try is the one that counts toward your progress.</p>
          }
        </div>
        <button class="button secondary" (click)="again()">Try it again</button>
      } @else {
        <lf-confidence-picker
          [name]="q.id"
          [value]="confidence()"
          [disabled]="busy()"
          (changed)="confidence.set($event)"
        />
        @if (error()) {
          <p class="alert error" role="alert">{{ error() }}</p>
        }
        <button class="button" [disabled]="busy()" (click)="check(questionInput.answerForCheck())">
          {{ busy() ? 'Checking…' : 'Check answer' }}
        </button>
      }
    } @else {
      <p class="muted" role="status">Loading the question…</p>
    }
  `,
})
export class LessonQuestion {
  readonly place = input.required<LessonPlace>();
  readonly questionId = input.required<string>();
  protected readonly store = inject(LessonActivityStore);
  private readonly api = inject(ApiClient);
  protected readonly errorText = message;
  protected readonly expected = describeExpected;
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly question = computed(() =>
    this.store.value()?.questions.find((q) => q.id === this.questionId()),
  );
  protected readonly result = linkedSignal<InlineResultDto | undefined>(
    () => this.store.value()?.results[this.questionId()],
  );
  protected readonly answer = linkedSignal<Answer>(
    () => this.store.value()?.results[this.questionId()]?.answer ?? empty,
  );
  protected readonly confidence = signal<Confidence | null>(null);
  // Kept until the server answers, so a retry after a lost reply is the same try.
  private pending: { key: string; requestId: string } | null = null;

  constructor() {
    effect(() => this.store.open(this.place()));
  }
  protected again() {
    this.result.set(undefined);
    this.answer.set(empty);
    this.confidence.set(null);
  }
  protected async check(given: Answer) {
    if (!hasResponse(given)) {
      this.error.set('Answer the question first.');
      return;
    }
    const answer = this.confidence() ? { ...given, confidence: this.confidence() } : given;
    const key = JSON.stringify(answer);
    if (this.pending?.key !== key) this.pending = { key, requestId: crypto.randomUUID() };
    this.answer.set(given);
    this.busy.set(true);
    this.error.set('');
    try {
      const result = await this.api.post<InlineResultDto>(this.store.url() + '/answers', {
        requestId: this.pending.requestId,
        version: this.store.value()!.version,
        questionId: this.questionId(),
        answer,
      });
      this.pending = null;
      this.result.set(result);
    } catch (e) {
      if (e instanceof ApiError && e.status && e.status < 500) this.pending = null;
      this.error.set(message(e));
    } finally {
      this.busy.set(false);
    }
  }
}
