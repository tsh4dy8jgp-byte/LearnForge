import type { CourseNetwork, DesignMap, LabelSide, Objective } from '../api-contracts';

export interface MapSegment {
  /** The stop this stretch leads to; null after the last stop. */
  to: string | null;
  from: string | null;
  points: string;
}
export interface MapLineShape {
  id: string;
  title: string;
  code: string;
  color: string;
  planned: boolean;
  badge: { x: number; y: number };
  segments: MapSegment[];
}
export interface MapStopShape {
  id: string;
  title: string;
  x: number;
  top: number;
  bottom: number;
  interchange: boolean;
  side: LabelSide;
}
export interface MapShape {
  width: number;
  height: number;
  lines: MapLineShape[];
  stops: MapStopShape[];
}

// Each is at least 4.5:1 against white, because line codes are white text.
const colors = [
  '#0A5FB4', '#B42318', '#0B7A55', '#9A5400', '#8A3FA0', '#007A89',
  '#3B3F9E', '#4D6B00', '#A3205A', '#5B5B5B', '#7A4B2A', '#1F6F9A',
]; // prettier-ignore

export function lineColors(network: CourseNetwork, map?: DesignMap | null): Map<string, string> {
  return new Map(
    network.lines.map((line, i) => [
      line.id,
      map?.lines.find((l) => l.lineId === line.id)?.color ?? colors[i % colors.length],
    ]),
  );
}

/** Parallel lines with interchanges marked, for packs without a drawn map. */
export function simpleMap(network: CourseNetwork, objectives: Objective[]): DesignMap {
  const byId = new Map(objectives.map((o) => [o.id, o]));
  const depths = new Map<string, number>();
  const depth = (id: string): number => {
    const known = depths.get(id);
    if (known !== undefined) return known;
    const value = Math.max(-1, ...(byId.get(id)?.prerequisites ?? []).map(depth)) + 1;
    depths.set(id, value);
    return value;
  };
  // Every stop depends on the one before it on its line, so columns always grow along a line.
  // A stop moves right until nothing in its column touches the lines it spans.
  const columns = new Map<string, number>();
  const taken: Set<number>[] = [];
  const stops = [...new Set(network.lines.flatMap((l) => l.objectiveIds))];
  for (const id of stops.sort((a, b) => depth(a) - depth(b))) {
    const rows = network.lines.flatMap((l, i) => (l.objectiveIds.includes(id) ? [i] : []));
    const top = Math.min(...rows);
    const span = Array.from({ length: Math.max(...rows) - top + 1 }, (_, i) => top + i);
    let column =
      Math.max(-1, ...(byId.get(id)?.prerequisites ?? []).map((p) => columns.get(p) ?? -1)) + 1;
    while (span.some((row) => taken[column]?.has(row))) column++;
    taken[column] ??= new Set();
    for (const row of span) taken[column].add(row);
    columns.set(id, column);
  }
  const palette = lineColors(network);
  const x = (id: string) => 170 + columns.get(id)! * 150;
  const lines = network.lines.map((line, i) => {
    const y = 90 + i * 90;
    return {
      lineId: line.id,
      color: palette.get(line.id)!,
      path: [
        { x: x(line.objectiveIds[0]) - 110, y },
        ...line.objectiveIds.map((objectiveId) => ({ x: x(objectiveId), y, objectiveId })),
      ],
    };
  });
  return {
    width: Math.max(...lines.flatMap((l) => l.path.map((p) => p.x))) + 110,
    height: 90 + network.lines.length * 90,
    lines,
  };
}

export function mapShape(
  network: CourseNetwork,
  objectives: Objective[],
  map: DesignMap,
): MapShape {
  const titles = new Map(objectives.map((o) => [o.id, o.title]));
  const visits = new Map<string, { x: number; ys: number[] }>();
  const lines = network.lines.map((line): MapLineShape => {
    const drawn = map.lines.find((l) => l.lineId === line.id)!;
    const segments: MapSegment[] = [];
    let points: string[] = [];
    let from: string | null = null;
    for (const point of drawn.path) {
      points.push(`${point.x},${point.y}`);
      if (!point.objectiveId) continue;
      const visit = visits.get(point.objectiveId) ?? { x: point.x, ys: [] };
      visit.ys.push(point.y);
      visits.set(point.objectiveId, visit);
      if (points.length > 1)
        segments.push({ from, to: point.objectiveId, points: points.join(' ') });
      from = point.objectiveId;
      points = [`${point.x},${point.y}`];
    }
    if (points.length > 1) segments.push({ from, to: null, points: points.join(' ') });
    // The first point that is not a stop carries the line's code.
    const badge = drawn.path.find((p) => !p.objectiveId) ?? drawn.path[0];
    return {
      id: line.id,
      title: line.title,
      code: line.code,
      color: drawn.color,
      planned: !!line.planned,
      badge: { x: badge.x, y: badge.y },
      segments,
    };
  });
  const stops = [...visits].map(([id, visit]): MapStopShape => {
    const interchange = visit.ys.length > 1;
    return {
      id,
      title: titles.get(id) ?? id,
      x: visit.x,
      top: Math.min(...visit.ys),
      bottom: Math.max(...visit.ys),
      interchange,
      side: map.labels?.[id]?.side ?? (interchange ? 'right' : 'above'),
    };
  });
  // Left to right, so keyboard order follows the picture.
  stops.sort((a, b) => a.x - b.x || a.top - b.top);
  return { width: map.width, height: map.height, lines, stops };
}

/** The stretches to highlight: on each leg, from the stop before it to its last stop. */
export function routeSegments(
  shape: MapShape,
  legs: { lineId: string; objectiveIds: string[] }[],
): string[] {
  return legs.flatMap((leg) => {
    const stops = new Set(leg.objectiveIds);
    return (
      shape.lines
        .find((l) => l.id === leg.lineId)
        ?.segments.filter((s) => s.to && stops.has(s.to))
        .map((s) => s.points) ?? []
    );
  });
}
