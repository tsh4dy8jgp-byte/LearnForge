import { Component, computed, inject, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Session } from '../authentication/session';
import { Icon } from '../icons/icon';
import { SiteSettingsStore } from '../site/site-settings-store';
import type { FramePage } from './course-frame';
import { courseSections } from './course-sections';

/**
 * The bar of a course that fills the window. The app draws it in the colours of the course, and a design cannot move,
 * rename or cover the ways out of the course, to the appearance settings and to the account.
 */
@Component({
  selector: 'lf-course-bar',
  imports: [RouterLink, Icon],
  templateUrl: './course-bar.html',
})
export class CourseBar {
  readonly page = input.required<FramePage>();
  readonly signOut = output();
  protected readonly session = inject(Session);
  protected readonly site = inject(SiteSettingsStore);
  protected readonly sections = computed(() =>
    this.page().quiet
      ? []
      : courseSections(this.page().course, { title: 'Course map', first: true }).map((s) => ({
          ...s,
          current: s.id !== this.page().section ? null : this.page().within ? 'true' : 'page',
        })),
  );

  /** The space around the open menu belongs to the dialog itself. */
  protected closeOutside(event: Event, menu: HTMLDialogElement) {
    if (event.target === menu) menu.close();
  }
}
