import { Component, computed, inject, signal } from '@angular/core';
import {
  AppearancePreferences,
  colorSchemes,
  layouts,
  styles,
  type SiteStyle,
} from './appearance-preferences';
import type { SiteColorScheme, SiteLayout } from '../api-contracts';
import { Icon } from '../icons/icon';

@Component({
  selector: 'app-appearance',
  imports: [Icon],
  templateUrl: './appearance-page.html',
})
export class AppearancePage {
  protected readonly appearance = inject(AppearancePreferences);
  protected readonly styles = styles;
  protected readonly layouts = layouts;
  protected readonly colorSchemes = colorSchemes;
  protected readonly announcement = signal('');
  protected readonly currentLook = computed(
    () =>
      `${styles.find((item) => item.id === this.appearance.style())?.name} · ${layouts.find((item) => item.id === this.appearance.layout())?.name} · ${colorSchemes.find((item) => item.id === this.appearance.colorScheme())?.name}`,
  );

  protected chooseStyle(style: SiteStyle) {
    this.appearance.setStyle(style);
    this.announce();
  }
  protected chooseLayout(layout: SiteLayout) {
    this.appearance.setLayout(layout);
    this.announce();
  }
  protected chooseScheme(scheme: SiteColorScheme) {
    this.appearance.setColorScheme(scheme);
    this.announce();
  }
  protected reset() {
    this.appearance.reset();
    this.announcement.set(`Site defaults restored. ${this.currentLook()}.`);
  }
  private announce() {
    this.announcement.set(`${this.currentLook()} applied.`);
  }
}
