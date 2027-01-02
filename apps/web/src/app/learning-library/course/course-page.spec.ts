import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { CourseCatalogDto } from '../../api-contracts';
import { AppearancePreferences } from '../../appearance/appearance-preferences';
import { Session } from '../../authentication/session';
import { blockCourse } from '../../course-blocks/testing/block-course';
import { CourseFrame } from '../../course-frame/course-frame';
import { networkCourse } from '../../network/testing/network-course';
import { treeCourse } from '../../topic-tree/testing/tree-course';
import { CoursePage } from './course-page';

const catalog: CourseCatalogDto = {
  id: 'arbitrary-subject',
  title: 'A generic subject',
  description: 'Example learning material',
  version: '1.0.0',
  license: 'CC0-1.0',
  profile: 'hybrid',
  goal: 'mastery',
  capabilities: { lessons: true, practice: true, assessments: true },
  objectives: [{ id: 'intro', title: 'Introduction', prerequisites: [] }],
  lessons: [
    {
      id: 'first',
      title: 'First lesson',
      summary: 'Read this first',
      objectiveIds: ['intro'],
      blocks: [],
    },
  ],
  sources: [],
  questionCount: 1,
  blueprints: [
    {
      id: 'short',
      title: 'Short session',
      count: 1,
      minutes: 5,
      size: 'short',
      objectiveIds: ['intro'],
      requiredKinds: [],
      objectiveWeights: {},
    },
  ],
  readiness: {
    shortAttempts: 5,
    fullAttempts: 3,
    threshold: 90,
    lookbackDays: 90,
    minimumFreshPercent: 100,
  },
};

async function render(
  data: CourseCatalogDto,
  query: Record<string, string> = {},
  signedIn = false,
  prepare = () => {},
) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
  });
  prepare();
  if (signedIn)
    TestBed.inject(Session).user.set({
      id: 'learner',
      email: 'learner@example.test',
      displayName: 'Learner',
      publisher: false,
    });
  const fixture = TestBed.createComponent(CoursePage);
  fixture.componentRef.setInput('id', data.id);
  for (const [name, value] of Object.entries(query)) fixture.componentRef.setInput(name, value);
  fixture.detectChanges();
  TestBed.tick();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/catalog/' + data.id).flush(data);
  if (signedIn)
    http.expectOne('/api/me/courses/' + data.id).flush({
      completedLessons: [],
      revisedLessons: [],
      objectives: [],
      nextSteps: [],
      enrollment: 'none',
    });
  if (data.network && !data.design?.tree) {
    await Promise.resolve();
    fixture.detectChanges();
    TestBed.tick();
    http
      .expectOne((r) => r.url.startsWith(`/api/catalog/${data.id}/route`))
      .flush({ to: 'meet', legs: [], stops: 0, changes: 0, minutes: null });
  }
  await fixture.whenStable();
  fixture.detectChanges();
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

describe('course presentation boundaries', () => {
  it('renders a lesson-only course without practice or exam controls', async () => {
    const { element, http } = await render({
      ...catalog,
      profile: 'course',
      goal: 'completion',
      capabilities: { lessons: true, practice: false, assessments: false },
      blueprints: [],
      questionCount: 0,
    });
    expect(
      Array.from(element.querySelectorAll('[role=tab]')).map((tab) => tab.textContent?.trim()),
    ).toEqual(['Lessons', 'Content map', 'References']);
    expect(element.querySelector('.reading')?.textContent).toContain('First lesson');
    expect(element.textContent).toContain('Sign in to save progress');
    http.verify();
  });

  it('defaults an exam-only pack to assessment setup without lesson or learn controls', async () => {
    const { element, http } = await render({
      ...catalog,
      profile: 'exam',
      goal: 'readiness',
      capabilities: { lessons: false, practice: false, assessments: true },
      lessons: [],
    });
    expect(element.querySelector('[role=tab][aria-selected=true]')?.textContent).toContain('Exams');
    expect(element.querySelector('lf-course-lessons')).toBeNull();
    const mode = Array.from(element.querySelectorAll('select')).find((select) =>
      select.closest('label')?.textContent?.includes('Feedback mode'),
    )!;
    expect(mode.value).toBe('mock');
    expect(Array.from(mode.options).map((option) => option.value)).toEqual(['mock']);
    http.verify();
  });

  it('honors objective deep links and sends the selected setup when starting a session', async () => {
    const { element, http, fixture } = await render(
      catalog,
      { tab: 'practice', objective: 'intro', blueprint: 'short', mode: 'learn' },
      true,
    );
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const selects = Array.from(element.querySelectorAll('select'));
    const value = (label: string) =>
      selects.find((select) => select.closest('label')?.textContent?.includes(label))?.value;
    expect(value('Feedback mode')).toBe('learn');
    expect(value('Practice focus')).toBe('objective');
    expect(value('Objective')).toBe('intro');
    element.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await Promise.resolve();
    const request = http.expectOne('/api/me/attempts');
    expect(request.request.body).toMatchObject({
      packId: catalog.id,
      blueprintId: 'short',
      mode: 'learn',
      focus: 'objective',
      objectiveId: 'intro',
    });
    request.flush({ id: 'new-attempt' });
    await fixture.whenStable();
    expect(navigate).toHaveBeenCalledWith(['/attempts', 'new-attempt']);
    http.verify();
  });

  it('offers protected papers only in mock mode and resets the selection when switching back', async () => {
    const paper = { ...catalog.blueprints[0], id: 'paper', title: 'Fixed paper' };
    const { element, fixture, http } = await render(
      { ...catalog, blueprints: [paper, ...catalog.blueprints], mockOnlyBlueprintIds: ['paper'] },
      { tab: 'practice', blueprint: 'paper', mode: 'mock' },
    );
    const [blueprint, mode] = Array.from(element.querySelectorAll('select'));
    expect(blueprint.value).toBe('paper');
    expect(mode.value).toBe('mock');

    mode.value = 'learn';
    mode.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    expect(Array.from(blueprint.options, (option) => option.value)).toEqual(['short']);
    expect(blueprint.value).toBe('short');
    http.verify();
  });

  it('opens a network course on its map and hides sessions when it has none to set up', async () => {
    const { element } = await render(networkCourse);
    const tabs = Array.from(element.querySelectorAll('[role="tab"]'), (t) => t.textContent?.trim());
    expect(tabs[0]).toBe('Network');
    expect(tabs).not.toContain('Practice & exams');
    expect(element.querySelector('lf-course-network')).not.toBeNull();
    expect(element.textContent).not.toContain('1 questions');
  });

  it('opens a course with a topic tree on its topics, and never asks for a route', async () => {
    vi.stubGlobal(
      'ResizeObserver',
      class {
        observe() {}
        disconnect() {}
      },
    );
    const { element, http } = await render(treeCourse);
    const tabs = Array.from(element.querySelectorAll('[role="tab"]'), (t) => t.textContent?.trim());
    expect(tabs[0]).toBe('Topics');
    expect(element.querySelector('lf-course-topics')).not.toBeNull();
    expect(element.querySelector('lf-course-network')).toBeNull();
    http.verify();
  });

  describe('with a block map', () => {
    const course: CourseCatalogDto = {
      ...blockCourse,
      capabilities: { lessons: true, practice: true, assessments: true, flashcards: true },
      flashcards: [],
    };
    const text = (element: HTMLElement) => element.textContent!.replace(/\s+/g, ' ');

    beforeEach(() => {
      localStorage.clear();
      Element.prototype.scrollIntoView = vi.fn();
      vi.stubGlobal(
        'ResizeObserver',
        class {
          observe() {}
          disconnect() {}
        },
      );
    });

    it('opens on the map, and each subject on its own page', async () => {
      const { fixture, element, http } = await render(course);
      expect(element.querySelector('h1')?.textContent).toBe(course.title);
      expect(element.querySelector('lf-block-map')).not.toBeNull();
      expect(text(element)).toContain('0 of 5 topics done');
      element.querySelector<HTMLButtonElement>('.blocks-next')!.click();
      await fixture.whenStable();
      expect(element.querySelector('.blocks-details strong')?.textContent).toBe('First of A');

      fixture.componentRef.setInput('tab', 'map');
      fixture.componentRef.setInput('to', 'meet');
      await fixture.whenStable();
      expect(element.querySelector('h1')?.textContent).toBe('The basics');
      http.verify();
    });

    it('leaves its sections and the way out to the bar of the course', async () => {
      const { fixture, element } = await render(course, { tab: 'practice' }, true);
      const frame = TestBed.inject(CourseFrame);
      expect(element.querySelector('[role="tab"]')).toBeNull();
      expect(element.querySelector('.breadcrumb')).toBeNull();
      expect(frame.around()).toBe('course');
      expect(frame.page()).toMatchObject({
        section: 'practice',
        within: false,
        count: { done: 0, total: 5 },
      });
      // Each section has a title of its own, and only the map introduces the course.
      for (const [tab, title, content] of [
        ['practice', 'Practice & exams', 'lf-practice-setup'],
        ['learn', 'Lessons', 'lf-course-lessons'],
        ['flashcards', 'Flashcards', 'lf-course-flashcards'],
        ['sources', 'References', '.course-sources'],
      ]) {
        fixture.componentRef.setInput('tab', tab);
        await Promise.resolve();
        fixture.detectChanges();
        expect(Array.from(element.querySelectorAll('h1'), (h) => h.textContent?.trim())).toEqual([
          title,
        ]);
        expect(element.querySelector(content)).not.toBeNull();
        expect(element.querySelector('.study-time, .blocks-next')).toBeNull();
        expect(frame.page()?.section).toBe(tab);
      }
    });

    it('says what the chosen session holds instead of a word about learning', async () => {
      const { element, fixture } = await render(course, {
        tab: 'practice',
        mode: 'mock',
        blueprint: 'test',
      });
      const exam = course.blueprints.find((b) => b.id === 'test')!;
      const facts = () => text(element.querySelector<HTMLElement>('.session-facts')!);
      expect(facts()).toContain(exam.title);
      expect(facts()).toContain(`${exam.count} questions`);
      expect(facts()).toContain(`${exam.minutes} minutes`);
      expect(element.querySelector('.recommendation')).toBeNull();

      const mode = Array.from(element.querySelectorAll('select')).find((s) =>
        s.closest('label')?.textContent?.includes('Feedback mode'),
      )!;
      mode.value = 'learn';
      mode.dispatchEvent(new Event('change'));
      fixture.detectChanges();
      expect(facts()).toContain('No time limit');
    });

    it('marks a subject as a page inside the map', async () => {
      await render(course, { tab: 'map', to: 'meet' });
      expect(TestBed.inject(CourseFrame).page()).toMatchObject({ section: 'map', within: true });
    });

    it('keeps the tabs of the site when its map no longer fits the release', async () => {
      const { element } = await render({
        ...course,
        design: { ...course.design!, tree: null, blocks: null },
      });
      expect(element.querySelector('[role="tab"]')).not.toBeNull();
      expect(TestBed.inject(CourseFrame).around()).toBe('site');
    });

    it('keeps the tabs of the site when only its view applies', async () => {
      const { element } = await render(
        // Without dark colours, a learner on Midnight sees the map in the colours of the site.
        {
          ...course,
          design: { ...course.design!, palette: { light: course.design!.palette.light } },
        },
        {},
        false,
        () => TestBed.inject(AppearancePreferences).setColorScheme('midnight'),
      );
      expect(element.querySelector('lf-block-map')).not.toBeNull();
      expect(element.querySelector('[role="tab"]')?.textContent?.trim()).toBe('Course map');
      expect(element.querySelector('.breadcrumb')).not.toBeNull();
      expect(TestBed.inject(CourseFrame).around()).toBe('site');
    });
  });
});
