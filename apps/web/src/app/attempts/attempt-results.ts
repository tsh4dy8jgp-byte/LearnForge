import { Component, computed, input } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Attempt, CourseCatalogDto } from '../api-contracts';
import { describeAnswer, describeExpected } from '../assessment/answer-description';
import { confidenceWords } from '../assessment/confidence';
import { isLongText } from '../assessment/long-text';
import { GradeDetails } from '../assessment/grade-details';
import { Icon } from '../icons/icon';

@Component({
  selector: 'lf-attempt-results',
  imports: [RouterLink, DatePipe, DecimalPipe, GradeDetails, Icon],
  host: { style: 'display: contents' },
  templateUrl: './attempt-results.html',
})
export class AttemptResults {
  readonly attempt = input.required<Attempt>();
  /** Loaded for learning sessions only; a mock's detours open the course map instead of a lesson. */
  readonly course = input<CourseCatalogDto>();
  protected readonly words = confidenceWords;
  // Certain and wrong is the most useful thing to look at again.
  protected readonly detours = computed(() => {
    const { questions, objectives, answers, results } = this.attempt();
    const missed = questions.filter(
      (q) => answers[q.id]?.confidence === 'certain' && results?.[q.id]?.fullyCorrect === false,
    );
    return [...new Set(missed.flatMap((q) => q.objectiveIds))]
      .map((id) => objectives.find((o) => o.id === id))
      .filter((o) => !!o)
      .map((o) => {
        const lesson = this.course()?.lessons.find((l) => l.objectiveIds.includes(o.id));
        return {
          ...o,
          lesson: lesson?.title,
          query: lesson ? { tab: 'learn', lesson: lesson.id } : { tab: 'map', to: o.id },
        };
      });
  });
  protected readonly describe = describeAnswer;
  protected readonly expected = describeExpected;
  protected readonly isLong = isLongText;

  protected caseOf(id?: string | null) {
    return id ? this.attempt().scenarios.find((s) => s.id === id) : undefined;
  }
}
