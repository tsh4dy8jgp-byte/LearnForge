import { expect, type Page } from '@playwright/test';

/** The bar around a course whose design fills the window. */
export class CourseFrame {
  private readonly bar;
  private readonly menu;

  constructor(private readonly page: Page) {
    this.bar = page.locator('.course-bar');
    this.menu = page.getByRole('dialog', { name: 'Menu' });
  }

  /** The bar stands alone: nothing of the site's navigation is left beside it. */
  async expectShown() {
    await expect(this.bar).toBeVisible();
    await expect(this.page.locator('.sidebar, .topbar, footer')).toHaveCount(0);
  }

  async expectGone() {
    await expect(this.page.locator('.sidebar')).toBeVisible();
    await expect(this.bar).toHaveCount(0);
  }

  async openSection(name: string) {
    await this.bar.getByRole('link', { name, exact: true }).click();
    await expect(this.bar.getByRole('link', { name, exact: true })).toHaveAttribute(
      'aria-current',
      'page',
    );
  }

  async expectQuiet() {
    await expect(this.bar.getByRole('navigation')).toHaveCount(0);
  }

  async leave() {
    await this.bar.getByRole('link', { name: 'Learning library' }).click();
  }

  /** Opens the menu, looks around and closes it, all with the keyboard. */
  async useMenuWithKeyboard(entries: string[]) {
    const button = this.bar.getByRole('button');
    await button.press('Enter');
    for (const name of entries)
      await expect(
        this.menu.getByRole('link', { name }).or(this.menu.getByRole('button', { name })),
      ).toBeVisible();
    expect(await this.menu.evaluate((menu) => menu.contains(document.activeElement))).toBe(true);
    await this.page.keyboard.press('Escape');
    await expect(this.menu).toBeHidden();
    await expect(button).toBeFocused();
  }

  async chooseFromMenu(name: string) {
    await this.bar.getByRole('button').click();
    await this.menu.getByRole('link', { name }).click();
    await expect(this.menu).toBeHidden();
  }

  /**
   * Finds everything on the page that is still drawn in a colour or a font of the site's own look.
   * White belongs to both, and the colours of success, warnings and errors are the site's in every course.
   */
  async expectNoSiteLook(where: string) {
    await this.expectShown();
    const found = await this.page.evaluate(() => {
      const root = document.documentElement;
      const probe = root.appendChild(document.createElement('i'));
      const colour = (value: string) => {
        probe.style.color = '';
        probe.style.color = value;
        return getComputedStyle(probe).color;
      };
      const tokens = 'paper sidebar ink muted line border-strong green orange lime subtle';
      const site = new Map(
        `${tokens} secondary-tint focus rail rail-text rail-accent`
          .split(' ')
          .map((name) => [colour(`var(--${name})`), name] as const),
      );
      site.delete(colour('#fff'));
      probe.remove();
      const leftovers = new Set<string>();
      const note = (element: Element, what: string, value: string) => {
        const name = site.get(value);
        if (name) leftovers.add(`${element.tagName}.${element.className}: ${what} is ${name}`);
      };
      if (getComputedStyle(root).backgroundColor === colour('var(--paper)'))
        leftovers.add('the page behind the course');
      for (const element of document.body.querySelectorAll<HTMLElement>('*')) {
        if (element.closest('svg') || !element.checkVisibility({ visibilityProperty: true }))
          continue;
        const style = getComputedStyle(element);
        note(element, 'background', style.backgroundColor);
        for (const side of ['Top', 'Right', 'Bottom', 'Left'] as const)
          if (parseFloat(style[`border${side}Width`]))
            note(element, 'border', style[`border${side}Color`]);
        const written =
          element.matches('input, select') ||
          [...element.childNodes].some((n) => n.nodeType === Node.TEXT_NODE && n.nodeValue?.trim());
        if (!written) continue;
        note(element, 'text', style.color);
        if (/^"?(Geist|Georgia|Inter)/.test(style.fontFamily))
          leftovers.add(`${element.tagName}.${element.className}: font is ${style.fontFamily}`);
      }
      return [...leftovers].slice(0, 12);
    });
    expect(found, where).toEqual([]);
    await this.expectReadable(where);
  }

  /** Every text stands out from its ground: 4.5 to 1, and 3 to 1 for large text. */
  private async expectReadable(where: string) {
    const faint = await this.page.evaluate(() => {
      const canvas = document.createElement('canvas');
      canvas.width = canvas.height = 1;
      const context = canvas.getContext('2d', { willReadFrequently: true })!;
      // Paints colours over each other, so that see-through ones count as the learner sees them.
      const seen = (colours: string[]) => {
        context.fillStyle = '#fff';
        context.fillRect(0, 0, 1, 1);
        for (const colour of colours) {
          context.fillStyle = colour;
          context.fillRect(0, 0, 1, 1);
        }
        return [...context.getImageData(0, 0, 1, 1).data].slice(0, 3);
      };
      const luminance = (colours: string[]) => {
        const [red, green, blue] = seen(colours).map((value) => {
          const channel = value / 255;
          return channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4;
        });
        return red * 0.2126 + green * 0.7152 + blue * 0.0722;
      };
      const faint = new Set<string>();
      for (const element of document.body.querySelectorAll<HTMLElement>('*')) {
        const text = [...element.childNodes]
          .filter((node) => node.nodeType === Node.TEXT_NODE)
          .map((node) => node.nodeValue?.trim())
          .join('');
        if (!text || !element.checkVisibility({ visibilityProperty: true })) continue;
        // The marked line of a program stands on a band that is an element of its own.
        if (element.closest('.step-line.on, :disabled')) continue;
        const grounds: string[] = [];
        for (let at: Element | null = element; at; at = at.parentElement)
          grounds.unshift(getComputedStyle(at).backgroundColor);
        const style = getComputedStyle(element);
        const [light, dark] = [luminance(grounds), luminance([...grounds, style.color])].sort(
          (a, b) => b - a,
        );
        const size = parseFloat(style.fontSize);
        const large = size >= 24 || (size >= 18.66 && Number(style.fontWeight) >= 700);
        const contrast = (light + 0.05) / (dark + 0.05);
        if (contrast < (large ? 3 : 4.5))
          faint.add(`${element.tagName}.${element.className} ${contrast.toFixed(1)}: ${text}`);
      }
      return [...faint].slice(0, 12);
    });
    expect(faint, `${where}: faint text`).toEqual([]);
  }
}
