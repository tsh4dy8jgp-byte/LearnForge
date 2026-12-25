import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import type { CourseCatalogDto, DesignBlock, DesignStage } from '../api-contracts';
import { list } from '../network/stop-words';
import { roughTime } from '../learning-library/course/study-time-summary';
import { groupOf, screenEntries, topicEntries, topicMinutes } from '../topic-tree/topic-groups';
import { BlockChoices } from './block-choices';
import { BlockGrid, BlockLine } from './block-grid';
import { BlockPicture } from './block-picture';
import { BlockProgress } from './block-progress';

const key = (block: DesignBlock) => (block.objectiveId ?? block.blueprintId)!;

// The whole course as blocks on coloured parts. Lines and "best after" only advise: every block opens at any time.
@Component({
  selector: 'lf-block-map',
  imports: [RouterLink, BlockGrid, BlockPicture],
  templateUrl: './block-map.html',
})
export class BlockMap {
  readonly course = input.required<CourseCatalogDto>();
  readonly progress = input.required<BlockProgress>();
  /** A block to open and scroll to. A new object asks again for the same block. */
  readonly show = input<{ id: string }>();

  protected readonly choices = inject(BlockChoices);
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  protected readonly open = linkedSignal(() => this.show()?.id);
  private readonly screens = computed(() =>
    screenEntries(topicEntries(this.course().design?.tree ?? [])),
  );
  private readonly optional = computed(
    () => new Set([...this.progress().blocks.values()].filter((b) => b.optional).map((b) => b.id)),
  );
  protected readonly stages = computed(() =>
    (this.course().design?.blocks ?? []).map((stage) => {
      const blocks = stage.blocks.filter(
        (b) => this.choices.showOptional() || !this.optional().has(key(b)),
      );
      return {
        ...stage,
        lines: this.lines(stage, blocks),
        items: blocks.map((block, i) => this.item(stage, block, i)),
      };
    }),
  );

  constructor() {
    const injector = inject(Injector);
    effect(() => {
      const id = this.show()?.id;
      if (id) afterNextRender({ read: () => this.focus(id, true) }, { injector });
    });
  }

  protected toggleOptional() {
    this.choices.showOptional.update((shown) => !shown);
    this.open.set(undefined);
  }
  protected goTo(part: string) {
    const title = this.element.querySelector<HTMLElement>(`#title-${part}`);
    title?.closest('section')?.scrollIntoView({ block: 'start' });
    title?.focus({ preventScroll: true });
  }
  protected toggle(id: string) {
    this.open.update((open) => (open === id ? undefined : id));
  }
  protected close(id: string) {
    this.open.set(undefined);
    this.focus(id);
  }
  /** Closes the details when the learner goes on to something else on the page. */
  protected leave(event: FocusEvent, id: string) {
    const to = event.relatedTarget as Node | null;
    if (to && !(event.currentTarget as HTMLElement).contains(to) && this.open() === id)
      this.open.set(undefined);
  }

  private focus(id: string, scroll = false) {
    const block = this.element.querySelector<HTMLElement>(`#block-${id}`);
    if (scroll) block?.scrollIntoView({ block: 'center' });
    block?.focus({ preventScroll: true });
  }

  private lines(stage: DesignStage, shown: DesignBlock[]): BlockLine[] {
    const here = new Map(stage.blocks.map((b) => [key(b), b]));
    const ids = new Set(shown.map(key));
    const from = (block: DesignBlock): string[] =>
      (block.lines ?? block.after ?? this.progress().needs.get(key(block)) ?? []).flatMap((id) =>
        ids.has(id) ? [id] : here.has(id) ? from(here.get(id)!) : [],
      );
    return shown.slice(stage.inOneRow ?? 0).flatMap((block) =>
      [...new Set(from(block))].map((id) => ({
        from: id,
        to: key(block),
        done: this.progress().blocks.get(id)!.state === 'done',
        optional: this.optional().has(id) || this.optional().has(key(block)),
      })),
    );
  }

  private item(stage: DesignStage, block: DesignBlock, index: number) {
    const info = this.progress().blocks.get(key(block))!;
    const joined = stage.inOneRow ?? 0;
    const width = block.width || 1;
    const minutes = topicMinutes(this.course(), info.id);
    const screen = groupOf(this.screens(), block.objectiveId ?? undefined);
    return {
      ...info,
      column: block.column,
      row: block.row,
      width,
      large: width > 1,
      project: width > 1 && !info.exam,
      joined: index < joined,
      first: index === 0 && joined > 0,
      last: index === joined - 1,
      time: info.state === 'done' || !minutes ? info.meta : `About ${roughTime(minutes)}.`,
      crossCheck: !!this.course().crossCheckObjectiveIds?.includes(info.id),
      advice: info.first.length
        ? `Best after: ${list(info.first)}.`
        : 'You have done everything before it.',
      screen: screen?.screen?.title,
    };
  }
}
