import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import type { StrokePoint } from '../api-contracts';
import { StrokePad } from './stroke-pad';

async function render() {
  const fixture = TestBed.createComponent(StrokePad);
  fixture.componentRef.setInput('task', { language: 'zh', reading: 'shí', character: '十' });
  fixture.componentRef.setInput('strokes', []);
  const emitted: StrokePoint[][][] = [];
  fixture.componentInstance.changed.subscribe((strokes) => {
    emitted.push(strokes);
    fixture.componentRef.setInput('strokes', strokes);
  });
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;
  const pad = element.querySelector('svg')!;
  pad.getBoundingClientRect = () => new DOMRect(0, 0, 100, 100);
  const press = async (...keys: string[]) => {
    for (const key of keys) pad.dispatchEvent(new KeyboardEvent('keydown', { key }));
    await fixture.whenStable();
  };
  const point = async (type: string, clientX: number, clientY: number) => {
    pad.dispatchEvent(
      Object.assign(new MouseEvent(type, { clientX, clientY, button: 0 }), {
        isPrimary: true,
        pointerId: 1,
      }),
    );
    await fixture.whenStable();
  };
  const button = async (name: string) => {
    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(name))!.click();
    await fixture.whenStable();
  };
  return { element, emitted, press, point, button, fixture };
}

describe('StrokePad', () => {
  it('records a stroke steered with the keyboard', async () => {
    const { element, emitted, press } = await render();
    await press('ArrowLeft', ' ', 'ArrowRight', 'ArrowRight', ' ');
    expect(emitted).toEqual([
      [
        [
          { x: 450, y: 500 },
          { x: 500, y: 500 },
          { x: 550, y: 500 },
        ],
      ],
    ]);
    expect(element.querySelector('[aria-live]')?.textContent).toContain('Stroke 1 finished');
    await press(' ', 'ArrowDown', 'Escape');
    expect(emitted).toHaveLength(1);
  });

  it('records a drawn stroke in the square’s own units', async () => {
    const { emitted, point } = await render();
    await point('pointerdown', 10, 20);
    await point('pointermove', 50, 20);
    await point('pointerup', 90, 20);
    expect(emitted).toEqual([
      [
        [
          { x: 100, y: 200 },
          { x: 500, y: 200 },
          { x: 900, y: 200 },
        ],
      ],
    ]);
  });

  it('builds a stroke from single taps, so nothing needs a drag', async () => {
    const { emitted, point, button } = await render();
    for (const x of [10, 90]) {
      await point('pointerdown', x, 50);
      await point('pointerup', x, 50);
    }
    expect(emitted).toHaveLength(0);
    await button('End stroke');
    expect(emitted[0]).toEqual([
      [
        { x: 100, y: 500 },
        { x: 900, y: 500 },
      ],
    ]);
    await button('Undo');
    expect(emitted[1]).toEqual([]);
  });

  it('keeps long strokes within the limit of 200 points, ends included', async () => {
    const { emitted, point } = await render();
    await point('pointerdown', 0, 0);
    for (let i = 1; i < 300; i++) await point('pointermove', i % 2 ? 100 : 0, i / 3);
    await point('pointerup', 50, 100);
    expect(emitted[0][0]).toHaveLength(200);
    expect(emitted[0][0][0]).toEqual({ x: 0, y: 0 });
    expect(emitted[0][0].at(-1)).toEqual({ x: 500, y: 1000 });
  });
});
