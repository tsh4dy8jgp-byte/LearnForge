import {
  afterRenderEffect,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import type { CourseCatalogDto, StopProgress } from '../api-contracts';
import { met, stopStates } from '../network/course-progress-map';
import { minutesText, plural, stopWords } from '../network/stop-words';
import { arrowPoints, CardBox, roundedPath } from './card-arrows';
import {
  directNeeds,
  doneCount,
  groupOf,
  nextTopic,
  topicEntries,
  topicGroups,
  topicMinutes,
} from './topic-groups';
import { TopicTree } from './topic-tree';

// The topic tree view of a course: the outline on the left, and the topics of one group as cards joined by arrows.
@Component({
  selector: 'lf-course-topics',
  imports: [RouterLink, TopicTree],
  templateUrl: './course-topics.html',
})
export class CourseTopics {
  readonly course = input.required<CourseCatalogDto>();
  readonly progress = input<StopProgress[] | null>();
  /** A topic of the group to show, from the address, so a group can be shared and Back works. */
  readonly to = input<string>();

  private readonly grid = viewChild<ElementRef<HTMLElement>>('grid');
  private readonly width = signal(0);
  protected readonly boxes = signal<ReadonlyMap<string, CardBox>>(new Map());
  protected readonly treeOpen = signal(false);
  protected readonly plural = plural;
  protected readonly states = computed(() => stopStates(this.course(), this.progress()));
  protected readonly entries = computed(() => topicEntries(this.course().design!.tree!));
  private readonly groups = computed(() => topicGroups(this.entries()));
  private readonly needs = computed(() => directNeeds(this.course().objectives));
  protected readonly next = computed(() =>
    nextTopic(this.groups(), this.states(), this.course().objectives),
  );
  protected readonly group = computed(
    () =>
      groupOf(this.groups(), this.to()) ?? groupOf(this.groups(), this.next()) ?? this.groups()[0],
  );
  protected readonly done = computed(() => doneCount(this.group().objectiveIds, this.states()));
  protected readonly time = computed(() => {
    const minutes = this.group().objectiveIds.map((id) => topicMinutes(this.course(), id));
    return minutes.every((m) => m) ? minutesText(minutes.reduce((a, b) => a! + b!, 0)!) : '';
  });
  protected readonly cards = computed(() => this.group().objectiveIds.map((id) => this.topic(id)));
  /** Topics of other groups that this group builds on, and those that build on it. */
  protected readonly before = computed(() => {
    const here = this.group().objectiveIds;
    const needed = new Set(here.flatMap((id) => this.needs().get(id)!));
    return this.elsewhere((id) => needed.has(id));
  });
  protected readonly after = computed(() => {
    const here = new Set(this.group().objectiveIds);
    return this.elsewhere((id) =>
      this.needs()
        .get(id)!
        .some((need) => here.has(need)),
    );
  });
  protected readonly arrows = computed(() => {
    const boxes = this.boxes();
    const ids = this.group().objectiveIds.filter((id) => boxes.has(id));
    const gap = { column: 40, row: 28 };
    return ids.flatMap((id) =>
      this.needs()
        .get(id)!
        .filter((need) => ids.includes(need))
        .map((need) => ({
          key: `${need} ${id}`,
          path: roundedPath(
            arrowPoints(boxes.get(need)!, boxes.get(id)!, gap, ((ids.indexOf(need) % 3) - 1) * 5),
          ),
        })),
    );
  });

  constructor() {
    const resized = new ResizeObserver(([entry]) => this.width.set(entry.contentRect.width));
    inject(DestroyRef).onDestroy(() => resized.disconnect());
    let watched: HTMLElement | undefined;
    // The arrows follow the cards, whose size depends on the space and on the length of the titles.
    afterRenderEffect({
      read: () => {
        this.cards();
        this.width();
        const grid = this.grid()?.nativeElement;
        if (!grid) return;
        if (grid !== watched) {
          resized.disconnect();
          resized.observe((watched = grid));
        }
        this.boxes.set(
          new Map(
            Array.from(grid.querySelectorAll<HTMLElement>('[data-topic]'), (card) => {
              const id = card.dataset['topic']!;
              const { offsetLeft: left, offsetTop: top } = card;
              return [id, { id, left, top, width: card.offsetWidth, height: card.offsetHeight }];
            }),
          ),
        );
      },
    });
  }

  private topic(id: string) {
    const objectives = this.course().objectives;
    const title = (of: string) => objectives.find((o) => o.id === of)!.title;
    const state = this.states().get(id) ?? 'ahead';
    const minutes = topicMinutes(this.course(), id);
    return {
      id,
      title: title(id),
      state,
      done: met(state),
      word: stopWords[state],
      about: [
        minutes ? minutesText(minutes) : '',
        this.course().crossCheckObjectiveIds?.includes(id) ? 'cross-check' : '',
      ]
        .filter(Boolean)
        .join(', '),
      needs: this.needs().get(id)!.map(title).join(', '),
      group: groupOf(this.groups(), id)!.title,
    };
  }
  private elsewhere(wanted: (id: string) => boolean) {
    const here = this.group();
    return this.groups()
      .filter((g) => g !== here)
      .flatMap((g) => g.objectiveIds)
      .filter(wanted)
      .map((id) => this.topic(id));
  }
}
