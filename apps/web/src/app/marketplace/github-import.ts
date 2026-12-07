import { Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { DraftDto, GitHubImportPreview } from '../api-contracts';
import { ApiClient } from '../http/api-client';
import { message } from '../http/api-error';

@Component({
  selector: 'lf-github-import',
  imports: [FormsModule, RouterLink],
  templateUrl: './github-import.html',
  styleUrl: './plugin-marketplace-page.scss',
})
export class GitHubImport {
  readonly repositories = input<string[]>([]);
  readonly close = output<void>();
  private readonly api = inject(ApiClient);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly preview = signal<GitHubImportPreview | null>(null);
  protected readonly draft = signal<DraftDto | null>(null);
  protected repository = '';
  protected ref = '';
  protected path = '';

  protected reset(): void {
    this.preview.set(null);
    this.draft.set(null);
    this.error.set('');
  }

  protected async check(): Promise<void> {
    this.reset();
    await this.run(async () => {
      this.preview.set(
        await this.api.post<GitHubImportPreview>('/plugins/github/import/preview', {
          repository: this.repository,
          ref: this.ref,
          path: this.path,
        }),
      );
    });
  }

  protected async save(): Promise<void> {
    const ticket = this.preview()?.ticket;
    if (!ticket) return;
    await this.run(async () => {
      this.draft.set(await this.api.post<DraftDto>('/plugins/github/import/draft', { ticket }));
    });
  }

  private async run(action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      await action();
    } catch (error) {
      this.error.set(message(error));
    } finally {
      this.busy.set(false);
    }
  }
}
