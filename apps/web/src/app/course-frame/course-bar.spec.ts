import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { Session } from '../authentication/session';
import { blockCourse } from '../course-blocks/testing/block-course';
import { CourseBar } from './course-bar';
import type { FramePage } from './course-frame';

const course = {
  ...blockCourse,
  capabilities: { lessons: true, practice: true, assessments: true, flashcards: true },
};

function render(page: Partial<FramePage> = {}, signedIn = true) {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideRouter([])] });
  if (signedIn)
    TestBed.inject(Session).user.set({
      id: 'learner',
      email: 'learner@example.test',
      displayName: 'Nora',
      publisher: false,
    });
  const fixture = TestBed.createComponent(CourseBar);
  fixture.componentRef.setInput('page', { course, ...page });
  fixture.detectChanges();
  const element = fixture.nativeElement as HTMLElement;
  const sections = () =>
    Array.from(element.querySelectorAll<HTMLAnchorElement>('.course-sections a'));
  return { fixture, element, sections };
}

describe('CourseBar', () => {
  beforeEach(() => {
    // jsdom has no modal dialogs.
    HTMLDialogElement.prototype.showModal = vi.fn();
    HTMLDialogElement.prototype.close = vi.fn();
  });

  it('leads out of the course, to its start and to its sections', () => {
    const { element, sections } = render({ section: 'learn' });
    expect(element.querySelector('.course-leave')?.getAttribute('href')).toBe('/courses');
    expect(element.querySelector('.course-home')?.textContent).toContain(course.title);
    expect(sections().map((a) => [a.textContent?.trim(), a.getAttribute('href')])).toEqual([
      ['Course map', `/courses/${course.id}?tab=map`],
      ['Lessons', `/courses/${course.id}?tab=learn`],
      ['Flashcards', `/courses/${course.id}?tab=flashcards`],
      ['Practice & exams', `/courses/${course.id}?tab=practice`],
      ['References', `/courses/${course.id}?tab=sources`],
    ]);
    expect(
      sections().filter((a) => a.ariaCurrent === 'page' || a.getAttribute('aria-current')),
    ).toHaveLength(1);
    expect(sections()[1].getAttribute('aria-current')).toBe('page');
  });

  it('marks the section around a page without calling it the page', () => {
    const { sections } = render({ section: 'map', within: true });
    expect(sections()[0].getAttribute('aria-current')).toBe('true');
  });

  it('shows how far the learner is', () => {
    const { element } = render({ count: { done: 12, total: 90 } });
    expect(element.querySelector('.course-count')?.textContent?.replace(/\s+/g, ' ')).toContain(
      '12 of 90',
    );
  });

  it('offers no ways into the course during a timed exam', () => {
    const { element, sections } = render({ quiet: true, count: { done: 1, total: 2 } });
    expect(sections()).toEqual([]);
    expect(element.querySelector('.course-count')).toBeNull();
    expect(element.querySelector('.course-leave')).not.toBeNull();
    expect(element.textContent).toContain('Appearance');
  });

  it('opens the account of the learner, who can sign out there', () => {
    const { fixture, element } = render();
    const signOut = vi.fn();
    fixture.componentInstance.signOut.subscribe(signOut);
    element.querySelector<HTMLButtonElement>('.course-menu-button')!.click();
    expect(HTMLDialogElement.prototype.showModal).toHaveBeenCalled();
    const menu = element.querySelector('dialog')!;
    expect(menu.textContent).toContain('Nora');
    expect(menu.querySelector('a[href="/settings"]')).not.toBeNull();
    Array.from(menu.querySelectorAll('button'))
      .find((b) => b.textContent?.trim() === 'Sign out')!
      .click();
    expect(signOut).toHaveBeenCalledOnce();
  });

  it('asks visitors to sign in', () => {
    const { element } = render({}, false);
    expect(element.querySelector('.course-account a[href="/sign-in"]')).not.toBeNull();
    expect(element.textContent).not.toContain('Sign out');
  });
});
