import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { Attempt, RunResult } from '../api-contracts';
import { AttemptPage } from '../attempts/attempt-page';
import { networkCourse } from '../network/testing/network-course';

const slot = (id: string) => ({
  id,
  text: id + '.txt',
  options: [
    { id: 'good', text: 'Good ' + id },
    { id: 'bad', text: 'Bad ' + id },
  ],
});
const attempt = (): Attempt =>
  ({
    id: 'attempt-1',
    packId: 'made-up',
    packVersion: '1.0.0',
    mode: 'learn',
    size: 'short',
    status: 'inProgress',
    revision: 3,
    goal: 'completion',
    startedAt: '2026-12-01T10:00:00Z',
    serverTime: '2026-12-01T10:00:00Z',
    expiresAt: null,
    completedAt: null,
    title: 'Where they meet',
    focus: 'crossCheck',
    focusObjectiveId: 'meet',
    objectives: networkCourse.objectives,
    scenarios: [],
    answers: {},
    results: null,
    summary: null,
    runs: 0,
    questions: [
      {
        id: 'q1',
        kind: 'crossCheck',
        prompt: 'Make both parts work.',
        objectiveIds: ['meet'],
        options: [],
        slots: [slot('left'), slot('right')],
        selectCount: 0,
        reuse: false,
        weight: 1,
        crossCheck: {
          minutes: 5,
          columns: ['rows'],
          parts: [
            { slotId: 'left', objectiveIds: ['a1'], before: 'x =', after: 'done' },
            { slotId: 'right', objectiveIds: ['b1'], before: 'y =', after: 'done' },
          ],
          situations: [{ id: 's1', title: 'First run', when: 'Monday', expected: { rows: '5' } }],
        },
      },
    ],
  }) as unknown as Attempt;
const outcome = (passed: boolean, run: number): RunResult => ({
  revision: 3 + run,
  run,
  passed,
  situations: [
    { id: 's1', status: passed ? 'right' : 'crashed', cells: passed ? { rows: '5' } : {} },
  ],
  parts: [
    { slotId: 'left', held: true, feedback: 'Left is fine.' },
    { slotId: 'right', held: passed, feedback: passed ? 'Right too.' : 'Right stops the load.' },
  ],
});

async function render(value = attempt()) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
  });
  vi.spyOn(TestBed.inject(ActivatedRoute).snapshot.paramMap, 'get').mockReturnValue('attempt-1');
  const fixture = TestBed.createComponent(AttemptPage);
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/me/attempts/attempt-1').flush(value);
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('[role="status"], h1, h2')).not.toBeNull();
  });
  TestBed.tick();
  http.expectOne('/api/catalog/made-up').flush(networkCourse);
  await fixture.whenStable();
  fixture.detectChanges();
  const element = fixture.nativeElement as HTMLElement;
  const choose = (values: string[]) => {
    element.querySelectorAll('select').forEach((select, i) => {
      select.value = values[i];
      select.dispatchEvent(new Event('change'));
    });
    fixture.detectChanges();
  };
  const run = async () => {
    element.querySelector<HTMLButtonElement>('.button.accent')!.click();
    await Promise.resolve();
    return http.expectOne('/api/me/attempts/attempt-1/runs');
  };
  const settle = async () => {
    await fixture.whenStable();
    fixture.detectChanges();
  };
  return { fixture, element, choose, run, settle };
}

describe('cross-check session', () => {
  afterEach(() => vi.restoreAllMocks());

  it('names the file when two parts come from the same line', async () => {
    const value = attempt();
    value.questions[0].crossCheck!.parts[0].objectiveIds = ['b1'];
    const { element, choose, run, settle } = await render(value);
    choose(['good', 'bad']);
    (await run()).flush(outcome(false, 1));
    await settle();
    expect(element.querySelector('#verdict')?.textContent).toBe('right.txt let you down');
  });

  it('names the skill that broke and links back to its stop', async () => {
    const { element, choose, run, settle } = await render();
    const button = element.querySelector<HTMLButtonElement>('.button.accent')!;
    expect(button.disabled).toBe(true);
    choose(['good', 'bad']);
    const request = await run();
    expect(request.request.body).toMatchObject({
      revision: 3,
      questionId: 'q1',
      slots: { left: 'good', right: 'bad' },
    });
    request.flush(outcome(false, 1));
    await settle();
    expect(element.querySelector('#verdict')?.textContent).toBe('Line B let you down');
    expect(element.querySelector('.run-result')?.textContent).toBe('Crashed');
    expect(element.querySelector('.verdicts a')?.getAttribute('href')).toBe(
      '/courses/made-up/stops/b1',
    );
    choose(['good', 'good']);
    expect(element.textContent).toContain('You changed a part since this run.');
  });

  it('keeps choices after a network failure and replays the same request', async () => {
    const { element, choose, run, settle } = await render();
    choose(['good', 'good']);
    const failed = await run();
    failed.error(new ProgressEvent('error'));
    await settle();
    expect(Array.from(element.querySelectorAll('select'), (s) => s.value)).toEqual([
      'good',
      'good',
    ]);
    const retried = await run();
    expect(retried.request.body).toEqual(failed.request.body);
    retried.flush(outcome(true, 1));
    await settle();
    // Passing completes the attempt, but the learner still sees what happened.
    expect(element.querySelector('#verdict')?.textContent).toBe('Every part held');
    expect(element.querySelector('.run-result')?.textContent).toBe('Right');
  });

  it('uses a new request after the server refuses a run', async () => {
    const { choose, run, settle } = await render();
    choose(['good', 'good']);
    const refused = await run();
    refused.flush({ detail: 'Changed elsewhere.' }, { status: 409, statusText: 'Conflict' });
    await settle();
    const next = await run();
    expect(next.request.body.requestId).not.toBe(refused.request.body.requestId);
    next.flush(outcome(true, 1));
  });
});
