import type { CourseCatalogDto, DesignTopic, Objective, StopState } from '../api-contracts';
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

/** What each objective needs directly, without what another of its needs already brings. */
export function directNeeds(objectives: Objective[]): Map<string, string[]> {
  const byId = new Map(objectives.map((o) => [o.id, o]));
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
    objectives.map((o) => [
      o.id,
      o.prerequisites.filter(
        (id) => !o.prerequisites.some((other) => other !== id && all(other).has(id)),
      ),
    ]),
  );
}

export const doneCount = (ids: string[], states: ReadonlyMap<string, StopState>) =>
  ids.filter((id) => met(states.get(id))).length;

/** The first open topic that is not done yet, in the order of the tree. */
export function nextTopic(groups: TopicEntry[], states: ReadonlyMap<string, StopState>) {
  return groups.flatMap((g) => g.objectiveIds).find((id) => states.get(id) === 'open');
}

/** Minutes of all lessons for an objective; unknown when one has no estimate. */
export function topicMinutes(course: CourseCatalogDto, objectiveId: string): number | undefined {
  const lessons = course.lessons.filter((l) => l.objectiveIds.includes(objectiveId));
  return lessons.length && lessons.every((l) => l.minutes)
    ? lessons.reduce((sum, l) => sum + l.minutes!, 0)
    : undefined;
}
