import { expect, type Page } from '@playwright/test';

export class BrowserChecks {
  constructor(private readonly page: Page) {}

  async setViewport(width: number, height: number) {
    await this.page.setViewportSize({ width, height });
  }

  async expectFitsViewport() {
    await expect
      .poll(() => this.page.evaluate(() => document.documentElement.scrollWidth <= innerWidth))
      .toBe(true);
  }

  async screenshot(filename: string) {
    await this.page.screenshot({ path: `test-results/${filename}`, fullPage: true });
  }

  async scrollToTop() {
    await this.page.evaluate(() => window.scrollTo(0, 0));
  }
}
