import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { BlockMap } from './block-map';
import { BlockProgress } from './block-progress';
import { blockCourse, blockProgress } from './testing/block-course';

beforeEach(() => {
  Element.prototype.scrollIntoView = vi.fn();
  vi.stubGlobal(
    'ResizeObserver',
    class {
      observe() {}
      disconnect() {}
    },
  );
});

async function render(done = ['a1', 'b1']) {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const fixture = TestBed.createComponent(BlockMap);
  fixture.componentRef.setInput('course', blockCourse);
  fixture.componentRef.setInput('progress', new BlockProgress(blockCourse, blockProgress(done)));
  const element = fixture.nativeElement as HTMLElement;
  document.body.append(element);
  await fixture.whenStable();
  const words = (e: Element | null) =>
    e?.innerHTML.replace(/<.*?>/gs, ' ').replace(/\s+/g, ' ').trim();
  const block = (id: string) => element.querySelector<HTMLButtonElement>('#block-' + id)!;
  const click = async (button: HTMLElement) => {
    button.focus();
    button.click();
    await fixture.whenStable();
  };
  return { fixture, element, words, block, click };
}

describe('block map', () => {
  it('shows every topic and exam with its state in words', async () => {
    const { element, words, block } = await render();
    expect(Array.from(element.querySelectorAll('h2'), words)).toEqual(['The start', 'The end']);
    expect(words(block('a1'))).toBe('First of A Done');
    expect(words(block('meet'))).toBe('Where they meet Next for you , with a cross-check');
    expect(words(block('extra'))).toBe('An extra 2 h 30, optional');
    expect(words(block('later'))).toContain('About later');
    expect(words(block('test'))).toBe('The test Exam, 20 min');
  });

  it('opens the details of any block, also one that is best done later', async () => {
    const { element, words, block, click } = await render();
    await click(block('later'));
    const details = element.querySelector('.blocks-details')!;
    expect(words(details)).toContain('Best after: Where they meet.');
    const links = Array.from(details.querySelectorAll('a'), (a) => a.getAttribute('href'));
    expect(links).toEqual(['/courses/made-up/stops/later', '/courses/made-up?tab=map&to=later']);
    await click(block('test'));
    expect(element.querySelectorAll('.blocks-details')).toHaveLength(1);
    expect(element.querySelector('.blocks-details a')?.getAttribute('href')).toBe(
      '/courses/made-up?tab=practice&mode=mock&blueprint=test',
    );
  });

  it('closes the details with Escape and returns to the block', async () => {
    const { fixture, element, block, click } = await render();
    await click(block('meet'));
    const link = element.querySelector<HTMLElement>('.blocks-details a')!;
    link.focus();
    link.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    await fixture.whenStable();
    expect(element.querySelector('.blocks-details')).toBeNull();
    expect(document.activeElement).toBe(block('meet'));
  });

  it('hides the optional blocks with the switch', async () => {
    const { element, block, click } = await render();
    const optional = element.querySelector<HTMLElement>('[role=switch]')!;
    expect(optional.getAttribute('aria-checked')).toBe('true');
    await click(optional);
    expect(optional.getAttribute('aria-checked')).toBe('false');
    expect(block('extra')).toBeNull();
    expect(element.querySelectorAll('.block')).toHaveLength(5);
  });

  it('goes to the block it is asked to show', async () => {
    const { fixture, element, block } = await render();
    fixture.componentRef.setInput('show', { id: 'meet' });
    await fixture.whenStable();
    expect(document.activeElement).toBe(block('meet'));
    expect(element.querySelector('.blocks-details strong')?.textContent).toBe('Where they meet');
  });
});
