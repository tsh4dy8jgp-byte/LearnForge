import { describe, expect, it } from 'vitest';
import { BlockProgress, clock } from './block-progress';
import { blockCourse, blockProgress } from './testing/block-course';

const states = (progress: BlockProgress) =>
  Object.fromEntries([...progress.blocks.values()].map((b) => [b.id, b.state]));

describe('block progress', () => {
  it('starts a visitor at the first block', () => {
    const progress = new BlockProgress(blockCourse, null);
    expect(progress.next?.id).toBe('a1');
    expect(states(progress)).toEqual({
      a1: 'next',
      b1: 'later',
      extra: 'later',
      meet: 'later',
      later: 'later',
      test: 'later',
    });
  });

  it('has one next block, and an optional topic is only ever ready', () => {
    const progress = new BlockProgress(blockCourse, blockProgress(['a1', 'b1']));
    expect(states(progress)).toMatchObject({ extra: 'ready', meet: 'next', test: 'later' });
    expect(progress.blocks.get('extra')?.meta).toBe('2 h 30, optional');
    expect(progress.blocks.get('meet')?.meta).toBe('Next for you');
  });

  it('never waits for an optional topic', () => {
    const progress = new BlockProgress(blockCourse, blockProgress(['a1', 'b1', 'meet']));
    expect(states(progress)).toMatchObject({ extra: 'ready', later: 'next', test: 'ready' });
    expect(progress.blocks.get('later')?.first).toEqual([]);
  });

  it('takes a finished exam as done and leaves it out of the count', () => {
    const progress = new BlockProgress(
      blockCourse,
      blockProgress(['a1', 'b1', 'meet', 'later', 'extra']),
      ['test'],
    );
    expect(progress.next).toBeUndefined();
    expect(progress.blocks.get('test')?.state).toBe('done');
    expect(progress.count(true)).toEqual({ done: 5, total: 5 });
    expect(progress.count(false)).toEqual({ done: 4, total: 4 });
  });

  it('writes estimates in steps of ten minutes', () => {
    expect([4, 44, 60, 186].map(clock)).toEqual(['10 min', '40 min', '1 h', '3 h 10']);
  });
});
