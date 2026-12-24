import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { LessonWalk } from '../api-contracts';
import { Session } from '../authentication/session';
import { LessonActivityStore } from '../lesson-activities/lesson-activity-store';
import { CodeWalk } from './code-walk';

const step = (line: number, title: string, output: string, questionId?: string) => ({
  line,
  part: 0,
  title,
  text: `About ${title}.`,
  values: [],
  output,
  questionId,
});
const walk: LessonWalk = {
  code: { language: 'python', source: 'first()\nsecond()\nthird()' },
  parts: ['All'],
  outputLabel: 'Printed',
  casesLabel: 'Which case?',
  cases: [
    { title: 'Once', steps: [step(1, 'Begin', 'one'), step(2, 'Pay nothing', 'two', 'q1')] },
    { title: 'Twice', steps: [step(1, 'Begin', 'one'), step(3, 'Pay again', 'three')] },
  ],
};

function render(signedIn: boolean) {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      LessonActivityStore,
    ],
  });
  if (signedIn)
    TestBed.inject(Session).user.set({
      id: 'learner',
      email: 'learner@example.test',
      displayName: 'Learner',
      publisher: false,
    });
  const fixture = TestBed.createComponent(CodeWalk);
  fixture.componentRef.setInput('walk', walk);
  fixture.componentRef.setInput('title', 'Pay once');
  fixture.componentRef.setInput('place', { packId: 'p', lessonId: 'l' });
  fixture.detectChanges();
  TestBed.tick();
  const element = fixture.nativeElement as HTMLElement;
  const press = (name: string) => {
    Array.from(element.querySelectorAll('button'))
      .find((b) => b.textContent?.trim() === name)!
      .click();
    fixture.detectChanges();
  };
  const band = () => element.querySelector('.step-band')?.textContent?.trim();
  const line = () => element.querySelector('.step-line.on code')?.textContent;
  return { fixture, element, press, band, line, http: TestBed.inject(HttpTestingController) };
}

describe('code walk', () => {
  beforeEach(() => localStorage.clear());

  it('joins each explanation to its line and holds the outcome back until the learner looks', () => {
    const { element, press, band, line } = render(false);
    expect([band(), line()]).toEqual(['Begin', 'first()']);
    press('Next step');
    expect([band(), line()]).toEqual(['What happens now?', 'second()']);
    expect(element.textContent).not.toContain('Pay nothing');
    expect(element.querySelector('.step-facts pre')?.textContent).toBe('one');
    expect(
      Array.from(element.querySelectorAll('.step-parts button')).at(1)?.getAttribute('aria-label'),
    ).toBe('Step 2: What happens now?');
    press('Show me');
    expect(band()).toBe('Pay nothing');
    expect(element.querySelector('.step-facts pre')?.textContent).toBe('two');
    press('Start again');
    expect(band()).toBe('Begin');
  });

  it('goes to the first step that differs in another case', () => {
    const { press, band, line } = render(false);
    press('Twice');
    expect([band(), line()]).toEqual(['Pay again', 'third()']);
  });

  it('lets the server judge a guess', async () => {
    const { fixture, element, press, http } = render(true);
    http.expectOne('/api/me/courses/p/lessons/l/activities').flush({
      version: '1.0.0',
      questions: [
        {
          id: 'q1',
          kind: 'single',
          prompt: 'What will it do?',
          selectCount: 1,
          options: [
            { id: 'a', text: 'Pay 40' },
            { id: 'b', text: 'Pay nothing at all' },
          ],
          slots: [],
        },
      ],
      results: [],
      cards: [],
    });
    await fixture.whenStable();
    press('Next step');
    press('Pay 40');
    await Promise.resolve();
    const request = http.expectOne('/api/me/courses/p/lessons/l/answers');
    expect(request.request.body).toMatchObject({ questionId: 'q1', answer: { selected: ['a'] } });
    request.flush({ grade: { fullyCorrect: false } });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.step-text')?.textContent).toContain(
        'Not quite. About Pay nothing.',
      );
    });
  });

  it('comes back to the step where the learner stopped', () => {
    localStorage.setItem('learnforge.step:visitor:p:l', JSON.stringify({ at: 1, of: 2, run: 1 }));
    const { band } = render(false);
    expect(band()).toBe('Pay again');
  });
});
