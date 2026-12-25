import { roundedPath } from '../topic-tree/card-arrows';

export interface BlockBox {
  left: number;
  top: number;
  width: number;
  height: number;
  column: number;
  row: number;
}
export interface BlockWay {
  key: string;
  line: string;
  tip: string;
  done: boolean;
  optional: boolean;
}
type Point = [x: number, y: number];

const right = ([x, y]: Point) => `M${x} ${y}l-8 -5v10z`;
const left = ([x, y]: Point) => `M${x} ${y}l8 -5v10z`;
const down = ([x, y]: Point) => `M${x} ${y}l-5 -8h10z`;

/** The line from one block to another through the gaps of the grid, with the tip of its arrow. */
export function blockWay(
  a: BlockBox,
  b: BlockBox,
  gap: { column: number; row: number },
  lane = 0,
): { line: string; tip: string } {
  const middle = (box: BlockBox) => box.top + box.height / 2;
  const out = a.left + a.width;
  // An even shift keeps two lines in the same gap apart.
  const shift = lane % 2 ? 7 : -5;
  const line = (points: Point[]) => roundedPath(points, 9);
  const half = Math.min(a.width, b.width) / 2;
  if (b.row > a.row && (a.column === b.column || b.width > a.width * 1.5) && b.left <= a.left) {
    const x = Math.max(a.left, b.left) + half;
    return {
      line: line([
        [x, a.top + a.height],
        [x, b.top - 7],
      ]),
      tip: down([x, b.top - 1]),
    };
  }
  if (a.row === b.row && b.left < a.left) {
    const end = b.left + b.width + 1;
    return {
      line: line([
        [a.left, middle(a)],
        [end + 7, middle(a)],
      ]),
      tip: left([end, middle(a)]),
    };
  }
  const end = b.left - 1;
  const into = b.left - gap.column / 2;
  if (a.row === b.row)
    return {
      line: line([
        [out, middle(a)],
        [end - 7, middle(a)],
      ]),
      tip: right([end, middle(a)]),
    };
  const tip = right([end, middle(b)]);
  const last: Point[] = [
    [into, middle(b)],
    [end - 7, middle(b)],
  ];
  if (Math.abs(b.left - out - gap.column) < 2)
    return { line: line([[out, middle(a)], [into, middle(a)], ...last]), tip };
  // Along the gap above the lower of the two blocks.
  const along = (b.row < a.row ? a.top : b.top) - gap.row / 2 + shift;
  if (b.left > a.left) {
    const x = out + gap.column / 2;
    return {
      line: line([[out, middle(a)], [x, middle(a)], [x, along], [into, along], ...last]),
      tip,
    };
  }
  const x = a.left + a.width / 2 + shift;
  return { line: line([[x, a.top + a.height], [x, along], [into, along], ...last]), tip };
}
