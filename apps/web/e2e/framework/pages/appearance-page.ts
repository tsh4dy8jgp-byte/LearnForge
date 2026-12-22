import { expect, type Page } from '@playwright/test';
import type { SiteSettings } from '../../../src/app/api-contracts';

const storageKey = 'learnforge.appearance.v1';

export class AppearancePage {
  constructor(private readonly page: Page) {}

  async overrideSiteDefaults(
    defaults: Pick<SiteSettings, 'layout' | 'colorScheme' | 'primaryColor'>,
  ) {
    await this.page.route('**/api/site-settings', async (route) => {
      const response = await route.fetch();
      const settings: SiteSettings = await response.json();
      await route.fulfill({ response, json: { ...settings, ...defaults } });
    });
  }

  async open() {
    await this.page.goto('/appearance');
  }

  async expectTitle(title: string) {
    await expect(this.page).toHaveTitle(title);
  }

  async choose(name: string) {
    const option = this.option(name);
    await this.page.locator('label').filter({ has: option }).click();
    await expect(option).toBeChecked();
  }

  async turnOffPackDesigns() {
    await this.page.getByLabel('Use pack designs').uncheck();
  }

  async advanceChoiceWithKeyboard(from: string) {
    await this.option(from).press('ArrowRight');
  }

  async expectChoice(name: string) {
    await expect(this.option(name)).toBeChecked();
  }

  async expectLayout(layout: string) {
    await expect(this.page.locator('html')).toHaveAttribute('data-layout', layout);
  }

  async expectPalette(scheme: string) {
    await expect(this.page.locator('html')).toHaveAttribute('data-color-scheme', scheme);
  }

  async expectStyle(style: 'modern' | 'classic') {
    await expect(this.page.locator('html')).toHaveAttribute('data-style', style);
  }

  async reload() {
    await this.page.reload();
  }

  async resetToSiteDefaults() {
    await this.page.getByRole('button', { name: 'Use site defaults' }).click();
  }

  async expectNoStoredPreference() {
    expect(await this.page.evaluate((key) => localStorage.getItem(key), storageKey)).toBeNull();
  }

  async expectPrimaryColor(color: string) {
    expect(
      await this.page.evaluate(() =>
        getComputedStyle(document.documentElement).getPropertyValue('--green').trim(),
      ),
    ).toBe(color);
  }

  async railBackground() {
    return this.page.locator('.sidebar').evaluate((rail) => getComputedStyle(rail).backgroundColor);
  }

  async expectRailBackgroundChanged(previous: string) {
    expect(await this.railBackground()).not.toBe(previous);
  }

  async expectPaletteContrast(scheme: string, minimum: number) {
    const contrasts = await this.page.evaluate(() => {
      // Resolve the actual CSS tokens in the browser, including color-mix values.
      const canvas = document.createElement('canvas');
      canvas.width = canvas.height = 1;
      const context = canvas.getContext('2d');
      if (!context) throw new Error('Unable to create a canvas context for palette measurement');
      const probe = document.createElement('span');
      document.body.append(probe);

      const luminance = (token: string) => {
        probe.style.color = `var(${token})`;
        context.fillStyle = getComputedStyle(probe).color;
        context.fillRect(0, 0, 1, 1);
        const [red, green, blue] = [...context.getImageData(0, 0, 1, 1).data]
          .slice(0, 3)
          .map((value) => {
            const channel = value / 255;
            return channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4;
          });
        return red * 0.2126 + green * 0.7152 + blue * 0.0722;
      };
      const pairs = [
        ['--ink', '--paper'],
        ['--ink', '--white'],
        ['--ink', '--lime'],
        ['--muted', '--paper'],
        ['--muted', '--white'],
        ['--muted', '--subtle'],
        ['--green', '--paper'],
        ['--green', '--white'],
        ['--green', '--lime'],
        ['--on-primary', '--green'],
        ['--on-danger', '--danger-solid'],
        ['--success-text', '--success-bg'],
        ['--warning-text', '--warning-bg'],
        ['--danger-text', '--danger-bg'],
      ] as const;

      try {
        return pairs.map(([foreground, background]) => {
          const a = luminance(foreground);
          const b = luminance(background);
          return {
            pair: `${foreground} on ${background}`,
            ratio: (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05),
          };
        });
      } finally {
        probe.remove();
      }
    });
    for (const { pair, ratio } of contrasts) {
      expect(ratio, `${scheme}: ${pair}`).toBeGreaterThanOrEqual(minimum);
    }
  }

  private option(name: string) {
    return this.page.getByRole('radio', { name, exact: true });
  }
}
