import type { CourseCard } from '../api-contracts';

/** What the sections of a course follow from. A catalogue entry and a whole course both have it. */
export type FramedCourse = Pick<CourseCard, 'id' | 'title' | 'capabilities' | 'design'> & {
  /** Missing in a catalogue entry, which does not say what there is to practise. */
  blueprints?: readonly unknown[];
};

export interface CourseSection {
  id: 'map' | 'learn' | 'flashcards' | 'practice' | 'sources';
  title: string;
}

// A pack whose only questions are cross-checks has nothing to set up.
export const hasSessions = ({ blueprints, capabilities }: FramedCourse) =>
  blueprints?.length !== 0 && (capabilities.practice || capabilities.assessments);

/** The sections of a course, in the order of its tabs. A map that is a way into the course comes first. */
export function courseSections(
  course: FramedCourse,
  map: { title: string; first: boolean },
): CourseSection[] {
  const { lessons, practice, assessments, flashcards } = course.capabilities;
  const mapSection = { id: 'map', title: map.title } as const;
  return [
    ...(map.first ? [mapSection] : []),
    ...(lessons ? [{ id: 'learn', title: 'Lessons' } as const] : []),
    ...(map.first ? [] : [mapSection]),
    ...(flashcards ? [{ id: 'flashcards', title: 'Flashcards' } as const] : []),
    ...(hasSessions(course)
      ? [
          {
            id: 'practice',
            title: practice && assessments ? 'Practice & exams' : practice ? 'Practice' : 'Exams',
          } as const,
        ]
      : []),
    { id: 'sources', title: 'References' },
  ];
}
