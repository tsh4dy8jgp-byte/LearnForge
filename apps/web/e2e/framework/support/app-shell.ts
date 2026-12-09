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

  private get profile() {
    return this.page.locator('.profile');
  }

  private get signInLink() {
    return this.profile.getByRole('link', { name: 'Sign in' });
  }
}
