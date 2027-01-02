import { expect, type Page } from '@playwright/test';

const navigationLabels = {
  appearance: 'Appearance',
  library: 'Learning library',
  marketplace: 'Marketplace',
  overview: 'Overview',
} as const;

export class AppShell {
  constructor(private readonly page: Page) {}

  async navigate(to: keyof typeof navigationLabels) {
    await this.page.getByRole('link', { name: navigationLabels[to], exact: true }).first().click();
  }

  async expectSignInAvailable() {
    await expect(this.signInLink).toBeVisible();
  }

  async signIn() {
    await this.signInLink.click();
  }

  async expectSignedIn() {
    await expect(this.profile.getByRole('button', { name: 'Sign out' })).toBeVisible();
  }

  async expectMainFocused() {
    await expect(this.page.locator('#main')).toBeFocused();
  }

  /** Whatever a page draws, a click anywhere in the navigation reaches the navigation. */
  async expectNavigationUncovered() {
    const covered = await this.page.locator('.sidebar, .course-bar').evaluate((navigation) => {
      const box = navigation.getBoundingClientRect();
      const found: string[] = [];
      for (let y = box.top + 4; y < Math.min(box.bottom, innerHeight); y += 8)
        for (let x = box.left + 4; x < box.right; x += 8) {
          const top = document.elementFromPoint(x, y);
          if (top && !navigation.contains(top)) found.push(`${top.tagName} at ${x},${y}`);
        }
      return found.slice(0, 5);
    });
    expect(covered).toEqual([]);
  }

  private get profile() {
    return this.page.locator('.profile');
  }

  private get signInLink() {
    return this.profile.getByRole('link', { name: 'Sign in' });
  }
}
