import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { beforeEach, describe, expect, it } from 'vitest';
import { App } from './app';
import { blockCourse } from './course-blocks/testing/block-course';
import { CourseFrame } from './course-frame/course-frame';

let created = 0;
@Component({ selector: 'lf-test-page', template: 'The page' })
class Page {
  constructor() {
    created++;
  }
}

describe('App', () => {
  beforeEach(() => {
    created = 0;
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          { path: 'courses', component: Page },
          { path: 'courses/:id', component: Page },
        ]),
      ],
    });
  });

  it('replaces its own navigation with the bar of a course, and keeps the open page', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/courses');
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const site = () => element.querySelectorAll('.sidebar, .topbar, footer').length;
    expect(site()).toBe(3);

    await router.navigateByUrl('/courses/blocks');
    await fixture.whenStable();
    created = 0;
    TestBed.runInInjectionContext(() =>
      TestBed.inject(CourseFrame).follow(() => ({ course: blockCourse })),
    );
    await fixture.whenStable();
    expect(site()).toBe(0);
    expect(element.querySelector('lf-course-bar')).not.toBeNull();
    expect(element.querySelector('lf-test-page')).not.toBeNull();
    expect(created).toBe(0);

    // The colours reach everything around the page, up to the edge of the window.
    const paper = blockCourse.design!.palette.light.paper;
    expect(element.querySelector<HTMLElement>('.shell')!.style.getPropertyValue('--paper')).toBe(
      paper,
    );
    expect(document.documentElement.style.backgroundColor).not.toBe('');
    // The first thing the keyboard reaches is still the way past the bar.
    expect(element.querySelector('a, button')?.textContent).toBe('Skip to content');

    await router.navigateByUrl('/courses');
    await fixture.whenStable();
    expect(site()).toBe(3);
    expect(element.querySelector('lf-course-bar')).toBeNull();
    expect(document.documentElement.style.backgroundColor).toBe('');
  });
});
