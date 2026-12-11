import type { CourseCatalogDto } from '../../api-contracts';

export interface PracticeSelection {
  blueprintId: string;
  mode: string;
  focus: string;
  objectiveId: string;
}

export function blueprintsForMode(course: CourseCatalogDto, mode: string) {
  return mode === 'mock'
    ? course.blueprints
    : course.blueprints.filter((b) => !course.mockOnlyBlueprintIds?.includes(b.id));
}
