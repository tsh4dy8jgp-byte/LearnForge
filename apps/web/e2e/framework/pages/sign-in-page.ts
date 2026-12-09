import { expect, type Page } from '@playwright/test';

export class SignInPage {
  constructor(private readonly page: Page) {}

  async open() {
    await this.page.goto('/sign-in');
  }

  async register(displayName: string) {
    await this.page.getByRole('button', { name: 'Create an account', exact: true }).click();
    await this.page.getByLabel('Display name').fill(displayName);
    await this.page
      .getByLabel('Email', { exact: true })
      .fill(`browser-${crypto.randomUUID()}@example.test`);
    await this.page.getByLabel('Password', { exact: true }).fill('BrowserTesting123');
    await this.page.getByRole('button', { name: 'Create account', exact: true }).click();
  }

  async expectReady() {
    await expect(this.page.getByLabel('Email', { exact: true })).toBeVisible();
  }
}
