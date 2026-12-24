import { describe, expect, it } from 'vitest';
import { arrowPoints, CardBox, roundedPath } from './card-arrows';

const gap = { column: 40, row: 28 };
/** A card in a grid of 100 by 50 cards. */
const card = (column: number, row: number): CardBox => ({
  id: `${column} ${row}`,
  left: column * 140,
  top: row * 78,
  width: 100,
  height: 50,
});

describe('card arrows', () => {
  it('goes straight to the card beside it', () => {
    expect(arrowPoints(card(0, 0), card(1, 0), gap)).toEqual([
      [100, 25],
      [140, 25],
    ]);
  });

  it('goes round to the card below, and to the one below on the left', () => {
    const below = arrowPoints(card(1, 0), card(1, 1), gap);
    expect(below[0][0]).toBe(240);
    expect(below.at(-1)).toEqual([240, 92]);
    const left = arrowPoints(card(1, 0), card(0, 1), gap);
    expect(left[0][0]).toBe(140);
    expect(left.at(-1)).toEqual([100, 92]);
  });

  it('never crosses a card on its way', () => {
    const cards = [0, 1, 2].flatMap((row) => [0, 1, 2].map((column) => card(column, row)));
    for (const from of cards)
      for (const to of cards) {
        if (from === to) continue;
        for (const lane of [-5, 0, 5]) {
          const points = arrowPoints(from, to, gap, lane);
          points.slice(1).forEach(([x2, y2], i) => {
            const [x1, y1] = points[i];
            expect(x1 === x2 || y1 === y2).toBe(true);
            for (const c of cards)
              expect(
                Math.max(x1, x2) > c.left &&
                  Math.min(x1, x2) < c.left + c.width &&
                  Math.max(y1, y2) > c.top &&
                  Math.min(y1, y2) < c.top + c.height,
                `${from.id} to ${to.id} through ${c.id}`,
              ).toBe(false);
          });
        }
      }
  });

  it('rounds the corners', () => {
    expect(
      roundedPath([
        [0, 0],
        [20, 0],
        [20, 30],
      ]),
    ).toBe('M0 0L12 0Q20 0 20 8L20 30');
  });
});
