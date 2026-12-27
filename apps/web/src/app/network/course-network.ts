import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import type { CourseCatalogDto, CourseRoute, StopProgress } from '../api-contracts';
import { message } from '../http/api-error';
import { PackLooks } from '../pack-design/pack-look';
import { met, stopStates } from './course-progress-map';
import { lineColors } from './network-geometry';
import { NetworkMap } from './network-map';
import { minutesText, plural, stopWords } from './stop-words';

// The network view of a course: choose a destination, see the route, or read the same stops as a list.
@Component({
  selector: 'lf-course-network',
  imports: [NetworkMap, RouterLink],
  templateUrl: './course-network.html',
})
export class CourseNetworkView {
  private readonly router = inject(Router);
  private readonly looks = inject(PackLooks);
  readonly course = input.required<CourseCatalogDto>();
  readonly progress = input<StopProgress[] | null>();
  readonly signedIn = input.required<boolean>();
  /** False while a signed-in learner's progress is still loading. */
  readonly ready = input(true);
  /** The destination from the address, so a route can be shared and Back works. */
  readonly to = input<string>();

  protected readonly words = stopWords;
  protected readonly met = met;
  protected readonly plural = plural;
  protected readonly minutesText = minutesText;
  // Turning pack designs off falls back to the simple map.
  protected readonly map = computed(() =>
    this.looks.resolve(this.course().design) ? this.course().design?.map : null,
  );
  protected readonly states = computed(() => stopStates(this.course(), this.progress()));
  protected readonly details = computed(
    () => new Map((this.progress() ?? []).map((s) => [s.objectiveId, s])),
  );
  protected readonly titles = computed(
    () => new Map(this.course().objectives.map((o) => [o.id, o.title])),
  );
  protected readonly lines = computed(() => {
    const colors = lineColors(this.course().network!, this.map());
    const objectives = new Map(this.course().objectives.map((o) => [o.id, o]));
    return this.course().network!.lines.map((line) => ({
      ...line,
      color: colors.get(line.id)!,
      stops: line.objectiveIds.map((id) => objectives.get(id)!),
    }));
  });
  protected readonly available = computed(() => this.lines().filter((l) => !l.planned));
  protected readonly planned = computed(() =>
    this.lines()
      .filter((l) => l.planned)
      .map((line) => ({
        ...line,
        start: line.stops.find((s) => this.states().get(s.id) !== 'planned'),
        stops: line.stops.filter((s) => this.states().get(s.id) === 'planned'),
      })),
  );
  protected readonly interchanges = computed(() => {
    const visits = this.available().flatMap((l) => l.objectiveIds);
    return new Set(visits.filter((id, i) => visits.indexOf(id) !== i));
  });
  /** The nearest interchange still to reach; in pack order for a visitor. */
  protected readonly suggested = computed(() => {
    const waiting = this.course().objectives.filter(
      (o) => this.interchanges().has(o.id) && !met(this.states().get(o.id)),
    );
    const away = (id: string) => this.details().get(id)?.stopsAway ?? 0;
    return waiting.sort((a, b) => away(a.id) - away(b.id))[0]?.id;
  });
  protected readonly destination = computed(() => {
    const asked = this.to();
    return asked && this.titles().has(asked) ? asked : this.suggested();
  });
  protected readonly destinationState = computed(() => this.states().get(this.destination() ?? ''));
  protected readonly destinationSummary = computed(
    () => this.course().objectives.find((o) => o.id === this.destination())?.summary,
  );
  protected readonly plan = httpResource<CourseRoute>(() => {
    const to = this.destination();
    const state = this.destinationState();
    if (!to || !this.ready() || met(state) || state === 'planned') return undefined;
    const base = this.signedIn() ? '/api/me/courses/' : '/api/catalog/';
    return `${base}${this.course().id}/route?to=${encodeURIComponent(to)}`;
  });
  protected readonly route = computed(() => (this.plan.hasValue() ? this.plan.value() : undefined));
  protected readonly routeError = computed(() =>
    this.plan.error() ? message(this.plan.error()) : '',
  );
  protected readonly first = computed(() => this.route()?.legs[0]?.objectiveIds[0]);

  protected line(id: string) {
    return this.lines().find((l) => l.id === id)!;
  }
  protected choose(id: string) {
    void this.router.navigate(['/courses', this.course().id], {
      queryParams: { tab: 'map', to: id },
    });
  }
  protected chosen(event: Event) {
    this.choose((event.target as HTMLSelectElement).value);
  }
}
