import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it } from 'vitest';
import { GitHubImport } from './github-import';

describe('GitHubImport', () => {
  it('invalidates a preview on edit and opens the draft saved from the latest preview', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    const fixture = TestBed.createComponent(GitHubImport);
    const http = TestBed.inject(HttpTestingController);
    const page = fixture.nativeElement as HTMLElement;
    const button = (label: string) =>
      [...page.querySelectorAll('button')].find((item) => item.textContent.trim() === label);
    const input = (name: string, value: string) => {
      const field = page.querySelector<HTMLInputElement>(`input[name="${name}"]`)!;
      field.value = value;
      field.dispatchEvent(new Event('input', { bubbles: true }));
    };

    fixture.detectChanges();
    await fixture.whenStable();
    input('repository', 'owner/repo');
    input('ref', 'main');
    input('path', 'packs/old.json');
    await fixture.whenStable();
    button('Preview import')!.click();
    http.expectOne('/api/plugins/github/import/preview').flush({
      ticket: 'old-preview',
      commit: 'old-commit',
      title: 'Old pack',
      validation: { success: true, diagnostics: [], warnings: [] },
    });
    await fixture.whenStable();
    expect(button('Save as draft')).toBeDefined();

    input('path', 'packs/new.json');
    await fixture.whenStable();
    expect(button('Save as draft')).toBeUndefined();
    button('Preview import')!.click();
    const preview = http.expectOne('/api/plugins/github/import/preview');
    expect(preview.request.body).toEqual({
      repository: 'owner/repo',
      ref: 'main',
      path: 'packs/new.json',
    });
    preview.flush({
      ticket: 'new-preview',
      commit: 'new-commit',
      title: 'New pack',
      validation: {
        success: true,
        diagnostics: [],
        warnings: [],
        lessonCount: 2,
        questionCount: 3,
      },
    });
    await fixture.whenStable();

    button('Save as draft')!.click();
    const save = http.expectOne('/api/plugins/github/import/draft');
    expect(save.request.body).toEqual({ ticket: 'new-preview' });
    save.flush({ id: 'da1f70c4aa9745c3a791b051ff18b131' });
    await fixture.whenStable();
    expect(page.querySelector('a')?.getAttribute('href')).toBe(
      '/studio?draft=da1f70c4aa9745c3a791b051ff18b131',
    );
    http.verify();
  });
});
