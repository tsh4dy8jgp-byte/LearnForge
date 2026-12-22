import { httpResource } from '@angular/common/http';
import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AttemptState } from './attempt-state';
import { ActiveSession } from './active-session';
import { AttemptResults } from './attempt-results';
import { Icon } from '../icons/icon';
import type { CourseCatalogDto } from '../api-contracts';
import { CrossCheckSession } from '../cross-check/cross-check-session';
import { PackDesign } from '../pack-design/pack-design';

@Component({
  imports: [RouterLink, ActiveSession, AttemptResults, Icon, CrossCheckSession, PackDesign],
  providers: [AttemptState],
  templateUrl: './attempt-page.html',
})
export class AttemptPage {
  protected readonly state = inject(AttemptState);
  private readonly learningPack = computed(() => {
    const attempt = this.state.attempt();
    // Timed mocks always use the site's design.
    return attempt?.mode === 'learn' ? attempt.packId : undefined;
  });
  private readonly catalog = httpResource<CourseCatalogDto>(() =>
    this.learningPack() ? `/api/catalog/${this.learningPack()}` : undefined,
  );
  protected readonly course = computed(() =>
    this.catalog.hasValue() ? this.catalog.value() : undefined,
  );
  // A cross-check that was just passed stays open on its verdict; reopened later, it shows as a result.
  protected readonly crossCheck = computed(() => {
    const attempt = this.state.attempt();
    return (
      attempt?.focus === 'crossCheck' && (attempt.status === 'inProgress' || this.state.ranHere())
    );
  });
}
