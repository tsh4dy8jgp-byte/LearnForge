import { Component, computed, input } from '@angular/core';
import type { DesignSummary } from '../api-contracts';

/** A pack's cover, drawn in its own colours. Decorative: the course title is always next to it. */
@Component({
  selector: 'lf-pack-cover',
  host: {
    'aria-hidden': 'true',
    '[style.background]': 'colors().background',
    '[style.color]': 'colors().foreground',
    '[attr.data-pack-type]': 'design().type',
  },
  template: `<strong>{{ design().cover.mark }}</strong
    ><span [style.background]="colors().accent"></span>`,
})
export class PackCover {
  readonly design = input.required<DesignSummary>();
  readonly dark = input(false);
  protected readonly colors = computed(() => {
    const { palette, cover } = this.design();
    const colors = (this.dark() && palette.dark) || palette.light;
    return {
      background: colors[cover.background],
      foreground: colors[cover.foreground],
      accent: colors.accent,
    };
  });
}
