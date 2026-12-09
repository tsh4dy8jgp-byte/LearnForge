import { expect, type Page } from '@playwright/test';

export class DashboardPage {
  constructor(private readonly page: Page) {}

  async expectWelcome(displayName: string) {
    await expect(
      this.page.getByRole('heading', { name: `Welcome back, ${displayName}.` }),
    ).toBeVisible();
  }

  async exploreCourses() {
    await this.page.getByRole('link', { name: 'Explore your courses' }).click();
  }

  async expectNoCourses() {
    await expect(this.page.getByRole('heading', { name: 'No courses yet.' })).toBeVisible();
  }

  async expectMyCourses() {
    await expect(this.page.getByRole('heading', { name: 'My courses' })).toBeVisible();
  }

  async expectCourse(title: string) {
    await expect(this.course(title)).toBeVisible();
  }

  async expectCourseProgress(title: string) {
    const course = this.course(title);
    await expect(course.locator('.next-steps li').first()).toBeVisible();
    await expect(
      course.locator('lf-mastery-badge').filter({ hasNotText: 'Not started' }).first(),
    ).toBeVisible();
  }

  private course(title: string) {
    return this.page.locator('.path-panel').filter({ hasText: title });
  }
}
