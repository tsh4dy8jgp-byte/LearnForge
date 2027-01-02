import { computed, Directive, inject, input } from '@angular/core';
import type { DesignSummary } from '../api-contracts';
import { PackLooks } from './pack-look';

// Sets design tokens on its own element only, so navigation and other pages keep the site's design.
// data-color-scheme makes derived tints (--lime and others) recalculate from the pack's colours.
@Directive({
  selector: '[lfPackDesign]',
  host: {
    '[class.pack-design]': '!!look()',
    '[class.pack-colors]': '!!colors()',
    '[attr.data-pack-type]': 'look()?.type',
    '[attr.data-pack-corners]': 'look()?.corners',
    '[attr.data-pack-lessons]': 'look()?.lessons',
    '[attr.data-color-scheme]': "colors() ? (look()?.dark ? 'midnight' : 'pack') : null",
    '[style.--paper]': 'colors()?.paper',
    '[style.--white]': 'colors()?.surface',
    '[style.--ink]': 'colors()?.ink',
    '[style.--muted]': 'colors()?.muted',
    '[style.--line]': 'colors()?.line',
    '[style.--border-strong]': 'colors()?.muted',
    '[style.--green]': 'colors()?.primary',
    '[style.--on-primary]': 'colors()?.onPrimary',
    // --orange is also a text colour, and a pack's accent only has to be readable behind its own text.
    '[style.--orange]': 'colors()?.primary',
    '[style.--deep-fill]': 'colors()?.deep',
    // Stays strong in the dark, where the primary colour turns pale.
    '[style.--strong-fill]': 'look()?.strong?.primary',
    '[style.--on-strong-fill]': 'look()?.strong?.onPrimary',
    '[style.--accent-fill]': 'colors()?.accent',
    '[style.--on-accent]': 'colors()?.onAccent',
  },
})
export class PackDesign {
  private readonly looks = inject(PackLooks);
  readonly design = input<DesignSummary | null | undefined>(null, { alias: 'lfPackDesign' });
  protected readonly look = computed(() => this.looks.resolve(this.design()));
  protected readonly colors = computed(() => this.look()?.colors);
}
