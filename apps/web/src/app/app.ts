import { Session } from './authentication/session';
import { Component, effect, inject, signal } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ApiClient } from './http/api-client';
import { message } from './http/api-error';
import { SiteSettingsStore } from './site/site-settings-store';
import { Icon } from './icons/icon';
import { CourseBar } from './course-frame/course-bar';
import { CourseFrame } from './course-frame/course-frame';
import { PackDesign } from './pack-design/pack-design';
@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Icon, CourseBar, PackDesign],
  templateUrl: './app.html',
})
export class App {
  protected readonly session = inject(Session);
  private readonly api = inject(ApiClient);
  protected readonly site = inject(SiteSettingsStore);
  protected readonly frame = inject(CourseFrame);
  private readonly router = inject(Router);
  private readonly document = inject(DOCUMENT);
  protected readonly error = signal('');
  constructor() {
    this.router.events.pipe(takeUntilDestroyed()).subscribe((event) => {
      if (event instanceof NavigationEnd) this.document.getElementById('main')?.focus();
    });
    // The page behind the shell shows when a browser scrolls past the end, so it takes the colour of the course too.
    effect(() => {
      this.document.documentElement.style.backgroundColor = this.frame.look()?.colors?.paper ?? '';
    });
  }
  protected async logout() {
    try {
      await this.api.post('/auth/logout');
      await this.session.clear();
      await this.router.navigateByUrl('/sign-in');
    } catch (e) {
      this.error.set(message(e));
    }
  }
}
