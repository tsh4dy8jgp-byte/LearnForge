import { computed, inject, Injectable } from '@angular/core';
import type { DesignColors, DesignSummary, SitePackDesigns } from '../api-contracts';
import { AppearancePreferences } from '../appearance/appearance-preferences';
import { SiteSettingsStore } from '../site/site-settings-store';

export interface PackLook {
  view: DesignSummary['view'];
  /** Absent when only the pack's view applies. */
  type?: DesignSummary['type'];
  corners?: DesignSummary['corners'];
  colors?: DesignColors;
  /** The light palette, whose primary colour stays strong enough for large areas in the dark. */
  strong?: DesignColors;
  lessons?: DesignSummary['lessons'];
  dark: boolean;
}

/** Views that show the course as topics in an outline, without lines and stops. */
export const showsTopics = (look: PackLook | null | undefined) =>
  look?.view === 'tree' || look?.view === 'blocks';

/**
 * A course that opens on a block map and brings its colours is drawn from edge to edge, with a bar of its own in place
 * of the site's navigation.
 */
export const fillsWindow = (look: PackLook | null | undefined) =>
  look?.view === 'blocks' && !!look.colors;

/** Learner first, then the pack, then the site's defaults; a site setting can limit or switch off pack designs. */
export function resolveLook(
  design: DesignSummary | null | undefined,
  options: { learner: boolean; site: SitePackDesigns; dark: boolean },
): PackLook | null {
  if (!design || !options.learner || options.site === 'off') return null;
  if (options.site === 'viewOnly') return { view: design.view, dark: options.dark };
  // Without a dark palette, a learner on Midnight keeps Midnight's colours.
  const colors = options.dark ? (design.palette.dark ?? undefined) : design.palette.light;
  return {
    view: design.view,
    type: design.type,
    corners: design.corners,
    lessons: design.lessons,
    colors,
    strong: colors && design.palette.light,
    dark: options.dark,
  };
}

@Injectable({ providedIn: 'root' })
export class PackLooks {
  private readonly appearance = inject(AppearancePreferences);
  private readonly site = inject(SiteSettingsStore);
  private readonly options = computed(() => ({
    learner: this.appearance.packDesigns(),
    site: this.site.settings().packDesigns ?? ('full' as const),
    dark: this.appearance.colorScheme() === 'midnight',
  }));
  resolve(design: DesignSummary | null | undefined) {
    return resolveLook(design, this.options());
  }
}
