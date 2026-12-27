import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { Attempt } from '../api-contracts';
import { AttemptPage } from './attempt-page';

function view(minutes = 60): Attempt {
  const serverTime = Date.parse('2026-10-07T00:00:00Z');
  return {
    id: 'paper',
    packId: 'sample-exam',
    title: 'Sample exam',
    version: '1.0.0',
    mode: 'mock',
    size: 'full',
    status: 'inProgress',
    revision: 0,
    startedAt: new Date(serverTime).toISOString(),
    deadline: new Date(serverTime + minutes * 60000).toISOString(),
    completedAt: null,
    sectionIndex: 0,
    sections: ['general'],
    lockSections: false,
    timedOut: false,
    focus: null,
    questions: [
      {
        id: 'q1',
        kind: 'single',
        prompt: 'Choose a response.',
        objectiveIds: [],
        options: [
          { id: 'o1', text: 'First response' },
          { id: 'o2', text: 'Second response' },
        ],
        slots: [],
        selectCount: 1,
        reuse: false,
        scenarioId: null,
        weight: 1,
      },
    ],
    scenarios: [],
    objectives: [],
    answers: {},
    feedback: {},
    serverTime: new Date(serverTime).toISOString(),
    results: null,
    summary: null,
    goal: 'readiness',
  };
}

async function render(attempt: Attempt) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
  });
  vi.spyOn(TestBed.inject(ActivatedRoute).snapshot.paramMap, 'get').mockReturnValue('paper');
  const fixture = TestBed.createComponent(AttemptPage);
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/me/attempts/paper').flush(attempt);
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('[role="status"], h1, h2')).not.toBeNull();
  });
  TestBed.tick();
  // Learning sessions load the course for its design; mocks must not.
  const course = http.match('/api/catalog/' + attempt.packId);
  expect(course).toHaveLength(attempt.mode === 'learn' ? 1 : 0);
  course.forEach((r) => r.flush(null, { status: 404, statusText: 'Not found' }));
  http.match('/api/catalog').forEach((r) => r.flush([]));
  await fixture.whenStable();
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

afterEach(() => vi.restoreAllMocks());

describe('attempt timer and mock result', () => {
  it('uses server time immediately despite a client clock several hours ahead', async () => {
    vi.spyOn(Date, 'now').mockReturnValue(Date.parse('2026-10-07T05:00:00Z'));
    const element = await render(view(75));
    expect(element.querySelector('.timer')?.textContent).toContain('75:00');
  });

  it.each([true, false])('renders a completed mock result with passed=%s', async (passed) => {
    const attempt = view();
    attempt.status = 'completed';
    attempt.completedAt = attempt.serverTime;
    attempt.results = {};
    attempt.summary = {
      earned: passed ? 26 : 25,
      possible: 40,
      score: passed ? 65 : 62.5,
      correctPercent: passed ? 65 : 62.5,
      eligible: true,
      freshPercent: 100,
      passPoints: 26,
      passed,
    };
    const status = (await render(attempt)).querySelector('[role="status"]');
    expect(status?.textContent).toContain(passed ? 'Mock pass' : 'Mock fail');
    expect(status?.textContent).toContain('Pass threshold: 26 points');
  });

  it('does not render a pass/fail label when the result has no threshold', async () => {
    const attempt = view();
    attempt.mode = 'learn';
    attempt.status = 'completed';
    attempt.results = {};
    attempt.summary = {
      earned: 40,
      possible: 40,
      score: 100,
      correctPercent: 100,
      eligible: false,
      freshPercent: 100,
      passPoints: null,
      passed: null,
    };
    expect((await render(attempt)).querySelector('[role="status"]')).toBeNull();
  });

  it('does not call a short mock readiness evidence when it is not eligible', async () => {
    const attempt = view();
    attempt.size = 'short';
    attempt.status = 'completed';
    attempt.completedAt = attempt.serverTime;
    attempt.results = {};
    attempt.summary = {
      earned: 20,
      possible: 20,
      score: 100,
      correctPercent: 100,
      eligible: false,
      freshPercent: 100,
      passPoints: null,
      passed: null,
    };
    const text = (await render(attempt)).textContent ?? '';
    expect(text).toContain('Not counted toward readiness');
    expect(text).not.toContain('Used for exam readiness');
    expect(text).not.toContain('Repeated question families');
  });

  it('sets confidence against correctness and sends certain mistakes on a detour', async () => {
    const attempt = view();
    const grade = {
      earned: 0,
      possible: 1,
      fullyCorrect: false,
      correct: ['o2'],
      matches: null,
      explanation: '',
    };
    attempt.status = 'completed';
    attempt.completedAt = attempt.serverTime;
    attempt.questions[0].objectiveIds = ['limits'];
    attempt.objectives = [{ id: 'limits', title: 'Limits' } as Attempt['objectives'][number]];
    attempt.answers = { q1: { selected: ['o1'], slots: {}, confidence: 'certain' } };
    attempt.results = { q1: grade };
    attempt.summary = {
      earned: 0,
      possible: 1,
      score: 0,
      correctPercent: 0,
      eligible: false,
      freshPercent: 100,
      confidence: [{ confidence: 'certain', answered: 1, correct: 0 }],
    };
    const report = (await render(attempt)).querySelector('.confidence-report')!;
    const cells = [...report.querySelectorAll('tbody th, tbody td')];
    expect(cells.map((c) => c.textContent)).toEqual(['Certain', '1', '0', '1']);
    expect(report.querySelector('.detours a')?.getAttribute('href')).toBe(
      '/courses/sample-exam?tab=map&to=limits',
    );
  });

  it('keeps line breaks in the prompt of an active question', async () => {
    const element = await render(view());
    expect(element.querySelector('.question-card h2')?.classList).toContain('prompt-text');
  });

  it('shows a long prompt and its case as text to read, and the case again in the results', async () => {
    const attempt = view();
    const prompt = 'One fact of many. '.repeat(40);
    attempt.questions[0] = { ...attempt.questions[0], prompt, scenarioId: 'case' };
    attempt.scenarios = [{ id: 'case', title: 'A harbour', background: 'It is busy. '.repeat(50) }];
    const active = await render(attempt);
    expect(active.querySelector('.question-card h2')?.textContent).toBe('Question 1');
    expect(active.querySelector('.question-card .prompt-long')?.textContent).toBe(prompt);
    expect(active.querySelector<HTMLDetailsElement>('.scenario .case-text')?.open).toBe(true);
    TestBed.resetTestingModule();
    const finished = await render({
      ...attempt,
      status: 'completed',
      completedAt: attempt.serverTime,
      results: {
        q1: {
          earned: 0,
          possible: 1,
          fullyCorrect: false,
          correct: ['o2'],
          matches: null,
          explanation: '',
        },
      },
      summary: {
        earned: 0,
        possible: 1,
        score: 0,
        correctPercent: 0,
        eligible: false,
        freshPercent: 100,
        passPoints: null,
        passed: null,
      },
    });
    expect(finished.querySelector('.review-body .case-text')?.textContent).toContain('A harbour');
  });
});
