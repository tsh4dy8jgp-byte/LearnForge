import { Component, computed, input } from '@angular/core';
import type { DesignPicture } from '../api-contracts';

const check = (y: number) => `M56 ${y}l4 4l8 -10`;
const bar = (y: number) =>
  `M76 ${y}h15a2 2 0 0 1 2 2v1a2 2 0 0 1 -2 2h-15a2 2 0 0 1 -2 -2v-1a2 2 0 0 1 2 -2z`;
/** A stopwatch and a list of answers: every exam and cross-check has the same picture. */
const examPicture: DesignPicture = {
  line: 'M5 25a19 19 0 1 0 38 0a19 19 0 1 0 -38 0zM24 13v12l8 5M19 2h10',
  accentLine: check(12) + check(34),
  accentFill: bar(9) + bar(31),
};

/** The small drawing on a block. Decorative: the title is always next to it. */
@Component({
  selector: 'lf-block-picture',
  host: { 'aria-hidden': 'true' },
  template: `@if (shown(); as p) {
    <svg viewBox="0 0 96 48" focusable="false">
      <path class="line" [attr.d]="p.line" />
      <path class="fill" [attr.d]="p.fill" />
      <path class="line accent" [attr.d]="p.accentLine" />
      <path class="fill accent" [attr.d]="p.accentFill" />
    </svg>
  }`,
})
export class BlockPicture {
  readonly picture = input<DesignPicture | null>();
  readonly exam = input(false);
  protected readonly shown = computed(() => (this.exam() ? examPicture : this.picture()));
}
