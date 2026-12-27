import { expect, type Page } from '@playwright/test';
import type { QuestionFormat } from '../types/question-format';
import type { SavedQuestion } from '../types/saved-question';

export class AssessmentPage {
  constructor(private readonly page: Page) {}

  async expectReady() {
    await expect(this.page.locator('lf-question-input')).toBeVisible();
  }

  async answerCurrentQuestion(): Promise<QuestionFormat> {
    const format = await this.question.locator('.pill').innerText();
    switch (format) {
      case 'Single choice':
        await this.singleChoice.check();
        break;
      case 'Select multiple': {
        const options = this.question.getByRole('checkbox');
        await options.nth(0).check();
        await this.expectSaved();
        await options.nth(1).check();
        break;
      }
      case 'Sequence':
        await this.question.getByRole('button', { name: 'Save this order' }).click();
        break;
      case 'Dropdown blanks':
        for (const select of await this.question.locator('select').all()) {
          await select.selectOption({ index: 1 });
          await this.expectSaved();
        }
        break;
      case 'Drag & match': {
        const token = this.question.locator('.token-bank button').first();
        for (const target of await this.question.locator('.match-target').all()) {
          await token.click();
          await target.getByRole('button', { name: 'Place token here' }).click();
          await this.expectSaved();
        }
        break;
      }
      default:
        throw new Error(`Unexpected question format: ${format}`);
    }
    await this.expectSaved();
    return format;
  }

  async saveFirstSingleChoice(total: number): Promise<SavedQuestion> {
    for (let number = 1; number <= total; number++) {
      if (await this.singleChoice.count()) {
        await this.singleChoice.check();
        await this.expectSaved();
        return {
          number,
          label: await this.question.locator('.eyebrow').innerText(),
          url: this.page.url(),
        };
      }
      if (number < total) {
        await this.nextQuestion();
        await this.expectQuestionNumber(number + 1, total);
      }
    }
    throw new Error(`No single-choice question found in the ${total}-question session`);
  }

  async resumeAt(saved: SavedQuestion) {
    await this.page.goto(saved.url);
    await this.page
      .getByRole('button', { name: `Question ${saved.number}, answered`, exact: true })
      .click();
  }

  async expectSavedSingleChoice(saved: SavedQuestion) {
    await expect(this.question.locator('.eyebrow')).toHaveText(saved.label);
    await expect(this.singleChoice).toBeChecked();
  }

  async checkAnswer() {
    await this.question.getByRole('button', { name: 'Check answer', exact: true }).click();
  }

  async expectFeedback() {
    await expect(this.page.locator('.feedback')).toBeVisible();
  }

  expectQuestionFormats(seen: QuestionFormat[], expected: QuestionFormat[]) {
    expect(new Set(seen)).toEqual(new Set(expected));
  }

  async nextQuestion() {
    await this.page.getByRole('button', { name: 'Next', exact: true }).click();
  }

  async expectQuestionNumber(number: number, total: number) {
    await expect(this.question.locator('.eyebrow')).toHaveText(`QUESTION ${number} / ${total}`);
  }

  async reload() {
    await this.page.reload();
  }

  async submit() {
    await this.page.getByRole('button', { name: 'Submit session', exact: true }).click();
    await this.page.getByRole('button', { name: 'Confirm submission', exact: true }).click();
  }

  async expectResults(count: number) {
    await expect(this.page.getByRole('heading', { name: 'Your results.' })).toBeVisible();
    await expect(this.page.locator('.review-item')).toHaveCount(count);
  }

  async openFirstExplanation() {
    await this.page.locator('.review-item summary').first().click();
  }

  async expectFirstExplanationVisible() {
    await expect(this.page.locator('.explanation').first()).toBeVisible();
  }

  async openAttemptHistory() {
    await this.page.getByRole('link', { name: 'Attempts & results', exact: false }).first().click();
  }

  async expectLearningSessionInHistory() {
    await expect(this.page.getByText('Learning session', { exact: true })).toBeVisible();
  }

  private get question() {
    return this.page.locator('.question-card');
  }

  private get singleChoice() {
    return this.question.locator('.choices').getByRole('radio').first();
  }

  private async expectSaved() {
    await expect(this.page.locator('.timer small')).toHaveText('All responses saved');
  }
}
