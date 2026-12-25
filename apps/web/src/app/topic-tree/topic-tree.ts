import { NgTemplateOutlet } from '@angular/common';
import {
  Component,
  computed,
  ElementRef,
  input,
  linkedSignal,
  output,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import type { StopState } from '../api-contracts';
import { doneCount, TopicEntry } from './topic-groups';

// The course as an outline: branches open and close, and a group shows its topics beside the tree.
@Component({
  selector: 'lf-topic-tree',
  imports: [NgTemplateOutlet, RouterLink],
  templateUrl: './topic-tree.html',
})
export class TopicTree {
  readonly courseId = input.required<string>();
  readonly entries = input.required<TopicEntry[]>();
  readonly states = input.required<ReadonlyMap<string, StopState>>();
  /** The key of the group on the page, or of the branch whose groups are on it together. */
  readonly selected = input<string>();
  /** Whether every entry shows how much of it is done, not only the chosen group. */
  readonly counted = input(false);
  readonly chosen = output();

  private readonly tree = viewChild.required<ElementRef<HTMLElement>>('tree');
  // The way to the chosen group is open; branches the learner opened stay open.
  private readonly expanded = linkedSignal<string | undefined, ReadonlySet<string>>({
    source: this.selected,
    computation: (key, previous) => {
      const parts = key?.split('.') ?? [];
      const way = parts.map((_, i) => parts.slice(0, i + 1).join('.'));
      return new Set([...(previous?.value ?? []), ...way]);
    },
  });
  protected readonly counts = computed(() => {
    const counts = new Map<string, { done: number; total: number }>();
    const visit = (e: TopicEntry) => {
      counts.set(e.key, {
        done: doneCount(e.objectiveIds, this.states()),
        total: e.objectiveIds.length,
      });
      e.topics.forEach(visit);
    };
    this.entries().forEach(visit);
    return counts;
  });

  protected isOpen(entry: TopicEntry) {
    return this.expanded().has(entry.key);
  }
  protected toggle(entry: TopicEntry) {
    this.expanded.update((open) => {
      const next = new Set(open);
      if (!next.delete(entry.key)) next.add(entry.key);
      return next;
    });
  }
  /** Whether the entry is on the page or is one of the branches above it. */
  protected onWay(entry: TopicEntry) {
    const key = this.selected();
    return this.current(entry) || !!key?.startsWith(entry.key + '.');
  }
  protected current(entry: TopicEntry) {
    const key = this.selected();
    return !!key && (key === entry.key || entry.key.startsWith(key + '.'));
  }
  /** Whether the line past this entry leads to the chosen group further down. */
  protected passes(entry: TopicEntry, siblings: TopicEntry[]) {
    return siblings.slice(siblings.indexOf(entry) + 1).some((e) => this.onWay(e));
  }
  /** Arrow keys move through the visible entries, and left and right close and open a branch. */
  protected move(event: KeyboardEvent) {
    const items = Array.from(
      this.tree().nativeElement.querySelectorAll<HTMLElement>('.topic-name'),
    );
    const at = items.indexOf(event.target as HTMLElement);
    if (at < 0) return;
    const open = items[at].getAttribute('aria-expanded');
    if (
      (event.key === 'ArrowRight' && open === 'false') ||
      (event.key === 'ArrowLeft' && open === 'true')
    ) {
      items[at].click();
      event.preventDefault();
      return;
    }
    const branch = items[at].closest('ul')?.closest('li');
    const target = {
      ArrowDown: items[at + 1],
      ArrowUp: items[at - 1],
      ArrowLeft: branch?.querySelector<HTMLElement>('.topic-name'),
      Home: items[0],
      End: items[items.length - 1],
    }[event.key];
    if (!target) return;
    target.focus();
    event.preventDefault();
  }
}
