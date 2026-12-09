import { expect } from '@playwright/test';

export class PageErrors {
  private readonly messages: string[] = [];
  readonly record = (error: Error) => this.messages.push(error.message);

  expectNone() {
    expect(this.messages).toEqual([]);
  }
}
