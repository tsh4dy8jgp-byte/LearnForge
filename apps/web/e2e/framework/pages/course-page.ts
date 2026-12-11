import { expect, type Page } from '@playwright/test';
import type { CourseTab } from '../types/course-tab';
import type { FeedbackMode } from '../types/feedback-mode';

export class CoursePage {
  constructor(private readonly page: Page) {}

  async open(
    packId: string,
    query?: { tab: 'practice' | 'flashcards'; mode?: FeedbackMode; blueprint?: string },
  ) {
    const params = query ? '?' + new URLSearchParams(query).toString() : '';
    await this.page.goto(`/courses/${packId}${params}`);
  }

  async expectOpen(title: string) {
    await expect(this.page.getByRole('heading', { name: title, exact: true })).toBeVisible();
  }

  async expectOpenForPack(packId: string) {
    await expect(this.page).toHaveURL(new URL(`/courses/${packId}`, this.page.url()).href);
  }

  async expectTitle(title: string) {
    await expect(this.page).toHaveTitle(title);
  }

  async expectLessonVisible() {
    await expect(this.page.locator('.reading')).toBeVisible();
  }

  async completeLesson() {
    await this.page.getByRole('button', { name: 'Mark as complete' }).click();
  }

  async expectLessonCompleted() {
    await expect(this.page.getByRole('button', { name: 'Lesson completed' })).toBeDisabled();
  }

  async selectTab(tab: CourseTab) {
    await this.tab(tab).click();
  }

  async advanceTabWithKeyboard(from: CourseTab) {
    await this.tab(from).press('ArrowRight');
  }

  async expectTabSelected(tab: CourseTab) {
    await expect(this.tab(tab)).toHaveAttribute('aria-selected', 'true');
  }

  async expectContentMap() {
    await expect(this.page.getByRole('heading', { name: 'How the ideas connect' })).toBeVisible();
  }

  async selectFeedbackMode(mode: FeedbackMode) {
    await this.page.getByLabel('Feedback mode').selectOption(mode);
  }

  async expectPracticeOptions(length: string, mode: FeedbackMode) {
    await expect(this.page.getByLabel('Session length')).toHaveValue(length);
    await expect(this.page.getByLabel('Feedback mode')).toHaveValue(mode);
  }

  async beginSession() {
    await this.page.getByRole('button', { name: 'Begin session' }).click();
  }

  async addToMyCourses() {
    await this.page.getByRole('button', { name: 'Add to my courses' }).click();
  }

  async expectArchiveAvailable() {
    await expect(this.page.getByRole('button', { name: 'Archive course' })).toBeVisible();
  }

  async archive() {
    await this.page.getByRole('button', { name: 'Archive course' }).click();
  }

  async restore() {
    await this.page.getByRole('button', { name: 'Restore to my courses' }).click();
  }

  async expectRestoreAvailable() {
    await expect(this.page.getByRole('button', { name: 'Restore to my courses' })).toBeVisible();
  }

  private tab(name: CourseTab) {
    return this.page.getByRole('tab', { name, exact: true });
  }
}
