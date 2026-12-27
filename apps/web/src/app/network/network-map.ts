import { Component, computed, input, output } from '@angular/core';
import type { CourseCatalogDto, CourseRoute, DesignMap, StopState } from '../api-contracts';
import { met } from './course-progress-map';
import { mapShape, routeSegments, simpleMap } from './network-geometry';
import { list, stopWords } from './stop-words';

// One SVG draws the lines and is hidden from assistive technology; the stops are real buttons with full names.
@Component({
  selector: 'lf-network-map',
  templateUrl: './network-map.html',
})
export class NetworkMap {
  readonly course = input.required<CourseCatalogDto>();
  readonly map = input<DesignMap | null>();
  readonly states = input.required<Map<string, StopState>>();
  readonly route = input<CourseRoute>();
  readonly destination = input<string>();
  readonly choose = output<string>();

  protected readonly shape = computed(() => {
    const { network, objectives } = this.course();
    return mapShape(network!, objectives, this.map() ?? simpleMap(network!, objectives));
  });
  protected readonly onRoute = computed(
    () => new Set((this.route()?.legs ?? []).flatMap((leg) => leg.objectiveIds)),
  );
  protected readonly highlight = computed(() =>
    routeSegments(this.shape(), this.route()?.legs ?? []),
  );
  protected readonly lines = computed(() =>
    this.shape().lines.map((line) => ({
      ...line,
      segments: line.segments.map((s) => ({
        points: s.points,
        reached: !!s.to && (met(this.states().get(s.to)) || this.states().get(s.to) === 'open'),
        routed: !!s.to && this.onRoute().has(s.to),
      })),
    })),
  );
  protected readonly stops = computed(() =>
    this.shape().stops.map((stop) => {
      const lines = this.shape().lines.filter((l) =>
        this.course()
          .network!.lines.find((n) => n.id === l.id)!
          .objectiveIds.includes(stop.id),
      );
      const state = this.states().get(stop.id) ?? 'ahead';
      const routed = this.onRoute().has(stop.id);
      const kind = stop.interchange ? 'interchange for ' : '';
      return {
        ...stop,
        state,
        routed,
        color: lines[0].color,
        name: `${stop.title}, ${kind}${list(lines.map((l) => l.title))}, ${stopWords[state].toLowerCase()}${routed ? ', on your route' : ''}`,
      };
    }),
  );
}
