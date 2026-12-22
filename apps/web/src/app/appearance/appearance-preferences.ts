import { DOCUMENT } from '@angular/common';
import { computed, inject, Injectable, signal } from '@angular/core';
import type { SiteColorScheme, SiteLayout } from '../api-contracts';

export const layouts = [
  { id: 'sidebar', name: 'Workspace', description: 'A familiar sidebar with everything in reach.' },
  { id: 'header', name: 'Campus', description: 'Navigation across the top. More room to explore.' },
  {
    id: 'focus',
    name: 'Focus',
    description: 'A centred workspace with a quieter, single-column dashboard.',
  },
] as const satisfies ReadonlyArray<{ id: SiteLayout; name: string; description: string }>;

export type SiteStyle = 'modern' | 'classic';

// Style is a browser preference only: every deployment defaults to Modern, and Classic keeps the original look.
export const styles = [
  {
    id: 'modern',
    name: 'Modern',
    description: 'Clean sans-serif type, a dark navigation rail and compact cards.',
  },
  {
    id: 'classic',
    name: 'Classic',
    description: 'The original look: serif accents, soft panels and a light sidebar.',
  },
] as const satisfies ReadonlyArray<{ id: SiteStyle; name: string; description: string }>;
export const defaultStyle: SiteStyle = 'modern';

export const colorSchemes = [
  { id: 'brand', name: 'Site brand', description: 'Botanical greens, or your site’s own accent.' },
  { id: 'ocean', name: 'Ocean', description: 'Cool blues and crisp, airy surfaces.' },
  { id: 'plum', name: 'Plum', description: 'Soft lavender with rich violet accents.' },
  { id: 'terracotta', name: 'Terracotta', description: 'Warm clay, cream, and a little sunshine.' },
  { id: 'midnight', name: 'Midnight', description: 'Deep slate with luminous mint accents.' },
] as const satisfies ReadonlyArray<{ id: SiteColorScheme; name: string; description: string }>;

export const appearanceStorageKey = 'learnforge.appearance.v1';
type Preferences = {
  style?: SiteStyle;
  layout?: SiteLayout;
  colorScheme?: SiteColorScheme;
  packDesigns?: boolean;
};
type SiteDefaults = { layout: SiteLayout; colorScheme: SiteColorScheme };

@Injectable({ providedIn: 'root' })
export class AppearancePreferences {
  private readonly document = inject(DOCUMENT);
  private readonly defaults = signal<SiteDefaults>({
    layout: 'sidebar',
    colorScheme: 'brand',
  });
  private readonly preferences = signal<Preferences>({});
  readonly style = computed(() => this.preferences().style ?? defaultStyle);
  readonly layout = computed(() => this.preferences().layout ?? this.defaults().layout);
  readonly colorScheme = computed(
    () => this.preferences().colorScheme ?? this.defaults().colorScheme,
  );
  // On by default; off keeps the site's look inside every course.
  readonly packDesigns = computed(() => this.preferences().packDesigns ?? true);
  readonly customized = computed(() => Object.keys(this.preferences()).length > 0);
  readonly storageNotice = signal('');

  initialize(defaults: SiteDefaults) {
    this.defaults.set(defaults);
    // Validate each field independently so outdated or corrupt browser data cannot break startup.
    try {
      const value: unknown = JSON.parse(
        this.document.defaultView?.localStorage.getItem(appearanceStorageKey) ?? 'null',
      );
      const preferences: Preferences = {};
      if (value && typeof value === 'object') {
        if ('style' in value && styles.some((item) => item.id === value.style))
          preferences.style = value.style as SiteStyle;
        if ('layout' in value && layouts.some((item) => item.id === value.layout))
          preferences.layout = value.layout as SiteLayout;
        if ('colorScheme' in value && colorSchemes.some((item) => item.id === value.colorScheme))
          preferences.colorScheme = value.colorScheme as SiteColorScheme;
        if ('packDesigns' in value && typeof value.packDesigns === 'boolean')
          preferences.packDesigns = value.packDesigns;
      }
      this.preferences.set(preferences);
    } catch {
      this.preferences.set({});
    }
    this.apply();
  }

  setStyle(style: SiteStyle) {
    this.save({ ...this.preferences(), style });
  }
  setLayout(layout: SiteLayout) {
    this.save({ ...this.preferences(), layout });
  }
  setColorScheme(colorScheme: SiteColorScheme) {
    this.save({ ...this.preferences(), colorScheme });
  }
  setPackDesigns(packDesigns: boolean) {
    this.save({ ...this.preferences(), packDesigns });
  }
  reset() {
    this.save({});
  }

  private save(preferences: Preferences) {
    this.preferences.set(preferences);
    this.apply();
    this.storageNotice.set('');
    try {
      const storage = this.document.defaultView?.localStorage;
      if (!storage) throw new Error('Storage unavailable');
      if (this.customized()) storage.setItem(appearanceStorageKey, JSON.stringify(preferences));
      else storage.removeItem(appearanceStorageKey);
    } catch {
      this.storageNotice.set(
        'Your choice is applied for now. This browser could not save it for your next visit.',
      );
    }
  }

  private apply() {
    const root = this.document.documentElement;
    root.dataset['style'] = this.style();
    root.dataset['layout'] = this.layout();
    root.dataset['colorScheme'] = this.colorScheme();
  }
}
