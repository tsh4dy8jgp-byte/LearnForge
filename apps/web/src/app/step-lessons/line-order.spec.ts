import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import type { Answer, InlineResultDto, Question } from '../api-contracts';
import { LineOrder } from './line-order';

const question = {
  id: 'build',
  kind: 'sequence',
  prompt: 'Order the lines.',
  selectCount: 2,
  options: [
    { id: 'b', text: '    second()' },
    { id: 'a', text: '    first()' },
  ],
  slots: [],
  order: { before: 'def run():' },
} as unknown as Question;

describe('line order', () => {
  it('moves lines with buttons, keeps the focus and marks the line the server names', async () => {
    const fixture = TestBed.createComponent(LineOrder);
    fixture.componentRef.setInput('question', question);
    let sent: Answer | undefined;
    fixture.componentInstance.run.subscribe((a) => (sent = a));
    document.body.append(fixture.nativeElement);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const codes = () =>
      Array.from(element.querySelectorAll('.step-line code')).map((c) => c.textContent?.trim());
    const runIt = () => element.querySelector<HTMLButtonElement>('.step-controls button')!.click();
    expect(codes()).toEqual(['def run():', 'second()', 'first()']);

    runIt();
    expect(sent?.selected).toEqual(['b', 'a']);
    fixture.componentRef.setInput('result', {
      answer: { selected: ['b', 'a'], slots: {} },
      grade: {
        fullyCorrect: false,
        explanation: '',
        details: [{ right: false, title: 'Too early', feedback: 'Something comes before this.' }],
      },
    } as unknown as InlineResultDto);
    fixture.detectChanges();
    expect(element.querySelector('.step-line.on code')?.textContent?.trim()).toBe('second()');
    expect(element.querySelector('.step-say')?.textContent).toContain('Too early');

    element.querySelector<HTMLButtonElement>('[aria-label="Move up: first()"]')!.click();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(codes()).toEqual(['def run():', 'first()', 'second()']);
    expect(element.querySelector('.step-line.on')).toBeNull();
    // The line is now at the top, so its other button takes the focus.
    expect(document.activeElement?.getAttribute('aria-label')).toBe('Move down: first()');
    expect(element.querySelector('[role="status"]')?.textContent).toBe('Now line 1 of 2');
    element.remove();
  });
});
