import { expect, type Locator, type Page } from '@playwright/test';
import { BrowserChecks } from '../support/browser-checks';

export class ActivitiesPage {
  private readonly browser: BrowserChecks;
  constructor(private readonly page: Page) {
    this.browser = new BrowserChecks(page);
  }

  async openLesson(packId: string, lessonId: string) {
    await this.page.goto(`/courses/${packId}?tab=learn&lesson=${lessonId}`);
    await expect(this.page.locator('lf-lesson-content')).toBeVisible();
  }

  /** A question block of the open lesson, or the open session's question. */
  question(name: string) {
    return this.page
      .locator('.content-block.question, .question-card')
      .filter({ hasText: name })
      .first();
  }

  async addCases(question: Locator, cases: [string, string][]) {
    for (const [i, [input, outcome]] of cases.entries()) {
      if (i) await question.getByRole('button', { name: 'Add a case' }).click();
      const row = question.locator('.case-rows li').nth(i);
      await row.locator('select').nth(0).selectOption(input);
      await row.locator('select').nth(1).selectOption(outcome);
    }
  }

  async writeTenWithKeyboard(question: Locator) {
    const pad = question.getByRole('application', { name: 'Writing square' });
    await pad.focus();
    const press = async (key: string, times = 1) => {
      for (let i = 0; i < times; i++) await pad.press(key);
    };
    await press('ArrowLeft', 7);
    await press('Space');
    await press('ArrowRight', 14);
    await press('Space');
    await press('ArrowLeft', 7);
    await press('ArrowUp', 7);
    await press('Space');
    await press('ArrowDown', 15);
    await press('Space');
    await expect(question.getByText('2 strokes', { exact: true })).toBeVisible();
  }

  /** Draws strokes with a pointer; coordinates are thousandths of the square. */
  async draw(question: Locator, strokes: [number, number][][]) {
    const pad = question.getByRole('application', { name: 'Writing square' });
    await pad.scrollIntoViewIfNeeded();
    for (const stroke of strokes) {
      const box = (await pad.boundingBox())!;
      const at = ([x, y]: [number, number]) =>
        [box.x + (x / 1000) * box.width, box.y + (y / 1000) * box.height] as const;
      await this.page.mouse.move(...at(stroke[0]));
      await this.page.mouse.down();
      for (const point of stroke.slice(1)) await this.page.mouse.move(...at(point), { steps: 6 });
      await this.page.mouse.up();
    }
  }

  async sure(question: Locator, level: 'Guessing' | 'Fairly sure' | 'Certain') {
    await question.getByRole('radio', { name: level }).check();
  }

  async check(question: Locator) {
    await question.getByRole('button', { name: 'Check answer' }).click();
  }

  async expectFeedback(question: Locator, text: string) {
    await expect(question.locator('.feedback')).toContainText(text);
  }

  async recall(rating: 'Again' | 'Hard' | 'Good' | 'Easy') {
    const card = this.page.locator('.lesson-recall');
    await card.getByRole('button', { name: 'Show the answer' }).click();
    await card.getByRole('button', { name: rating }).click();
    await expect(card).toContainText('Next review:');
  }

  async expectNoAttempts() {
    await this.page.goto('/attempts');
    await expect(this.page.getByRole('heading', { level: 1 })).toBeVisible();
    await expect(this.page.locator('main a[href^="/attempts/"]')).toHaveCount(0);
  }

  async expectFitsAt(widths: number[]) {
    for (const width of widths) {
      await this.browser.setViewport(width, 900);
      await this.browser.expectFitsViewport();
    }
  }

  async expectConfidenceRow(level: string, answered: number, correct: number) {
    const row = this.page.locator('.confidence-report tbody tr').filter({ hasText: level });
    await expect(row.locator('td')).toHaveText([
      String(answered),
      String(correct),
      String(answered - correct),
    ]);
  }

  async takeDetour(name: string) {
    await this.page.locator('.detours a').filter({ hasText: name }).click();
    await expect(this.page.locator('lf-lesson-content')).toBeVisible();
  }
}
