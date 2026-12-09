import { expect, type Page } from '@playwright/test';

export class LibraryPage {
  constructor(private readonly page: Page) {}

  async openCourse(title: string) {
    await this.page
      .getByRole('link')
      .filter({ has: this.page.getByRole('heading', { name: title, exact: true }) })
      .click();
  }

  async expectCoursesVisible() {
    await expect(this.page.locator('.course-card').first()).toBeVisible();
  }
}
