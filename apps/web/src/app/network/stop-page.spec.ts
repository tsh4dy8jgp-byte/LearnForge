import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { blockCourse } from '../course-blocks/testing/block-course';
import { CourseFrame } from '../course-frame/course-frame';
import { Session } from '../authentication/session';
import { treeCourse } from '../topic-tree/testing/tree-course';
import { StopPage } from './stop-page';
import { networkCourse, networkProgress } from './testing/network-course';

async function render(objectiveId: string, course = networkCourse) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
  });
  TestBed.inject(Session).user.set({
    id: 'learner',
    email: 'learner@example.test',
    displayName: 'Learner',
    publisher: false,
  });
  const fixture = TestBed.createComponent(StopPage);
  fixture.componentRef.setInput('id', networkCourse.id);
  fixture.componentRef.setInput('objectiveId', objectiveId);
  fixture.detectChanges();
  TestBed.tick();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/catalog/made-up').flush(course);
  http.expectOne('/api/me/courses/made-up').flush({
    completedLessons: ['a1-lesson'],
    revisedLessons: [],
    objectives: [],
    nextSteps: [],
    enrollment: 'active',
    stops: networkProgress,
  });
  await fixture.whenStable();
  fixture.detectChanges();
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}
const button = (element: HTMLElement, name: string) =>
  Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.trim() === name)!;

describe('stop page', () => {
  it('stands inside the map of a course that fills the window', async () => {
    const { element } = await render('meet', blockCourse);
    expect(TestBed.inject(CourseFrame).page()).toMatchObject({
      course: { title: blockCourse.title },
      section: 'map',
      within: true,
      count: { total: 5 },
    });
    // The way back to the subject is not the way back to the course, so it stays.
    expect(element.querySelector('.breadcrumb')?.textContent).toContain('back to the topics');
  });

  it('keeps the site around a course whose map no longer fits the release', async () => {
    await render('meet', {
      ...blockCourse,
      design: { ...blockCourse.design!, tree: null, blocks: null },
    });
    expect(TestBed.inject(CourseFrame).around()).toBe('site');
  });

  it('says which lines have arrived and resumes an open cross-check', async () => {
    const { element, http, fixture } = await render('meet');
    expect(element.querySelector('.arrivals')?.textContent).toContain(
      '1 of 2 lines has arrived. Line B is 1 stop away.',
    );
    expect(element.querySelector('.stop-actions a')?.textContent).toContain('Go to First of B');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    button(element, 'Try the cross-check now').click();
    await Promise.resolve();
    const start = http.expectOne('/api/me/attempts');
    expect(start.request.body).toMatchObject({
      packId: 'made-up',
      blueprintId: null,
      mode: 'learn',
      focus: 'crossCheck',
      objectiveId: 'meet',
    });
    const open = 'a'.repeat(32);
    start.flush(
      { detail: `Resume or finish your existing session: ${open}` },
      { status: 409, statusText: 'Conflict' },
    );
    await fixture.whenStable();
    expect(navigate).toHaveBeenCalledWith(['/attempts', open]);
  });

  it('describes a planned stop without lessons or a cross-check', async () => {
    const { element } = await render('later');
    expect(element.textContent).toContain('Not written yet.');
    expect(element.textContent).toContain('This stop is coming later.');
    expect(element.querySelector('button')).toBeNull();
    expect(element.querySelector('lf-lesson-content')).toBeNull();
  });

  it('speaks of topics, not of lines, when the course opens on a topic tree', async () => {
    const { element } = await render('meet', treeCourse);
    expect(element.querySelector('.breadcrumb')?.textContent).toContain('back to the topics');
    expect(element.querySelector('.eyebrow')?.textContent?.trim()).toBe('Together');
    expect(element.querySelector('.stop-actions a')?.textContent).toContain('Go to First of B');
    expect(element.querySelector('.next-stops')?.textContent).toContain('Something later');
    expect(element.textContent).not.toMatch(/\b(lines?|stops?|interchange)\b|the network/i);
  });
});
