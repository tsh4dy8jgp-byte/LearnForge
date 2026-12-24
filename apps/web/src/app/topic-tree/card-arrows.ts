export interface CardBox {
  id: string;
  left: number;
  top: number;
  width: number;
  height: number;
}
type Point = [x: number, y: number];

/** A line through the points with rounded corners. */
export function roundedPath(points: Point[], radius = 8): string {
  const [first, ...rest] = points;
  let path = `M${first[0]} ${first[1]}`;
  rest.forEach(([x, y], i) => {
    const next = rest[i + 1];
    if (!next) {
      path += `L${x} ${y}`;
      return;
    }
    const [px, py] = points[i];
    const before = Math.abs(x - px) + Math.abs(y - py);
    const after = Math.abs(next[0] - x) + Math.abs(next[1] - y);
    if (!before || !after) return;
    const r = Math.min(radius, before / 2, after / 2);
    path += `L${x - Math.sign(x - px) * r} ${y - Math.sign(y - py) * r}`;
    path += `Q${x} ${y} ${x + Math.sign(next[0] - x) * r} ${y + Math.sign(next[1] - y) * r}`;
  });
  return path;
}

/** The way from one card to another through the gaps of the grid, so an arrow never crosses a card. */
export function arrowPoints(
  from: CardBox,
  to: CardBox,
  gap: { column: number; row: number },
  lane = 0,
): Point[] {
  const right = (b: CardBox) => b.left + b.width;
  const middle = (b: CardBox) => b.top + b.height / 2;
  const sameRow = Math.abs(from.top - to.top) < 1;
  // The card beside it.
  if (sameRow && to.left > from.left && to.left - right(from) <= gap.column + 1)
    return [
      [right(from), middle(from)],
      [to.left, middle(to)],
    ];
  const oneDown = to.top - (from.top + from.height);
  const nextRow = oneDown > 0 && oneDown <= gap.row + 1;
  const low = from.top + from.height * 0.72;
  const high = to.top + to.height * 0.28;
  const half = gap.column / 2;
  // The card below: down on the right-hand side.
  if (nextRow && Math.abs(from.left - to.left) < 1) {
    const x = right(from) + half;
    return [
      [right(from), low],
      [x, low],
      [x, high],
      [right(to), high],
    ];
  }
  // The card below and one to the left: down through the gap between the two columns.
  if (nextRow && Math.abs(from.left - right(to) - gap.column) < 1) {
    const x = from.left - half;
    return [
      [from.left, low],
      [x, low],
      [x, high],
      [right(to), high],
    ];
  }
  // Anywhere else: out on the right, along the gap between two rows, and in on the left.
  const out = right(from) + half + lane;
  const into = to.left - half + lane;
  const along = from.top + from.height + gap.row / 2 + lane;
  return [
    [right(from), low],
    [out, low],
    [out, along],
    [into, along],
    [into, sameRow ? middle(to) : high],
    [to.left, sameRow ? middle(to) : high],
  ];
}
