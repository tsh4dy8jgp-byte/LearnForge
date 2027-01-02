import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import type { DesignOpening } from '../api-contracts';
import { OpeningPicture } from './opening-picture';

async function render(picture: DesignOpening) {
  const fixture = TestBed.createComponent(OpeningPicture);
  fixture.componentRef.setInput('picture', picture);
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

describe('opening picture', () => {
  it('counts the right cases of each version in words', async () => {
    const element = await render({
      comparison: {
        note: 'The same questions.',
        versions: [
          { title: 'Old', results: '10101' },
          { title: 'New', results: '11110' },
        ],
      },
    });
    expect(element.textContent).toContain('3 of 5');
    expect(element.textContent).toContain('4 of 5');
    expect(element.querySelectorAll('.wrong')).toHaveLength(3);
  });

  it('describes the curves for people who cannot see them', async () => {
    const element = await render({
      curves: { stop: 'Stop', rising: 'New', falling: 'Seen', description: 'Two curves part.' },
    });
    expect(element.querySelector('svg')?.getAttribute('aria-label')).toBe('Two curves part.');
  });

  it('can be scrolled with the keyboard where a terminal is wide', async () => {
    const element = await render({
      terminal: [{ command: 'pytest -q' }, { text: 'passed', marked: '24' }],
    });
    expect(element.querySelector('pre')?.tabIndex).toBe(0);
    expect(element.querySelector('pre')?.textContent).toContain('$ pytest -q');
  });
});
