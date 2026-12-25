import type {
  CourseCatalogDto,
  DesignScreen,
  DesignTopic,
  Objective,
  StopState,
} from '../api-contracts';
import { met } from '../network/course-progress-map';

export interface TopicEntry {
  /** The position in the tree, such as "1.2.0". */
  key: string;
  title: string;
  /** The titles of the branches above this entry. */
  above: string[];
  topics: TopicEntry[];
  /** Every objective of this entry and the entries below it. */
  objectiveIds: string[];
  /** The page of this entry in a course that opens on a block map. */
  screen?: DesignScreen | null;
}

/** The design's tree with the names, places and objectives the view needs. */
export function topicEntries(
  topics: DesignTopic[],
  above: string[] = [],
  parent = '',
): TopicEntry[] {
  return topics.map((topic, i) => {
    const key = parent + i;
    const inner = topicEntries(topic.topics ?? [], [...above, topic.title], key + '.');
    return {
      key,
      title: topic.title,
      above,
      topics: inner,
      objectiveIds: topic.objectiveIds ?? inner.flatMap((t) => t.objectiveIds),
      screen: topic.screen,
    };
  });
}

/** The entries that hold cards, in reading order. */
export function topicGroups(entries: TopicEntry[]): TopicEntry[] {
  return entries.flatMap((e) => (e.topics.length ? topicGroups(e.topics) : [e]));
}

export function groupOf(groups: TopicEntry[], objectiveId: string | undefined) {
  return groups.find((g) => objectiveId && g.objectiveIds.includes(objectiveId));
}

/**
 * What each objective needs directly, without what another of its needs already brings.
 * A skipped objective is replaced by what it needs itself, so an optional topic never holds up a later one.
 */
export function directNeeds(
  objectives: Objective[],
  skip: (objective: Objective) => boolean = () => false,
): Map<string, string[]> {
  const given = new Map(objectives.map((o) => [o.id, o]));
  const past = (ids: string[]): string[] =>
    ids.flatMap((id) => {
      const need = given.get(id);
      return need && skip(need) ? past(need.prerequisites) : [id];
    });
  const byId = new Map(
    objectives.map((o) => [o.id, { ...o, prerequisites: [...new Set(past(o.prerequisites))] }]),
  );
  const known = new Map<string, Set<string>>();
  const all = (id: string): Set<string> => {
    const found = known.get(id);
    if (found) return found;
    const ids = new Set<string>();
    known.set(id, ids);
    for (const need of byId.get(id)?.prerequisites ?? []) {
      ids.add(need);
      for (const further of all(need)) ids.add(further);
    }
    return ids;
  };
  return new Map(
    Array.from(byId.values(), (o) => [
      o.id,
      o.prerequisites.filter(
        (id) => !o.prerequisites.some((other) => other !== id && all(other).has(id)),
      ),
    ]),
  );
}

export const doneCount = (ids: string[], states: ReadonlyMap<string, StopState>) =>
  ids.filter((id) => met(states.get(id))).length;

/** The first open topic that is not done yet, in the order of the tree. Optional topics are the learner's choice. */
export function nextTopic(
  groups: TopicEntry[],
  states: ReadonlyMap<string, StopState>,
  objectives: Objective[],
) {
  const optional = new Set(objectives.filter((o) => o.optional).map((o) => o.id));
  return groups
    .flatMap((g) => g.objectiveIds)
    .find((id) => states.get(id) === 'open' && !optional.has(id));
}

/** Minutes of all lessons for an objective; unknown when one has no estimate. */
export function topicMinutes(course: CourseCatalogDto, objectiveId: string): number | undefined {
  const lessons = course.lessons.filter((l) => l.objectiveIds.includes(objectiveId));
  return lessons.length && lessons.every((l) => l.minutes)
    ? lessons.reduce((sum, l) => sum + l.minutes!, 0)
    : undefined;
}

/** The entries that have a page of their own in a course that opens on a block map. */
export function screenEntries(entries: TopicEntry[]): TopicEntry[] {
  return entries.flatMap((e) => (e.screen ? [e] : screenEntries(e.topics)));
}
