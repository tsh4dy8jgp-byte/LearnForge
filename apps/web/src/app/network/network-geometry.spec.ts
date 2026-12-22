import { describe, expect, it } from 'vitest';
import { mapShape, routeSegments, simpleMap } from './network-geometry';
import { networkCourse } from './testing/network-course';

const { network, objectives } = networkCourse;

describe('network geometry', () => {
  it('draws a simple map in which every stop follows its prerequisites', () => {
    const shape = mapShape(network!, objectives, simpleMap(network!, objectives));
    const x = new Map(shape.stops.map((s) => [s.id, s.x]));
    for (const o of objectives)
      for (const before of o.prerequisites) expect(x.get(before)).toBeLessThan(x.get(o.id)!);
    const meet = shape.stops.find((s) => s.id === 'meet')!;
    expect(meet.interchange).toBe(true);
    expect(meet.bottom).toBeGreaterThan(meet.top);
    expect(shape.stops.map((s) => s.id)).toEqual(['a1', 'b1', 'meet', 'later']);
  });

  it('never stacks two interchanges that would overlap', () => {
    const lines = ['a', 'b', 'c', 'd'].map((id, i) => ({
      id,
      title: id,
      code: id,
      objectiveIds: i % 2 ? ['two'] : ['one'],
    }));
    const stops = ['one', 'two'].map((id) => ({ id, title: id, prerequisites: [] }));
    const shape = mapShape({ lines }, stops, simpleMap({ lines }, stops));
    expect(shape.stops[0].x).not.toBe(shape.stops[1].x);
  });

  it('highlights only the stretches that lead to stops on the route', () => {
    const shape = mapShape(network!, objectives, simpleMap(network!, objectives));
    expect(routeSegments(shape, [{ lineId: 'b', objectiveIds: ['b1', 'meet'] }])).toHaveLength(2);
    expect(routeSegments(shape, [{ lineId: 'b', objectiveIds: ['meet'] }])).toEqual([
      shape.lines[1].segments[1].points,
    ]);
  });
});
