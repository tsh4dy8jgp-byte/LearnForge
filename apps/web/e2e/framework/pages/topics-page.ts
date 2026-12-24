import { expect, type Page } from '@playwright/test';

export class TopicsPage {
  private readonly tree;
  private readonly cards;

  constructor(private readonly page: Page) {
    this.tree = page.getByRole('navigation', { name: 'Topics of this course' });
    this.cards = page.locator('.topic-card');
  }

  async open(packId: string, topic?: string) {
    await this.page.goto(`/courses/${packId}${topic ? '?tab=map&to=' + topic : ''}`);
    await expect(this.page.getByRole('tab', { name: 'Topics', exact: true })).toHaveAttribute(
      'aria-selected',
      'true',
    );
    await expect(this.cards.first()).toBeVisible();
  }

  async expectStudyTime(text: string) {
    await expect(this.page.locator('.study-time')).toContainText(text);
  }

  async expectGroup(title: string, topics: string[], arrows: number) {
    await expect(this.page.getByRole('heading', { level: 2, name: title })).toBeVisible();
    await expect(this.cards.locator('strong')).toHaveText(topics);
    await expect(this.page.locator('.topic-way')).toHaveCount(arrows);
  }

  async expectDone(title: string, done: string) {
    await expect(this.tree.getByRole('link', { name: `${title} ${done} done` })).toBeVisible();
  }

  /** Presses keys from the first entry of the tree and expects to land on the named one. */
  async walkTree(keys: string[], landsOn: string) {
    await this.tree.locator('.topic-name').first().focus();
    // A pause like a person's, so a branch is drawn before the next key.
    for (const key of keys) await this.page.keyboard.press(key, { delay: 60 });
    await expect(this.tree.locator('.topic-name:focus')).toContainText(landsOn);
  }

  async press(key: string) {
    await this.page.keyboard.press(key);
  }

  async openCardWithKeyboard(title: string) {
    const card = this.page.getByRole('link', { name: new RegExp('^' + title) }).and(this.cards);
    await card.focus();
    await card.press('Enter');
    await expect(this.page).toHaveURL(/\/stops\//);
  }

  async goBack() {
    await this.page.getByRole('link', { name: 'back to the topics' }).click();
  }

  async expectDependent(topic: string) {
    const more = this.page.locator('details', { hasText: 'Dependent topics' });
    await more.locator('summary').focus();
    await this.page.keyboard.press('Enter');
    await expect(more.getByRole('link', { name: topic })).toBeVisible();
  }

  /** On a phone the tree is folded away until it is asked for, and again after a choice. */
  async chooseOnPhone(branch: string, group: string) {
    await expect(this.tree).toBeHidden();
    await this.page.getByRole('button', { name: 'All topics' }).click();
    await this.tree.getByRole('button', { name: branch }).click();
    await this.tree.getByRole('link', { name: group }).click();
    await expect(this.tree).toBeHidden();
  }
}
