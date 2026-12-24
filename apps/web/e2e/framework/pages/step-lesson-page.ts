import { expect, type Page } from '@playwright/test';

/** A stop whose course uses the step-by-step lesson design. */
export class StepLessonPage {
  constructor(private readonly page: Page) {}

  async open(packId: string, stopId: string, part?: string) {
    await this.page.goto(`/courses/${packId}/stops/${stopId}${part ? '?part=' + part : ''}`);
    await expect(this.page.getByRole('heading', { level: 1 })).toBeVisible();
  }

  async expectTitle(title: string) {
    await expect(this.page.getByRole('heading', { level: 1, name: title })).toBeVisible();
  }

  async expectPart(title: string, status: string) {
    await expect(this.page.locator('.step-cards li').filter({ hasText: title })).toContainText(
      status,
    );
  }

  /** Presses a button with the keyboard only. */
  async press(name: string) {
    const button = this.page.getByRole('button', { name, exact: true });
    await button.focus();
    await button.press('Enter');
  }

  async expectStep(title: string, line?: string) {
    await expect(this.page.locator('.step-band')).toHaveText(title);
    if (line) await expect(this.page.locator('.step-line.on code')).toHaveText(line);
  }

  /** The band beside the program and the marked line are one stripe. */
  async expectOneBand() {
    await expect(async () => {
      const left = (await this.page.locator('.step-band').boundingBox())!;
      const right = (await this.page.locator('.step-line.on').boundingBox())!;
      expect(Math.abs(left.y - right.y)).toBeLessThan(1.5);
      expect(Math.abs(left.height - right.height)).toBeLessThan(1.5);
      expect(Math.abs(left.x + left.width - right.x)).toBeLessThan(1.5);
    }).toPass();
  }

  /** Moves the given lines to the top, in this order, from whatever order the page shows. */
  async putInOrder(lines: string[]) {
    const code = this.page.locator('.step-order .step-line:has(button) code');
    for (const [place, line] of lines.entries())
      for (;;) {
        const now = (await code.allTextContents()).map((text) => text.trim()).indexOf(line);
        expect(now).toBeGreaterThanOrEqual(place);
        if (now === place) break;
        await this.press('Move up: ' + line);
        await expect(code.nth(now - 1)).toHaveText(line);
      }
  }

  async expectText(text: string) {
    await expect(this.page.locator('main')).toContainText(text);
  }

  async expectNoText(text: string) {
    await expect(this.page.locator('main')).not.toContainText(text);
  }

  async expectCode(visible: boolean) {
    await expect(this.page.locator('.step-code')).toHaveCount(visible ? 1 : 0);
  }

  async expectRows(count: number) {
    await expect(this.page.locator('.step-row')).toHaveCount(count);
  }

  /** What the browser receives before an answer holds no solution and no feedback. */
  async expectNoAnswersIn(packId: string, lessonId: string, secrets: string[]) {
    const response = await this.page.request.get(
      `/api/me/courses/${packId}/lessons/${lessonId}/activities`,
    );
    await expect(response).toBeOK();
    const body = await response.text();
    for (const secret of ['correct', 'explanation', 'mistakes', ...secrets])
      expect(body).not.toContain(secret);
  }

  async screenshot(filename: string) {
    await this.page.screenshot({ path: `test-results/${filename}`, fullPage: true });
  }
}
