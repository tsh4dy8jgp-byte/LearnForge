import type {
  CourseCatalogDto,
  CourseProgressDto,
  DesignPicture,
  StopProgress,
  StopState,
} from '../api-contracts';
import { met, stopStates } from '../network/course-progress-map';
import type { PackLook } from '../pack-design/pack-look';
import { directNeeds, topicMinutes } from '../topic-tree/topic-groups';

/** How a block looks. Every block opens at any time; the state is only advice. */
export type BlockState = 'done' | 'next' | 'ready' | 'later';

export interface BlockLink {
  path: string[];
  query?: Record<string, string>;
}

export interface BlockInfo {
  /** The objective or blueprint ID. */
  id: string;
  exam: boolean;
  optional: boolean;
  title: string;
  about: string;
  state: BlockState;
  /** "Done", "Next for you", "3 h 10" or "Exam, 48 min". */
  meta: string;
  /** What is best done first and is not done yet. */
  first: string[];
  link: BlockLink;
  picture?: DesignPicture | null;
}

/** "3 h 10", "3 h" or "40 min", in steps of ten minutes, because lesson times are estimates. */
export function clock(minutes: number): string {
  const rounded = Math.max(10, Math.round(minutes / 10) * 10);
  const hours = Math.floor(rounded / 60);
  const rest = rounded % 60;
  return hours ? `${hours} h${rest ? ' ' + rest : ''}` : `${rest} min`;
}

/** Where a learner stands on the block map of a course. */
export class BlockProgress {
  readonly blocks: ReadonlyMap<string, BlockInfo>;
  /** Titles of the parts of the map, by block. */
  readonly parts: ReadonlyMap<string, string>;
  readonly next?: BlockInfo;
  readonly hasOptional: boolean;
  /** Direct needs, for the lines on the map. */
  readonly needs: ReadonlyMap<string, string[]>;
  readonly states: ReadonlyMap<string, StopState>;

  constructor(
    course: CourseCatalogDto,
    progress: StopProgress[] | null | undefined,
    finishedExams: readonly string[] = [],
  ) {
    this.states = stopStates(course, progress);
    this.needs = directNeeds(course.objectives);
    const optional = new Set(course.objectives.filter((o) => o.optional).map((o) => o.id));
    const advice = directNeeds(course.objectives, (o) => !!o.optional);
    const stages = course.design?.blocks ?? [];
    const all = stages.flatMap((s) => s.blocks);
    const done = (id: string) => met(this.states.get(id)) || finishedExams.includes(id);
    // An exam names what comes before it in the design; an optional topic there counts as what it needs itself.
    const before = (id: string): string[] => {
      const exam = all.find((b) => b.blueprintId === id);
      if (!exam) return advice.get(id) ?? [];
      return [...new Set((exam.after ?? []).flatMap((n) => (optional.has(n) ? before(n) : [n])))];
    };
    const first = (id: string) => before(id).filter((n) => !done(n));
    const ids = all.map((b) => (b.objectiveId ?? b.blueprintId)!);
    const nextId = ids.find((id) => !optional.has(id) && !done(id) && !first(id).length);
    const titles = new Map<string, string>([
      ...course.objectives.map((o) => [o.id, o.title] as const),
      ...all
        .filter((b) => b.blueprintId)
        .map((b) => {
          const exam = course.blueprints.find((x) => x.id === b.blueprintId);
          return [b.blueprintId!, b.title ?? exam?.title ?? ''] as const;
        }),
    ]);
    this.blocks = new Map(
      all.map((block) => {
        const id = (block.objectiveId ?? block.blueprintId)!;
        const exam = course.blueprints.find((b) => b.id === block.blueprintId);
        const waiting = first(id);
        const state: BlockState = done(id)
          ? 'done'
          : id === nextId
            ? 'next'
            : waiting.length
              ? 'later'
              : 'ready';
        const minutes = topicMinutes(course, id);
        const time = exam ? `Exam, ${exam.minutes} min` : minutes ? clock(minutes) : '';
        const info: BlockInfo = {
          id,
          exam: !!exam,
          optional: optional.has(id),
          title: titles.get(id) ?? '',
          about: exam
            ? `${exam.count} questions in ${exam.minutes} minutes. You can take it at any time.`
            : (course.lessons.find((l) => l.objectiveIds.includes(id))?.summary ??
              course.objectives.find((o) => o.id === id)?.summary ??
              ''),
          state,
          meta: [
            state === 'done'
              ? this.states.get(id) === 'testedOut'
                ? 'Tested out'
                : 'Done'
              : state === 'next'
                ? 'Next for you'
                : time,
            optional.has(id) ? 'optional' : '',
          ]
            .filter(Boolean)
            .join(', '),
          first: waiting.map((n) => titles.get(n)!),
          link: exam ? examLink(course.id, id) : { path: ['/courses', course.id, 'stops', id] },
          picture: block.picture,
        };
        return [id, info];
      }),
    );
    this.parts = new Map(
      stages.flatMap((s) => s.blocks.map((b) => [(b.objectiveId ?? b.blueprintId)!, s.short])),
    );
    this.next = nextId ? this.blocks.get(nextId) : undefined;
    this.hasOptional = optional.size > 0;
  }

  /** How many topics are done, with or without the optional ones. Exams are not counted. */
  count(withOptional: boolean) {
    const topics = [...this.blocks.values()].filter(
      (b) => !b.exam && (withOptional || !b.optional),
    );
    return { done: topics.filter((b) => b.state === 'done').length, total: topics.length };
  }
}

/** Where the learner stands, for a course that opens on a block map in this look. */
export const blockProgress = (
  course: CourseCatalogDto | undefined,
  look: PackLook | null,
  progress: CourseProgressDto | undefined,
) =>
  course?.design?.blocks && course.design.tree && look?.view === 'blocks'
    ? new BlockProgress(course, progress?.stops, progress?.finishedExams ?? [])
    : undefined;

export const examLink = (courseId: string, blueprintId: string): BlockLink => ({
  path: ['/courses', courseId],
  query: { tab: 'practice', mode: 'mock', blueprint: blueprintId },
});
