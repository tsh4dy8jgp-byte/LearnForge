import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { BlockProgress } from './block-progress';
import { SubjectScreen } from './subject-screen';
import { blockCourse, blockProgress } from './testing/block-course';

beforeEach(() =>
  vi.stubGlobal(
    'ResizeObserver',
    class {
      observe() {}
      disconnect() {}
    },
  ),
);

async function render(to: string) {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const fixture = TestBed.createComponent(SubjectScreen);
  fixture.componentRef.setInput('course', blockCourse);
  fixture.componentRef.setInput(
    'progress',
    new BlockProgress(blockCourse, blockProgress(['a1', 'b1'])),
  );
  fixture.componentRef.setInput('to', to);
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;
  const words = (e: Element | null) =>
    e?.innerHTML.replace(/<.*?>/gs, ' ').replace(/\s+/g, ' ').trim();
  return { element, words, cards: () => Array.from(element.querySelectorAll('a.block')) };
}

describe('subject screen', () => {
  it('shows the subject of a topic with its opening picture and large cards', async () => {
    const { element, words, cards } = await render('meet');
    expect(words(element.querySelector('h1'))).toBe('The basics');
    expect(words(element.querySelector('.subject-lead'))).toContain('2 of 4 done, about 8 hours');
    expect(words(element.querySelector('.opening-answer'))).toContain('Why? Box Core So. A note.');
    expect(cards().map((c) => words(c.querySelector('strong')))).toEqual([
      'First of A',
      'First of B',
      'An extra',
      'Where they meet',
      'Do they fit?',
      'The test',
    ]);
    expect(cards().map((c) => c.getAttribute('href'))).toEqual([
      '/courses/made-up/stops/a1',
      '/courses/made-up/stops/b1',
      '/courses/made-up/stops/extra',
      '/courses/made-up/stops/meet',
      '/courses/made-up/stops/meet',
      '/courses/made-up?tab=practice&mode=mock&blueprint=test',
    ]);
    expect(words(element.querySelector('code .word'))).toBe('return');
  });

  it('names the topics around it in other subjects', async () => {
    const { element, words } = await render('later');
    expect(words(element.querySelector('.subject-around'))).toBe(
      'Best before this An extra Start Where they meet Start',
    );
    expect(element.querySelector('lf-opening-picture')).toBeNull();
  });
});
