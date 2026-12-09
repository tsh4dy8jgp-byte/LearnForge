import { expect, type APIRequestContext } from '@playwright/test';
import type { CourseProgressDto } from '../../../src/app/api-contracts';

export class CourseApi {
  constructor(private readonly request: APIRequestContext) {}

  async expectPublicCatalogOmitsQuestions(packId: string) {
    const response = await this.request.get(`/api/catalog/${packId}`);
    await expect(response).toBeOK();
    const catalog: { questions?: unknown } = await response.json();
    expect(catalog.questions).toBeUndefined();
  }

  async expectRecallWithoutMastery(packId: string, introduced: number) {
    const response = await this.request.get(`/api/me/courses/${packId}`);
    await expect(response).toBeOK();
    const progress: CourseProgressDto = await response.json();
    expect(progress.flashcards?.introduced).toBe(introduced);
    expect(progress.objectives.every((objective) => objective.state === 'notStarted')).toBe(true);
  }
}
