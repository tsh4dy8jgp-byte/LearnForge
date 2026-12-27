import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { beforeEach, describe, expect, it } from 'vitest';
import { AppearancePreferences } from '../appearance/appearance-preferences';
import { blockCourse } from '../course-blocks/testing/block-course';
import { networkCourse } from '../network/testing/network-course';
import { treeCourse } from '../topic-tree/testing/tree-course';
import { CourseFrame, FramePage } from './course-frame';

@Component({ template: '' })
class Page {}

const routes = ['courses', 'courses/:id', 'courses/:id/stops/:stop', 'attempts/:id'].map(
  (path) => ({ path, component: Page }),
);

/** The frame as a page finds it, with what the page reports about its course. */
function follow(page = signal<FramePage | null | undefined>(undefined)) {
  const frame = TestBed.inject(CourseFrame);
  TestBed.runInInjectionContext(() => frame.follow(page));
  TestBed.tick();
  return { frame, page };
}
const report = (page: ReturnType<typeof follow>['page'], value: FramePage | null | undefined) => {
  page.set(value);
  TestBed.tick();
};

describe('CourseFrame', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ providers: [provideRouter(routes)] });
  });

  it('gives a course on a block map the whole window', () => {
    const { frame, page } = follow();
    report(page, { course: blockCourse });
    expect(frame.around()).toBe('course');
    expect(frame.page()?.course.title).toBe(blockCourse.title);
  });

  it.each([
    ['a course without a design', { ...blockCourse, design: null }],
    ['a network course', networkCourse],
    ['a topic tree', treeCourse],
  ])('keeps the navigation of the site around %s', (_, course) => {
    const { frame, page } = follow();
    report(page, { course });
    expect(frame.around()).toBe('site');
    expect(frame.page()).toBeNull();
  });

  it('gives the window back when the learner turns pack designs off', () => {
    const { frame, page } = follow();
    report(page, { course: blockCourse });
    TestBed.inject(AppearancePreferences).setPackDesigns(false);
    expect(frame.around()).toBe('site');
  });

  it('waits on a page of a course that is opened first, and shows the site if it cannot be loaded', async () => {
    await TestBed.inject(Router).navigateByUrl('/courses/blocks');
    const { frame, page } = follow();
    expect(frame.around()).toBe('waiting');
    report(page, null);
    expect(frame.around()).toBe('site');
  });

  it('stays from page to page of the course and ends when the learner leaves it', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/courses/blocks');
    const { frame, page } = follow();
    report(page, { course: blockCourse });
    await router.navigateByUrl('/courses/blocks/stops/meet');
    // The next page does not know its course yet.
    follow();
    expect(frame.around()).toBe('course');
    await router.navigateByUrl('/courses');
    expect(frame.around()).toBe('site');
  });

  it('keeps the navigation in place while the first course is loading', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/courses');
    const { frame } = follow();
    await router.navigateByUrl('/courses/blocks');
    expect(frame.around()).toBe('site');
  });
});
