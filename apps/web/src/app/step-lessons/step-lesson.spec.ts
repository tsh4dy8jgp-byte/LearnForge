import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { beforeEach, describe, expect, it } from 'vitest';
import type { Lesson } from '../api-contracts';
import { StepLesson } from './step-lesson';

const text = (title: string): Lesson['blocks'][number] => ({ kind: 'text', title, text: 'Words.' });
const key: Lesson['blocks'][number] = {
  kind: 'key',
  title: 'What it is',
  text: 'A trace shows one request.',
};
function render(blocks: Lesson['blocks']) {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const fixture = TestBed.createComponent(StepLesson);
  fixture.componentRef.setInput('lesson', {
    id: 'l1',
    title: 'Read a trace',
    summary: 'Find the cause.',
    objectiveIds: [],
    blocks,
  });
  fixture.detectChanges();
  const element = fixture.nativeElement as HTMLElement;
  const press = (name: string) => {
    Array.from(element.querySelectorAll('button'))
      .find((b) => b.textContent?.trim() === name)!
      .click();
    fixture.detectChanges();
  };
  return { element, press };
}

describe('step lesson', () => {
  beforeEach(() => localStorage.clear());

  it('shows only the main sentences on request', () => {
    const { element, press } = render([text('Start'), key, text('End')]);
    expect(element.querySelectorAll('.step-row').length).toBe(3);
    press('Only the main points');
    expect(element.querySelectorAll('.step-row').length).toBe(1);
    expect(element.querySelector('.step-key')?.textContent).toContain('A trace shows one request.');
    press('Everything');
    expect(element.querySelectorAll('.step-row').length).toBe(3);
  });

  it('replaces code with its plain view, and separates what the code prints', () => {
    const { element, press } = render([
      {
        kind: 'code',
        title: 'Slowest step',
        text: 'print("search")\n\n# Result\nsearch',
        plain: {
          text: 'The search took half of the time.',
          bars: [{ title: 'Search', percent: 50 }],
        },
      },
    ]);
    expect(element.querySelector('.step-code')?.textContent).not.toContain('Result');
    expect(element.querySelector('.step-output pre')?.textContent).toBe('search');
    press('Without code');
    expect(element.querySelector('.step-code')).toBeNull();
    expect(element.querySelector('.step-bars')?.textContent).toContain('50 %');
  });

  it('lists the sections of a long lesson only', () => {
    const titles = ['A', 'B', 'C', 'D', 'E', 'F'];
    expect(render(titles.map(text)).element.querySelectorAll('.step-sections li').length).toBe(6);
    TestBed.resetTestingModule();
    expect(render([text('A')]).element.querySelector('.step-sections')).toBeNull();
  });

  it('offers to continue at the section where the learner stopped', () => {
    localStorage.setItem(
      'learnforge.step:visitor::l1',
      JSON.stringify({ at: 3, of: 6, section: 'D' }),
    );
    const { element } = render(['A', 'B', 'C', 'D', 'E', 'F'].map(text));
    expect(element.querySelector('.step-resume')?.textContent).toContain('Continue at “D”');
  });
});
