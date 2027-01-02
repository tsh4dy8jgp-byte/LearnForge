import type { CourseCatalogDto, StopState } from '../api-contracts';
import { met } from '../network/course-progress-map';
import { list, plural } from '../network/stop-words';
import type { StopLine } from '../step-lessons/step-stop';
import { directNeeds, groupOf, topicEntries, topicGroups } from './topic-groups';

export interface TopicPlace {
  /** The group, for example "Tools and approval". */
  group: string;
  /** "Topic 14 of 87, in Tools and approval", with ", optional" where it is. */
  text: string;
  /** What the topic builds on and how much of it is left; empty when nothing is. */
  waiting: string;
  /** Where to begin when something is left. */
  begin?: Pick<StopLine, 'nextToDo' | 'nextToDoTitle'>;
  /** The topics that build directly on this one. */
  next: Pick<StopLine, 'id' | 'title' | 'opens' | 'opensId'>[];
}

/** Where a topic stands in a course that opens on a topic tree. */
export function topicPlace(
  course: CourseCatalogDto,
  states: ReadonlyMap<string, StopState>,
  objectiveId: string,
): TopicPlace | undefined {
  const groups = topicGroups(topicEntries(course.design?.tree ?? []));
  const group = groupOf(groups, objectiveId);
  if (!group) return undefined;
  const order = groups.flatMap((g) => g.objectiveIds);
  const titles = new Map(course.objectives.map((o) => [o.id, o.title]));
  const needs = directNeeds(course.objectives, (o) => !!o.optional);
  const before = new Set<string>();
  const collect = (id: string) => {
    for (const need of needs.get(id) ?? [])
      if (!before.has(need)) {
        before.add(need);
        collect(need);
      }
  };
  collect(objectiveId);
  const left = order.filter((id) => before.has(id) && !met(states.get(id)));
  const begin = left.find((id) => states.get(id) === 'open') ?? left[0];
  const direct = (needs.get(objectiveId) ?? []).map((id) => titles.get(id)!);
  const optional = course.objectives.find((o) => o.id === objectiveId)?.optional;
  return {
    group: group.title,
    text: `Topic ${order.indexOf(objectiveId) + 1} of ${order.length}, in ${group.title}${optional ? ', optional' : ''}`,
    waiting: left.length
      ? `This topic builds on ${list(direct)}, and you have ${plural(left.length, 'topic')} to go before it.`
      : '',
    begin: begin ? { nextToDo: begin, nextToDoTitle: titles.get(begin) } : undefined,
    next: order
      .filter((id) => needs.get(id)?.includes(objectiveId))
      .map((id) => ({
        id,
        title: groupOf(groups, id)!.title,
        opens: titles.get(id),
        opensId: id,
      })),
  };
}
