import type { CourseCatalogDto, StopProgress } from '../../api-contracts';

/** Two open lines that meet at "meet", and a planned line that leaves from it. */
export const networkCourse: CourseCatalogDto = {
  id: 'made-up',
  title: 'A made-up network',
  description: 'Two skills that meet',
  version: '1.0.0',
  license: 'CC0-1.0',
  profile: 'hybrid',
  goal: 'completion',
  capabilities: { lessons: true, practice: true, assessments: false },
  objectives: [
    { id: 'a1', title: 'First of A', prerequisites: [] },
    { id: 'b1', title: 'First of B', prerequisites: [] },
    { id: 'meet', title: 'Where they meet', prerequisites: ['a1', 'b1'] },
    { id: 'later', title: 'Something later', prerequisites: ['meet'], summary: 'Not written yet.' },
  ],
  lessons: ['a1', 'b1', 'meet'].map((id) => ({
    id: id + '-lesson',
    title: 'Lesson ' + id,
    summary: 'About ' + id,
    objectiveIds: [id],
    blocks: [],
  })),
  sources: [],
  questionCount: 1,
  blueprints: [],
  readiness: {
    shortAttempts: 5,
    fullAttempts: 3,
    threshold: 90,
    lookbackDays: 90,
    minimumFreshPercent: 100,
  },
  network: {
    lines: [
      { id: 'a', title: 'Line A', code: 'A', objectiveIds: ['a1', 'meet'] },
      { id: 'b', title: 'Line B', code: 'B', objectiveIds: ['b1', 'meet'] },
      { id: 'c', title: 'Line C', code: 'C', objectiveIds: ['meet', 'later'], planned: true },
    ],
  },
  crossCheckObjectiveIds: ['meet'],
};

export const networkProgress: StopProgress[] = [
  { objectiveId: 'a1', state: 'done', detour: false, stopsAway: 0 },
  { objectiveId: 'b1', state: 'open', detour: true, stopsAway: 1 },
  { objectiveId: 'meet', state: 'ahead', detour: false, stopsAway: 2 },
  { objectiveId: 'later', state: 'planned', detour: false, stopsAway: 0 },
];
