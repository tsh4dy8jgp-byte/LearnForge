import { Component, computed, input } from '@angular/core';
import type { Lesson } from '../api-contracts';

// A small picture of what a part of a stop looks like, chosen from its first block. Decoration only.
@Component({
  selector: 'lf-step-picture',
  host: { 'aria-hidden': 'true' },
  template: `
    <svg viewBox="0 0 320 210" preserveAspectRatio="xMidYMid slice" focusable="false">
      @switch (kind()) {
        @case ('flow') {
          <path class="band" d="M0 116h320v34H0z" />
          <path class="dim" d="M39 0h2v210h-2zM119 0h2v210h-2zM199 0h2v210h-2zM279 0h2v210h-2z" />
          <path class="bright" d="M42 34h68l10 11-10 11H42zM122 78h68l10 11-10 11h-68z" />
          <path class="dark" d="M202 122h68l10 11-10 11h-68z" />
          <path class="dim" d="M132 166h66v22h-66l-10-11z" />
        }
        @case ('walk') {
          <path class="band" d="M0 86h320v30H0z" />
          <path class="bright" d="M26 30h70v10H26zM26 62h186v10H26zM26 182h166v10H26z" />
          <path class="dark" d="M51 96h128v10H51z" />
          <path class="dim" d="M77 130h115v10H77zM77 156h141v10H77z" />
        }
        @case ('question') {
          <path class="band" d="M0 72h320v34H0z" />
          <path class="bright" d="M26 34h140v10H26zM51 126h128v10H51zM51 166h154v10H51z" />
          <path class="dark" d="M26 84h108v10H26z" />
          <path class="arrow" d="M278 35l8 8 8-8M278 135l8-8 8 8M278 175l8-8 8 8" />
          <path class="arrow dark" d="M278 93l8-8 8 8" />
        }
        @default {
          <path class="dim" d="M0 176h320v3H0z" />
          <circle class="bright" cx="36" cy="169" r="7" />
          <circle class="bright" cx="112" cy="155" r="21" />
          <circle class="band" cx="228" cy="117" r="59" />
        }
      }
    </svg>
  `,
})
export class StepPicture {
  readonly lesson = input.required<Lesson>();
  protected readonly kind = computed(() => this.lesson().blocks[0]?.kind);
}
