import { describe, expect, it } from 'vitest';
import { blockWay } from './block-ways';

const gap = { column: 20, row: 40 };
const box = (column: number, row: number, wide = 1) => ({
  column,
  row,
  left: column * 120,
  top: row * 140,
  width: 100 * wide + 20 * (wide - 1),
  height: 100,
});
const start = (way: { line: string }) => way.line.split(/(?=[A-Z])/)[0].trim();

describe('lines between blocks', () => {
  it('go straight to a neighbour in either direction', () => {
    expect(blockWay(box(0, 0), box(1, 0), gap)).toEqual({
      line: expect.stringMatching(/^M100[ ,]50/),
      tip: 'M119 50l-8 -5v10z',
    });
    expect(blockWay(box(1, 0), box(0, 0), gap).tip).toBe('M101 50l8 -5v10z');
  });

  it('go down in a column and into a wide block', () => {
    expect(blockWay(box(1, 0), box(1, 1), gap).tip).toBe('M170 139l-5 -8h10z');
    expect(blockWay(box(1, 0), box(0, 1, 4), gap).tip).toBe('M170 139l-5 -8h10z');
  });

  it('leave below a block to reach an earlier column, each in its own lane', () => {
    const first = blockWay(box(3, 0), box(0, 1), gap, 1);
    const second = blockWay(box(3, 0), box(0, 1), gap, 2);
    expect(start(first)).not.toBe(start(second));
    expect(first.tip).toBe('M-1 190l-8 -5v10z');
  });
});
