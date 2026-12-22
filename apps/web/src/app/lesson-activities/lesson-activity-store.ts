import { httpResource } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import type { LessonActivitiesDto } from '../api-contracts';
import { Session } from '../authentication/session';

export interface LessonPlace {
  packId: string;
  lessonId: string;
}

// One request for every question and card of the open lesson. Provided by the lesson, and created with its first activity.
@Injectable()
export class LessonActivityStore {
  private readonly session = inject(Session);
  private readonly place = signal<LessonPlace | null>(null, {
    equal: (a, b) => a?.packId === b?.packId && a?.lessonId === b?.lessonId,
  });
  readonly signedIn = computed(() => !!this.session.user());
  readonly url = computed(() => {
    const place = this.place();
    return place && `/me/courses/${place.packId}/lessons/${place.lessonId}`;
  });
  readonly activities = httpResource<LessonActivitiesDto>(() =>
    this.signedIn() && this.url() ? `/api${this.url()}/activities` : undefined,
  );
  readonly value = computed(() =>
    this.activities.hasValue() ? this.activities.value() : undefined,
  );
  open(place: LessonPlace) {
    this.place.set(place);
  }
}
