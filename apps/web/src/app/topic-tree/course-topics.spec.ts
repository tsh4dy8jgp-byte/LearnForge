import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { networkProgress } from '../network/testing/network-course';
import { CourseTopics } from './course-topics';
import { treeCourse } from './testing/tree-course';

beforeEach(() =>
  vi.stubGlobal(
    'ResizeObserver',
    class {
      observe() {}
      disconnect() {}
    },
  ),
);

async function render(inputs: Record<string, unknown> = {}) {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const fixture = TestBed.createComponent(CourseTopics);
  const all = { course: treeCourse, progress: networkProgress, ...inputs };
  for (const [name, value] of Object.entries(all)) fixture.componentRef.setInput(name, value);
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;
  document.body.append(element);
  const words = (e: Element | null | undefined) => e?.textContent?.replace(/\s+/g, ' ').trim();
  const names = () => Array.from(element.querySelectorAll<HTMLElement>('.topic-name'));
  const cards = () =>
    Array.from(element.querySelectorAll('.topic-card'), (card) =>
      Array.from(card.children, words).filter(Boolean).join(' '),
    );
  return { fixture, element, words, names, cards };
}

describe('course topics', () => {
  it('opens the group with the next topic and says what is done', async () => {
    const { element, words, names, cards } = await render();
    expect(words(element.querySelector('h2'))).toBe('Beginning');
    expect(words(element.querySelector('header .muted'))).toBe('1 of 2 topics done');
    expect(cards()).toEqual(['First of A Done', 'First of B Next for you']);
    expect(names().map((n) => n.getAttribute('aria-expanded'))).toEqual(['true', null, null, null]);
    expect(words(element.querySelector('[aria-current]'))).toContain('Beginning 1');
  });

  it('shows the group of the topic in the address, with its neighbours in the course', async () => {
    const { element, words, cards } = await render({ to: 'meet' });
    expect(words(element.querySelector('h2'))).toBe('Together');
    expect(cards()[0]).toContain('Comes after First of A, First of B');
    const more = Array.from(element.querySelectorAll('summary'), words);
    expect(more).toEqual(['Topics you need first (2)', 'Dependent topics (1)']);
    expect(element.querySelector('details:last-child a')?.getAttribute('href')).toBe(
      '/courses/made-up/stops/later',
    );
  });

  it('moves through the tree with the arrow keys', async () => {
    const { fixture, names } = await render();
    const press = async (key: string) => {
      document.activeElement!.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true }));
      await fixture.whenStable();
    };
    names()[0].focus();
    await press('ArrowDown');
    await press('ArrowDown');
    expect(document.activeElement).toBe(names()[2]);
    await press('ArrowLeft');
    expect(document.activeElement).toBe(names()[0]);
    await press('ArrowLeft');
    expect(names()).toHaveLength(2);
    await press('End');
    expect(document.activeElement).toBe(names()[1]);
    await press('Home');
    await press('ArrowRight');
    expect(names()).toHaveLength(4);
  });

  it('starts at the beginning for a visitor', async () => {
    const { cards } = await render({ progress: null });
    expect(cards()[0]).toBe('First of A Next for you');
  });
});
