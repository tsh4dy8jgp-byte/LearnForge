import { Location } from '@angular/common';
import { computed, effect, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { fillsWindow, PackLooks } from '../pack-design/pack-look';
import type { FramedCourse } from './course-sections';

/** What a page of a course tells the frame about itself. */
export interface FramePage {
  course: FramedCourse;
  /** The section the page belongs to. */
  section?: string;
  /** The page lies inside its section, and is not the section itself. */
  within?: boolean;
  /** Topics done, for a signed-in learner. */
  count?: { done: number; total: number };
  /** A timed exam is running: the bar shows no ways into the course. */
  quiet?: boolean;
}

const isCoursePage = (url: string) => /^\/(courses|attempts)\/[^/?#]/.test(url);

/**
 * What stands around the open page: the navigation of the site, or the bar of a course whose design fills the window.
 * The pages of a course report to it, so the frame changes together with the page and needs no request of its own.
 */
@Injectable({ providedIn: 'root' })
export class CourseFrame {
  private readonly looks = inject(PackLooks);
  /** Undefined until the first page of a course knows its course; null outside a course. */
  private readonly reported = signal<FramePage | null | undefined>(
    isCoursePage(inject(Location).path()) ? undefined : null,
  );
  /** The open page of a course that fills the window. */
  readonly page = computed(() => {
    const page = this.reported();
    return page && fillsWindow(this.looks.resolve(page.course.design)) ? page : null;
  });
  readonly look = computed(() => this.looks.resolve(this.page()?.course.design));
  readonly around = computed(() =>
    this.page() ? 'course' : this.reported() === undefined ? 'waiting' : 'site',
  );

  constructor() {
    inject(Router)
      .events.pipe(takeUntilDestroyed())
      .subscribe((event) => {
        if (event instanceof NavigationEnd && !isCoursePage(event.urlAfterRedirects))
          this.reported.set(null);
      });
  }

  /**
   * Follows the page that calls it, for as long as that page is open. Undefined means that the page does not know
   * its course yet, so whatever is around it stays; null means that the course could not be loaded.
   */
  follow(page: () => FramePage | null | undefined) {
    effect(() => {
      const next = page();
      if (next !== undefined) this.reported.set(next);
    });
  }
}
