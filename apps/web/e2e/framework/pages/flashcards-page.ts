import { expect, type Page } from '@playwright/test';

const exports = {
  Anki: { button: 'Download Anki deck', extension: /\.apkg$/ },
  PDF: { button: 'Printable PDF', extension: /\.pdf$/ },
  'text backup': { button: 'Text backup', extension: /\.zip$/ },
} as const;

export class FlashcardsPage {
  constructor(private readonly page: Page) {}

  async startReview() {
    await this.page.getByRole('button', { name: 'Start spaced review', exact: true }).click();
  }

  async revealWithKeyboard() {
    const reveal = this.review.getByRole('button', { name: 'Reveal answer', exact: true });
    await expect(reveal).toBeVisible();
    await reveal.press('Enter');
  }

  async expectAnswerFocused() {
    await expect(this.review.getByRole('heading', { name: 'Answer', exact: true })).toBeFocused();
    await expect(
      this.review.getByRole('group', { name: 'How well did you recall it?' }),
    ).toBeVisible();
  }

  async reloadAndResumeReview() {
    await this.page.reload();
    await this.page.getByRole('button', { name: 'Resume review', exact: true }).click();
  }

  async expectRatingAvailable(rating: 'Again' | 'Hard' | 'Good' | 'Easy') {
    await expect(this.review.getByRole('button', { name: rating, exact: true })).toBeVisible();
  }

  async rateRecall(rating: 'Again' | 'Hard' | 'Good' | 'Easy') {
    await this.review.getByRole('button', { name: rating, exact: true }).click();
  }

  async expectCardPosition(position: number, total: number) {
    await expect(this.review.getByRole('status')).toHaveText(`Card ${position} of ${total}`);
  }

  async finishReview() {
    await this.review.getByRole('button', { name: 'Finish this session', exact: true }).click();
  }

  async expectReviewFinished() {
    await expect(this.review.getByRole('status')).toHaveText('Review finished');
  }

  async expandFirstReference() {
    await this.firstReference.locator('summary').click();
  }

  async expectFirstReferenceText(text: string) {
    await expect(this.firstReference.getByText(text, { exact: true })).toBeVisible();
  }

  async downloadAndExpectFile(format: keyof typeof exports) {
    const { button, extension } = exports[format];
    const [download] = await Promise.all([
      this.page.waitForEvent('download'),
      this.page.getByRole('button', { name: button, exact: true }).click(),
    ]);
    expect(download.suggestedFilename()).toMatch(extension);
  }

  private get review() {
    return this.page.getByRole('region', { name: 'Flashcard review' });
  }

  private get firstReference() {
    return this.page.locator('.card-list details').first();
  }
}
