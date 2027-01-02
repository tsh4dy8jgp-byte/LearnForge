import { inject, Injectable } from '@angular/core';
import { Session } from '../authentication/session';
import type { LessonPlace } from '../lesson-activities/lesson-activity-store';

export interface StepPosition {
  at: number;
  of: number;
  /** The chosen case of a walk or a flow. */
  run?: number;
  /** The section of a reading lesson. */
  section?: string;
}

// Where a learner stopped inside a lesson, kept in this browser only. It is a convenience and never counts as progress.
@Injectable({ providedIn: 'root' })
export class StepPositions {
  private readonly session = inject(Session);

  get(place: LessonPlace): StepPosition | null {
    try {
      const saved = JSON.parse(
        localStorage.getItem(this.key(place)) ?? 'null',
      ) as StepPosition | null;
      return saved && Number.isInteger(saved.at) && Number.isInteger(saved.of) ? saved : null;
    } catch {
      return null;
    }
  }
  set(place: LessonPlace, position: StepPosition) {
    try {
      localStorage.setItem(this.key(place), JSON.stringify(position));
    } catch {
      // Private windows can refuse storage. The lesson then starts at its beginning.
    }
  }
  private key(place: LessonPlace) {
    return `learnforge.step:${this.session.user()?.id ?? 'visitor'}:${place.packId}:${place.lessonId}`;
  }
}
