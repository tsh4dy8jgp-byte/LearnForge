import type { CourseCatalogDto, StopProgress, StopState } from '../api-contracts';

/** Stop states, with a signed-out visitor standing at the start of every line. */
export function stopStates(
  course: CourseCatalogDto,
  stops: StopProgress[] | null | undefined,
): Map<string, StopState> {
  if (stops?.length) return new Map(stops.map((s) => [s.objectiveId, s.state]));
  const open = new Set(
    (course.network?.lines ?? []).filter((l) => !l.planned).flatMap((l) => l.objectiveIds),
  );
  return new Map(
    course.objectives.map((o) => [
      o.id,
      !open.has(o.id) ? 'planned' : o.prerequisites.length ? 'ahead' : 'open',
    ]),
  );
}

export const met = (state: StopState | undefined) => state === 'done' || state === 'testedOut';
