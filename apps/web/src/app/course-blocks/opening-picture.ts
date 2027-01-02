import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import type { DesignOpening } from '../api-contracts';

/** Bar heights of a voice line, in percent. The line says nothing by itself, so every picture has the same one. */
const voice = Array.from({ length: 64 }, (_, i) =>
  Math.round(
    14 + 78 * Math.abs(Math.sin(i * 0.52)) * (0.55 + 0.45 * Math.sin(i * 0.13 + 1)) + (i % 5) * 1.5,
  ),
);

/** The picture at the top of a subject screen, drawn from the plain words of the design. */
@Component({
  selector: 'lf-opening-picture',
  imports: [NgTemplateOutlet],
  templateUrl: './opening-picture.html',
})
export class OpeningPicture {
  readonly picture = input.required<DesignOpening>();
  protected readonly voice = voice;
  protected readonly versions = computed(() =>
    (this.picture().comparison?.versions ?? []).map((v) => ({
      title: v.title,
      results: [...v.results].map((r) => r === '1'),
      right: [...v.results].filter((r) => r === '1').length,
    })),
  );
}
