import { expect, type Page } from '@playwright/test';

/** A course that opens on a block map, and the pages of its subjects. */
export class CourseMapPage {
  private readonly tree;
  private readonly details;

  constructor(private readonly page: Page) {
    this.tree = page.getByRole('navigation', { name: 'Topics of this course' });
    this.details = page.locator('.blocks-details');
  }

  async open(packId: string) {
    await this.page.goto(`/courses/${packId}`);
    await expect(this.page.getByRole('tab', { name: 'Course map', exact: true })).toHaveAttribute(
      'aria-selected',
      'true',
    );
    await expect(this.page.locator('.block').first()).toBeVisible();
  }

  async openSubject(packId: string, topic: string) {
    await this.page.goto(`/courses/${packId}?tab=map&to=${topic}`);
    await expect(this.page.locator('.subject .block').first()).toBeVisible();
  }

  async expectStudyTime(text: string) {
    await expect(this.page.locator('.study-time')).toContainText(text);
  }

  async expectCount(text: string) {
    await expect(this.page.locator('.blocks-count')).toContainText(text);
  }

  async expectParts(titles: string[]) {
    await expect(this.page.locator('.blocks-part h2')).toHaveText(titles);
  }

  async expectBlock(title: string, state: string) {
    await expect(this.block(title)).toContainText(state);
  }

  async expectNoBlock(title: string) {
    await expect(this.block(title)).toHaveCount(0);
  }

  async expectLines(shown: boolean) {
    const lines = this.page.locator('.blocks-ways').nth(1);
    await (shown ? expect(lines).toBeVisible() : expect(lines).toBeHidden());
  }

  /** Follows "Next" to its block, reads the details and closes them again, all with the keyboard. */
  async followNext(title: string) {
    await this.page.getByRole('button', { name: 'Next: ' + title }).press('Enter');
    await expect(this.block(title)).toBeFocused();
    await expect(this.details).toContainText(title);
    await this.page.keyboard.press('Escape');
    await expect(this.details).toHaveCount(0);
    await expect(this.block(title)).toBeFocused();
  }

  async openDetailsWithKeyboard(title: string, advice: string) {
    await this.block(title).press('Enter');
    await expect(this.details).toContainText(advice);
  }

  async followFromDetails(link: string) {
    await this.details.getByRole('link', { name: link }).press('Enter');
  }

  async toggleOptionalWithKeyboard() {
    await this.page.getByRole('switch', { name: 'Optional blocks' }).press('Space');
  }

  async expectSubject(title: string, cards: string[]) {
    await expect(this.page.getByRole('heading', { level: 1, name: title })).toBeVisible();
    await expect(this.page.locator('.subject .block strong')).toHaveText(cards);
  }

  async expectSubjectDone(text: string) {
    await expect(this.page.locator('.subject-lead')).toContainText(text);
  }

  async openCardWithKeyboard(title: string) {
    await this.page
      .locator('.subject')
      .getByRole('link', { name: new RegExp('^' + title) })
      .first()
      .press('Enter');
    await expect(this.page).toHaveURL(/\/stops\//);
  }

  async goBack() {
    await this.page.getByRole('link', { name: 'back to the topics' }).click();
  }

  /** On a phone the tree is folded away until it is asked for, and again after a choice. */
  async chooseOnPhone(branch: string, group: string) {
    await expect(this.tree).toBeHidden();
    await this.page.getByRole('button', { name: 'All topics' }).click();
    await this.tree.getByRole('button', { name: branch }).click();
    await this.tree.getByRole('link', { name: group }).click();
    await expect(this.tree).toBeHidden();
  }

  private block(title: string) {
    return this.page.locator('.blocks-part .block', {
      has: this.page.locator('strong', { hasText: new RegExp(`^${title}$`) }),
    });
  }
}
