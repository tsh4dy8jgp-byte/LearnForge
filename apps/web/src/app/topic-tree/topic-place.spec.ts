import { describe, expect, it } from 'vitest';
import { stopStates } from '../network/course-progress-map';
import { networkCourse, networkProgress } from '../network/testing/network-course';
import { directNeeds } from './topic-groups';
import { topicPlace } from './topic-place';
import { treeCourse } from './testing/tree-course';

describe('topic place', () => {
  it('says where a topic stands, what is left before it and what builds on it', () => {
    const place = topicPlace(treeCourse, stopStates(treeCourse, networkProgress), 'meet')!;
    expect(place.text).toBe('Topic 3 of 4, in Together');
    expect(place.waiting).toBe(
      'This topic builds on First of A and First of B, and you have 1 topic to go before it.',
    );
    expect(place.begin).toEqual({ nextToDo: 'b1', nextToDoTitle: 'First of B' });
    expect(place.next).toEqual([
      { id: 'later', title: 'Later on', opens: 'Something later', opensId: 'later' },
    ]);
  });

  it('has nothing to say for a course without a tree', () => {
    expect(topicPlace(networkCourse, new Map(), 'meet')).toBeUndefined();
  });

  it('leaves out needs that another need already brings', () => {
    const needs = directNeeds([
      { id: 'a', title: 'A', prerequisites: [] },
      { id: 'b', title: 'B', prerequisites: ['a'] },
      { id: 'c', title: 'C', prerequisites: ['a', 'b'] },
    ]);
    expect(needs.get('c')).toEqual(['b']);
  });
});
