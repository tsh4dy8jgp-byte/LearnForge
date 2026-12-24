import { DecimalPipe } from '@angular/common';
import { Component, computed, input, signal } from '@angular/core';
import type { LessonTimeline } from '../api-contracts';

// The steps of one request over time. A question to it lights up the steps that answer it.
@Component({
  selector: 'lf-run-timeline',
  imports: [DecimalPipe],
  template: `
    <section class="step-dark step-timeline" [attr.aria-label]="title()">
      @if (timeline().asks.length) {
        <div
          class="step-choice inverted"
          role="group"
          [attr.aria-label]="timeline().asksLabel || 'Ask the run'"
        >
          <strong>{{ timeline().asksLabel || 'Ask the run' }}:</strong>
          @for (ask of timeline().asks; track ask.title; let i = $index) {
            <button type="button" [attr.aria-pressed]="i === asked()" (click)="asked.set(i)">
              {{ ask.title }}
            </button>
          }
        </div>
      }
      <table>
        <caption class="sr-only">
          {{
            title()
          }}
        </caption>
        <thead>
          <tr>
            <th scope="col">Step</th>
            <th scope="col" class="when">When it ran</th>
            <th scope="col">Time</th>
            @if (timeline().noteLabel) {
              <th scope="col">{{ timeline().noteLabel }}</th>
            }
          </tr>
        </thead>
        <tbody>
          @for (s of timeline().spans; track $index; let i = $index) {
            <tr [class.on]="lit().has(i)">
              <th scope="row">
                {{ s.title }}
                @if (code() && s.code) {
                  <code>{{ s.code }}</code>
                }
              </th>
              <td class="when">
                <i
                  aria-hidden="true"
                  [class.whole]="s.start === 0 && s.seconds === end()"
                  [style.left.%]="(s.start / end()) * 100"
                  [style.width.%]="(s.seconds / end()) * 100"
                ></i>
              </td>
              <td>{{ s.seconds | number: '1.1-2' }} s</td>
              @if (timeline().noteLabel) {
                <td>{{ s.note }}</td>
              }
            </tr>
          }
        </tbody>
      </table>
      @if (timeline().asks[asked()]; as ask) {
        <p class="step-answer" role="status">{{ ask.answer }}</p>
      }
    </section>
  `,
})
export class RunTimeline {
  readonly timeline = input.required<LessonTimeline>();
  readonly title = input.required<string>();
  /** False when the reader chose to read without code. */
  readonly code = input(true);
  protected readonly asked = signal(0);
  protected readonly end = computed(() =>
    Math.max(...this.timeline().spans.map((s) => s.start + s.seconds)),
  );
  protected readonly lit = computed(() => new Set(this.timeline().asks[this.asked()]?.spans ?? []));
}
