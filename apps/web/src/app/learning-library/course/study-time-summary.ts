import { Component, computed, input } from '@angular/core';
import type { StudyTime } from '../../api-contracts';
import { list } from '../../network/stop-words';

/** "287 hours", "1 hour", "40 minutes": whole hours, because these are estimates. */
export function roughTime(minutes: number): string {
  if (minutes < 60) return `${minutes} minutes`;
  const hours = Math.round(minutes / 60);
  return `${hours} ${hours === 1 ? 'hour' : 'hours'}`;
}

// How long the whole course takes, and what the time is made of.
@Component({
  selector: 'lf-study-time',
  template: `<p class="study-time">
    <strong>About {{ total() }} for the whole course</strong>
    <span class="muted small"
      >{{ parts() }}. These are estimates.
      @if (left(); as minutes) {
        You have about {{ rough(minutes) }} of lessons left.
      }
    </span>
  </p>`,
})
export class StudyTimeSummary {
  readonly time = input.required<StudyTime>();
  /** Minutes of lessons not completed yet. */
  readonly left = input<number>();
  protected readonly rough = roughTime;
  protected readonly total = computed(() => roughTime(this.time().total));
  protected readonly parts = computed(() => {
    const t = this.time();
    return list(
      (
        [
          [t.lessons, t.labs ? 'reading' : 'lessons'],
          [t.labs, 'labs'],
          [t.exercises, 'exercises'],
          [t.crossChecks, 'cross-checks'],
          [t.practice, 'answering each practice question once'],
        ] as const
      )
        .filter(([minutes]) => minutes)
        .map(([minutes, name]) => `${roughTime(minutes)} of ${name}`),
    );
  });
}
