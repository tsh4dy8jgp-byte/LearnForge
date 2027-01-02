import { httpResource } from '@angular/common/http';
import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AttemptState } from './attempt-state';
import { ActiveSession } from './active-session';
import { AttemptResults } from './attempt-results';
import { Icon } from '../icons/icon';
import type { CourseCard, CourseCatalogDto } from '../api-contracts';
import { CourseFrame } from '../course-frame/course-frame';
import { CrossCheckSession } from '../cross-check/cross-check-session';
import { PackDesign } from '../pack-design/pack-design';

@Component({
  imports: [RouterLink, ActiveSession, AttemptResults, Icon, CrossCheckSession, PackDesign],
  providers: [AttemptState],
  templateUrl: './attempt-page.html',
})
export class AttemptPage {
  protected readonly state = inject(AttemptState);
  private readonly learningPack = computed(() => {
    const attempt = this.state.attempt();
    return attempt?.mode === 'learn' ? attempt.packId : undefined;
  });
  private readonly catalog = httpResource<CourseCatalogDto>(() =>
    this.learningPack() ? `/api/catalog/${this.learningPack()}` : undefined,
  );
  protected readonly course = computed(() =>
    this.catalog.hasValue() ? this.catalog.value() : undefined,
  );
  // A timed mock never waits for its look, and does without the lessons: the list of courses is enough for both.
  // Its own signal, because every saved answer changes the attempt and must not load the list again.
  private readonly isMock = computed(() => this.state.attempt()?.mode === 'mock');
  private readonly courses = httpResource<CourseCard[]>(() =>
    this.isMock() ? '/api/catalog' : undefined,
  );
  private readonly mockCourse = computed(() =>
    this.courses.hasValue()
      ? (this.courses.value().find((c) => c.id === this.state.attempt()?.packId) ?? null)
      : undefined,
  );
  protected readonly frame = inject(CourseFrame);
  // A cross-check that was just passed stays open on its verdict; reopened later, it shows as a result.
  protected readonly crossCheck = computed(() => {
    const attempt = this.state.attempt();
    return (
      attempt?.focus === 'crossCheck' && (attempt.status === 'inProgress' || this.state.ranHere())
    );
  });

  constructor() {
    this.frame.follow(() => {
      const course = this.course() ?? this.mockCourse();
      if (!course)
        return course === null || this.catalog.error() || this.courses.error() || this.failed()
          ? null
          : undefined;
      const { mode, status } = this.state.attempt()!;
      return { course, quiet: mode === 'mock' && status === 'inProgress' };
    });
  }
  private failed() {
    return !!this.state.error() && !this.state.attempt();
  }
}
