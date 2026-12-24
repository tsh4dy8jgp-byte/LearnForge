import { expect, type Page } from '@playwright/test';

export class NetworkPage {
  constructor(private readonly page: Page) {}

  async open(packId: string, destination?: string) {
    await this.page.goto(`/courses/${packId}${destination ? '?tab=map&to=' + destination : ''}`);
    await expect(this.page.getByRole('tab', { name: 'Network', exact: true })).toHaveAttribute(
      'aria-selected',
      'true',
    );
  }

  async expectStudyTime(text: string) {
    await expect(this.page.locator('.study-time')).toContainText(text);
  }

  async expectRoute(text: string) {
    await expect(this.page.locator('.route-banner')).toContainText(text);
  }

  async chooseStopWithKeyboard(name: string) {
    const stop = this.page.getByRole('button', { name: new RegExp('^' + name + ',') });
    await stop.focus();
    await stop.press('Enter');
    await expect(stop).toHaveAttribute('aria-pressed', 'true');
  }

  async expectPlannedLines(titles: string[]) {
    const lines = this.page.locator('.planned-lines article');
    await expect(lines).toHaveCount(titles.length);
    for (const title of titles)
      await expect(lines.getByRole('heading', { name: title })).toBeVisible();
    await expect(lines.getByRole('link')).toHaveCount(0);
  }

  async expectListBeforeMap() {
    const list = (await this.page.locator('.network-lists').boundingBox())!;
    const map = (await this.page.locator('.network-picture').boundingBox())!;
    expect(list.y).toBeLessThan(map.y);
  }

  async openStop(packId: string, stopId: string) {
    await this.page.goto(`/courses/${packId}/stops/${stopId}`);
  }

  async expectComingLater() {
    await expect(this.page.getByText('This stop is coming later.')).toBeVisible();
    await expect(this.page.getByRole('button', { name: /complete|cross-check/ })).toHaveCount(0);
  }

  async startCrossCheck() {
    await this.page.getByRole('button', { name: /cross-check/ }).click();
    await expect(this.page).toHaveURL(/\/attempts\//);
  }

  async chooseParts(parts: Record<string, string>) {
    for (const [file, option] of Object.entries(parts))
      await this.page.getByLabel(`Missing part of ${file}`).selectOption({ label: option });
  }

  async run() {
    await this.page.getByRole('button', { name: /^Run \d/ }).click();
  }

  async expectVerdict(text: string) {
    await expect(this.page.getByRole('heading', { name: text })).toBeVisible();
  }

  async expectSiteDesign(expected: boolean) {
    await expect(this.page.locator('.pack-colors')).toHaveCount(expected ? 0 : 1);
  }
}
