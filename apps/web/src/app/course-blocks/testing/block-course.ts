import type { CourseCatalogDto, CourseDesign, StopProgress } from '../../api-contracts';
import { networkCourse } from '../../network/testing/network-course';
import { treeCourse } from '../../topic-tree/testing/tree-course';

const design: CourseDesign = {
  ...treeCourse.design!,
  view: 'blocks',
  blocks: [
    {
      id: 'start',
      short: 'Start',
      title: 'The start',
      rule: 'One after another.',
      ground: 'paper',
      inOneRow: 2,
      blocks: [
        { column: 0, row: 0, objectiveId: 'a1' },
        { column: 1, row: 0, objectiveId: 'b1' },
        { column: 2, row: 0, objectiveId: 'extra' },
        { column: 3, row: 0, objectiveId: 'meet' },
      ],
    },
    {
      id: 'end',
      short: 'End',
      title: 'The end',
      rule: 'Bring it together.',
      ground: 'ink',
      blocks: [
        { column: 0, row: 0, width: 4, objectiveId: 'later' },
        { column: 4, row: 0, blueprintId: 'test', after: ['meet', 'extra'] },
      ],
    },
  ],
  tree: [
    {
      title: 'Basics',
      topics: [
        { title: 'Beginning', objectiveIds: ['a1', 'b1', 'extra'] },
        { title: 'Together', objectiveIds: ['meet'] },
      ],
      screen: {
        title: 'The basics',
        summary: 'Two skills and where they meet.',
        ground: 'surface',
        joined: true,
        opening: {
          answer: { question: 'Why?', outer: 'Box', inner: 'Core', reply: 'So.', note: 'A note.' },
        },
        cards: [
          { column: 0, row: 0, objectiveId: 'a1' },
          { column: 1, row: 0, objectiveId: 'b1', code: 'return "for you"' },
          { column: 2, row: 0, objectiveId: 'extra' },
          { column: 0, row: 1, objectiveId: 'meet' },
          { column: 1, row: 1, crossCheckId: 'meet', title: 'Do they fit?' },
          { column: 2, row: 1, width: 2, blueprintId: 'test' },
        ],
      },
    },
    {
      title: 'Later on',
      objectiveIds: ['later'],
      screen: {
        title: 'Later on',
        summary: 'The last one.',
        ground: 'primary',
        cards: [{ column: 0, row: 0, objectiveId: 'later' }],
      },
    },
  ],
};

/** The made-up network course as a block map, with one optional topic that another topic names as a need. */
export const blockCourse: CourseCatalogDto = {
  ...networkCourse,
  objectives: [
    { id: 'a1', title: 'First of A', prerequisites: [] },
    { id: 'b1', title: 'First of B', prerequisites: ['a1'] },
    { id: 'extra', title: 'An extra', prerequisites: ['b1'], optional: true },
    { id: 'meet', title: 'Where they meet', prerequisites: ['b1'] },
    { id: 'later', title: 'Something later', prerequisites: ['meet', 'extra'] },
  ],
  lessons: ['a1', 'b1', 'extra', 'meet', 'later'].map((id, i) => ({
    id: id + '-lesson',
    title: 'Lesson ' + id,
    summary: 'About ' + id,
    objectiveIds: [id],
    minutes: 50 * (i + 1),
    blocks: [],
  })),
  blueprints: [
    {
      id: 'test',
      title: 'The test',
      count: 5,
      minutes: 20,
      size: 'short',
      objectiveIds: ['meet'],
      requiredKinds: [],
      objectiveWeights: {},
    },
  ],
  network: {
    lines: [
      { id: 'a', title: 'Line A', code: 'A', objectiveIds: ['a1', 'b1', 'meet', 'later'] },
      { id: 'b', title: 'Line B', code: 'B', objectiveIds: ['b1', 'extra', 'later'] },
    ],
  },
  design,
};

/** The first topics are done, in the order of the course. */
export function blockProgress(done: string[]): StopProgress[] {
  return blockCourse.objectives.map((o) => ({
    objectiveId: o.id,
    state: done.includes(o.id)
      ? 'done'
      : o.prerequisites.every((id) => done.includes(id) || id === 'extra')
        ? 'open'
        : 'ahead',
    detour: false,
    stopsAway: 0,
  }));
}
