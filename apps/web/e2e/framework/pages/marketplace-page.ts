import { expect, type Page } from '@playwright/test';

export class MarketplacePage {
  constructor(private readonly page: Page) {}

  async open() {
    await this.page.goto('/marketplace');
  }

  async openPack(packId: string) {
    await this.page.goto(`/marketplace/${packId}`);
  }

  async expectOpen() {
    await expect(this.page.getByRole('heading', { name: 'Marketplace.' })).toBeVisible();
  }

  async expectListingCount(count: number) {
    await expect(this.listings).toHaveCount(count);
  }

  async expectListingText(title: string, text: string) {
    await expect(
      this.listings.filter({ has: this.page.getByRole('heading', { name: title, exact: true }) }),
    ).toContainText(text);
  }

  async filterPrice(name: 'Free' | 'Any price') {
    await this.clickRadio('.segmented label', name);
  }

  async togglePreviews() {
    await this.page.getByText('Include preview and beta').click();
  }

  async search(text: string) {
    await this.page.getByLabel('Search the marketplace').fill(text);
  }

  async selectListing(title: string) {
    await this.page.getByRole('link', { name: title, exact: true }).click();
  }

  async expectPurchaseUnavailable() {
    await expect(this.page.getByText("Purchasing isn't available yet")).toBeVisible();
  }

  async expectPreview(title: string) {
    await expect(this.page.getByRole('heading', { name: title, exact: true })).toBeVisible();
    await expect(this.page.getByText('Preview release.')).toBeVisible();
  }

  async expectNoInstallAction() {
    await expect(this.page.getByRole('button', { name: /Install/ })).toHaveCount(0);
  }

  async expectNoPublisherActions() {
    await expect(this.page.getByRole('button', { name: /Install|Update/ })).toHaveCount(0);
  }

  async rate(stars: number) {
    await this.clickRadio('.star-rating label', `${stars} stars`);
  }

  async expectRating(stars: number) {
    await expect(
      this.page.getByRole('radio', { name: `${stars} stars`, exact: true }),
    ).toBeChecked();
  }

  async expectRatingConfirmation(stars: number) {
    await expect(
      this.page.getByRole('status').filter({ hasText: `You rated this pack ${stars} out of 5.` }),
    ).toBeAttached();
  }

  async reload() {
    await this.page.reload();
  }

  async openInLibrary() {
    await this.page.getByRole('link', { name: 'Open in library' }).click();
  }

  async expectListingsVisible() {
    await expect(this.listings.first()).toBeVisible();
  }

  async expectListingDetailsVisible() {
    await expect(this.page.locator('.listing-title').first()).toBeVisible();
  }

  private get listings() {
    return this.page.locator('.listing-card');
  }

  private async clickRadio(labels: string, name: string) {
    const radio = this.page.getByRole('radio', { name, exact: true });
    await this.page.locator(labels).filter({ has: radio }).click();
  }
}
