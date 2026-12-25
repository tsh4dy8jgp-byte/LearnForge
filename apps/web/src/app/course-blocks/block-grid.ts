import {
  afterRenderEffect,
  computed,
  DestroyRef,
  Directive,
  ElementRef,
  inject,
  input,
  signal,
} from '@angular/core';
import { BlockBox, BlockWay, blockWay } from './block-ways';

export interface BlockLine {
  from: string;
  to: string;
  done: boolean;
  optional: boolean;
}

/** Measures the blocks of one grid and works out the lines between them, which follow the size of the blocks. */
@Directive({ selector: '[lfBlockGrid]', exportAs: 'lfBlockGrid' })
export class BlockGrid {
  readonly lines = input.required<BlockLine[]>({ alias: 'lfBlockGrid' });

  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly size = signal('');
  private readonly gap = signal(
    { column: 0, row: 0 },
    { equal: (a, b) => a.column === b.column && a.row === b.row },
  );
  private readonly boxes = signal<ReadonlyMap<string, BlockBox>>(new Map());
  readonly ways = computed<BlockWay[]>(() => {
    const boxes = this.boxes();
    let lane = 0;
    return this.lines().flatMap(({ from, to, done, optional }) => {
      const a = boxes.get(from);
      const b = boxes.get(to);
      if (!a || !b) return [];
      if (b.left < a.left) lane++;
      return [{ key: from + ' ' + to, ...blockWay(a, b, this.gap(), lane), done, optional }];
    });
  });

  constructor() {
    const resized = new ResizeObserver(([entry]) =>
      this.size.set(`${entry.contentRect.width} ${entry.contentRect.height}`),
    );
    resized.observe(this.element);
    inject(DestroyRef).onDestroy(() => resized.disconnect());
    afterRenderEffect({
      read: () => {
        this.lines();
        this.size();
        const list = this.element.querySelector('ol');
        if (!list) return;
        const style = getComputedStyle(list);
        this.gap.set({
          column: parseFloat(style.columnGap) || 0,
          row: parseFloat(style.rowGap) || 0,
        });
        this.boxes.set(
          new Map(
            Array.from(this.element.querySelectorAll<HTMLElement>('[data-block]'), (block) => [
              block.dataset['block']!,
              {
                left: block.offsetLeft,
                top: block.offsetTop,
                width: block.offsetWidth,
                height: block.offsetHeight,
                column: Number(block.dataset['column']),
                row: Number(block.dataset['row']),
              },
            ]),
          ),
        );
      },
    });
  }
}
