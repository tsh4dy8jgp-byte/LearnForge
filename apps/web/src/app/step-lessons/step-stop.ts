import { Component, computed, inject, input, output } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import type { CourseCatalogDto, Lesson, Objective, StopState } from '../api-contracts';
import { list, plural } from '../network/stop-words';
import type { TopicPlace } from '../topic-tree/topic-place';
import { aboutTime, partTitle } from './part-title';
import { StepLesson, walks } from './step-lesson';
import { StepPicture } from './step-picture';
import { StepPositions } from './step-positions';

export interface StopLine {
  id: string;
  title: string;
  color: string;
  away: number;
  nextToDo?: string;
  nextToDoTitle?: string;
  opens?: string;
  opensId?: string;
}

// A stop in the step-by-step design: an overview where there is something to choose from, and one part on the page at a time.
@Component({
  selector: 'lf-step-stop',
  imports: [RouterLink, StepLesson, StepPicture],
  host: { class: 'step-scope' },
  templateUrl: './step-stop.html',
})
export class StepStop {
  readonly course = input.required<CourseCatalogDto>();
  readonly stop = input.required<Objective>();
  readonly state = input<StopState>();
  readonly lessons = input.required<Lesson[]>();
  readonly completed = input.required<ReadonlySet<string>>();
  readonly incoming = input.required<StopLine[]>();
  readonly outgoing = input.required<Pick<StopLine, 'id' | 'title' | 'opens' | 'opensId'>[]>();
  readonly arrival = input('');
  readonly holding = input<Pick<StopLine, 'nextToDo' | 'nextToDoTitle'>>();
  /** Set when the course opens on a topic tree instead of a network. */
  readonly topic = input<TopicPlace>();
  readonly hasCrossCheck = input(false);
  readonly signedIn = input(false);
  readonly busy = input(false);
  /** The lesson on the page; the overview, or the first lesson, when it is empty. */
  readonly part = input<string>();
  readonly complete = output<string>();
  readonly startCrossCheck = output();

  private readonly router = inject(Router);
  private readonly positions = inject(StepPositions);
  protected readonly plural = plural;
  protected readonly aboutTime = aboutTime;
  protected readonly teaching = computed(() => this.lessons().filter((l) => !l.role));
  protected readonly after = computed(() => this.lessons().filter((l) => l.role));
  protected readonly hasOverview = computed(
    () => this.hasCrossCheck() || this.teaching().length > 1 || !this.lessons().length,
  );
  protected readonly open = computed(
    () =>
      this.lessons().find((l) => l.id === this.part()) ??
      (this.hasOverview() ? undefined : this.lessons()[0]),
  );
  protected readonly next = computed(() => {
    const at = this.lessons().findIndex((l) => l.id === this.open()?.id);
    return this.lessons()[at + 1];
  });
  protected readonly place = computed(() => {
    const topic = this.topic();
    if (topic) return topic.text;
    const planned = new Set(
      (this.course().network?.lines ?? []).filter((l) => l.planned).flatMap((l) => l.objectiveIds),
    );
    const stops = this.course().objectives.filter((o) => !planned.has(o.id));
    const at = stops.findIndex((o) => o.id === this.stop().id);
    const names = [...new Set([...this.incoming(), ...this.outgoing()].map((l) => l.title))];
    const where =
      names.length < 2
        ? ''
        : names.length === 2
          ? `, where ${names[0]} meets ${names[1]}`
          : `, where ${list(names)} meet`;
    return at < 0 ? '' : `Stop ${at + 1} of ${stops.length}${where}`;
  });
  protected readonly cards = computed(() =>
    this.teaching().map((lesson) => {
      const position = this.positions.get({ packId: this.course().id, lessonId: lesson.id });
      const done = this.completed().has(lesson.id);
      return {
        lesson,
        done,
        begun: !done && !!position,
        title: partTitle(this.stop(), lesson),
        status: done
          ? 'Finished'
          : !position
            ? 'Not started'
            : walks(lesson.blocks[0])
              ? `You are at step ${position.at + 1} of ${position.of}`
              : `You are at “${position.section}”`,
      };
    }),
  );
  protected readonly resume = computed(() => {
    const open = this.cards().filter((c) => !c.done);
    const card = open.find((c) => c.begun) ?? open[0];
    if (card)
      return {
        id: card.lesson.id,
        label: `${open.length < this.cards().length || card.begun ? 'Continue' : 'Start'} with “${card.title}”`,
      };
    const rest = this.after().find((l) => !this.completed().has(l.id));
    return rest && { id: rest.id, label: this.goTo(rest) };
  });

  protected name(lesson: Lesson) {
    return partTitle(this.stop(), lesson);
  }
  protected goTo(lesson: Lesson) {
    return lesson.role === 'lab'
      ? 'Go to the lab'
      : lesson.role === 'exercises'
        ? 'Go to the exercises'
        : `Next: ${this.name(lesson)}`;
  }
  protected async finish(lesson: Lesson) {
    if (this.signedIn() && !this.completed().has(lesson.id)) this.complete.emit(lesson.id);
    const next = this.next();
    if (!next && !this.hasOverview()) return;
    await this.router.navigate(['/courses', this.course().id, 'stops', this.stop().id], {
      queryParams: next ? { part: next.id } : {},
    });
    scrollTo({ top: 0 });
  }
}
