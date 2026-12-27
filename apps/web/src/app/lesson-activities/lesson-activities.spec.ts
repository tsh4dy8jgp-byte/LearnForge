import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import type { CourseCatalogDto, Lesson, LessonActivitiesDto, Question } from '../api-contracts';
import { Session } from '../authentication/session';
import { LessonContent } from '../learning/lesson-content';

const question: Question = {
  id: 'pick',
  kind: 'single',
  prompt: 'Which pair?',
  objectiveIds: ['limits'],
  options: [
    { id: 'a', text: '9 and 10' },
    { id: 'b', text: '5 and 20' },
  ],
  slots: [],
  selectCount: 1,
  reuse: false,
  scenarioId: null,
  weight: 1,
};
const lesson: Lesson = {
  id: 'edges',
  title: 'Edges',
  summary: '',
  objectiveIds: ['limits'],
  blocks: [
    { kind: 'question', text: '', questionId: 'pick' },
    { kind: 'recall', text: '', cardId: 'deck/card/forward' },
  ],
};
const course = {
  id: 'sampler',
  flashcards: [
    {
      id: 'deck/card/forward',
      front: 'How many cases?',
      back: 'Two',
      explanation: '',
      language: 'en',
    },
  ],
} as unknown as CourseCatalogDto;
const activities: LessonActivitiesDto = {
  version: '1.0.0',
  questions: [question],
  results: {},
  cards: [
    { unitId: 'deck/card/forward', introduced: false, suspended: false, dueAt: null, revision: 0 },
  ],
};

async function render(user: unknown, preview?: Question[]) {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: Session, useValue: { user: signal(user) } },
    ],
  });
  const fixture = TestBed.createComponent(LessonContent);
  fixture.componentRef.setInput('lesson', lesson);
  fixture.componentRef.setInput('course', course);
  fixture.componentRef.setInput('preview', preview);
  fixture.detectChanges();
  TestBed.tick();
  const http = TestBed.inject(HttpTestingController);
  const element = fixture.nativeElement as HTMLElement;
  const button = (name: string) =>
    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(name))!;
  return { fixture, http, element, button };
}

async function signedIn() {
  const page = await render({ id: 'u' });
  // Both activities share one request.
  page.http.expectOne('/api/me/courses/sampler/lessons/edges/activities').flush(activities);
  await page.fixture.whenStable();
  return page;
}

describe('activities in a lesson', () => {
  it('asks visitors to sign in and requests nothing', async () => {
    const { element, http } = await render(null);
    expect(element.textContent).toContain('Sign in to try this question');
    http.verify();
  });

  it('grades on the server and repeats a lost request with the same id', async () => {
    const { element, http, button, fixture } = await signedIn();
    button('Check answer').click();
    await fixture.whenStable();
    expect(element.querySelector('[role=alert]')?.textContent).toContain('Answer the question');
    element.querySelector<HTMLInputElement>('.choice input')!.click();
    element.querySelectorAll<HTMLInputElement>('.confidence input')[2].click();
    await fixture.whenStable();

    const url = '/api/me/courses/sampler/lessons/edges/answers';
    button('Check answer').click();
    const first = await vi.waitFor(() => http.expectOne(url));
    expect(first.request.body).toMatchObject({
      version: '1.0.0',
      questionId: 'pick',
      answer: { selected: ['a'], confidence: 'certain' },
    });
    first.flush(null, { status: 503, statusText: 'Unavailable' });
    await vi.waitFor(() => expect(button('Check answer').disabled).toBe(false));
    button('Check answer').click();
    const second = await vi.waitFor(() => http.expectOne(url));
    expect(second.request.body.requestId).toBe(first.request.body.requestId);
    second.flush({
      attemptId: 'x',
      answer: { selected: ['a'], slots: {} },
      grade: {
        earned: 1,
        possible: 1,
        fullyCorrect: true,
        correct: ['a'],
        matches: null,
        explanation: 'Because.',
      },
      counted: true,
      at: '2026-10-07T00:00:00Z',
    });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.feedback')?.textContent).toContain('Expected: 9 and 10');
    });
  });

  it('shows the review date that the server returns', async () => {
    const { element, http, button, fixture } = await signedIn();
    button('Show the answer').click();
    await fixture.whenStable();
    button('Good').click();
    const request = await vi.waitFor(() =>
      http.expectOne('/api/me/courses/sampler/flashcards/recall'),
    );
    expect(request.request.body).toMatchObject({ unitId: 'deck/card/forward', rating: 'good' });
    request.flush({ ...activities.cards[0], introduced: true, dueAt: '2999-04-05T12:00:00Z' });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.lesson-recall')?.textContent).toContain('Apr 5, 2999');
    });
    expect(button('Good')).toBeUndefined();
  });

  it('previews drafts without a request', async () => {
    const { element, http, button } = await render({ id: 'u' }, [question]);
    expect(element.querySelectorAll('.choice')).toHaveLength(2);
    expect(button('Check answer')).toBeUndefined();
    http.verify();
  });
});
