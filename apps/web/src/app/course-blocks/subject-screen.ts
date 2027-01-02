import { Component, computed, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { CourseCatalogDto, DesignCard } from '../api-contracts';
import { roughTime } from '../learning-library/course/study-time-summary';
import { groupOf, screenEntries, topicEntries, topicMinutes } from '../topic-tree/topic-groups';
import { TopicTree } from '../topic-tree/topic-tree';
import { BlockGrid, BlockLine } from './block-grid';
import { BlockPicture } from './block-picture';
import { BlockProgress, examLink } from './block-progress';
import { codeWords } from './code-words';
import { OpeningPicture } from './opening-picture';

const key = (card: DesignCard) =>
  card.objectiveId ??
  (card.crossCheckId ? 'check:' + card.crossCheckId : 'exam:' + card.blueprintId);

// One subject of a course that opens on a block map: the outline on the left, and its topics as large cards.
@Component({
  selector: 'lf-subject-screen',
  imports: [RouterLink, TopicTree, BlockGrid, BlockPicture, OpeningPicture],
  templateUrl: './subject-screen.html',
})
export class SubjectScreen {
  readonly course = input.required<CourseCatalogDto>();
  readonly progress = input.required<BlockProgress>();
  /** A topic of the subject. */
  readonly to = input.required<string>();

  protected readonly treeOpen = signal(false);
  protected readonly entries = computed(() => topicEntries(this.course().design?.tree ?? []));
  protected readonly entry = computed(() => groupOf(screenEntries(this.entries()), this.to())!);
  protected readonly screen = computed(() => this.entry().screen!);
  private readonly topics = computed(() =>
    this.screen()
      .cards.filter((c) => c.objectiveId)
      .map((c) => c.objectiveId!),
  );
  protected readonly summary = computed(() => {
    const done = this.topics().filter((id) => this.info(id).state === 'done').length;
    const minutes = this.topics().map((id) => topicMinutes(this.course(), id));
    const time = minutes.every((m) => m)
      ? `, about ${roughTime(minutes.reduce((a, b) => a! + b!, 0)!)}`
      : '';
    return `${done} of ${this.topics().length} done${time}`;
  });
  protected readonly cards = computed(() => {
    const { cards, joined } = this.screen();
    return cards.map((card, i) => ({
      ...this.card(card),
      key: key(card),
      column: card.column,
      row: card.row,
      width: card.width || 1,
      code: card.code ? codeWords(card.code) : undefined,
      joined: !!joined,
      first: !!joined && card.column === 0,
      last: !!joined && cards[i + 1]?.row !== card.row,
    }));
  });
  protected readonly lines = computed<BlockLine[]>(() => {
    const cards = this.cards();
    const line = (from: string, to: (typeof cards)[number]): BlockLine => ({
      from,
      to: to.key,
      done: this.info(from).state === 'done',
      optional: this.info(from).optional || to.optional,
    });
    return cards.flatMap((card) => {
      // Joined cards of a row need no line between them.
      const before = (id: string) => {
        const other = cards.find((c) => c.key === id);
        return other && !(card.joined && other.row === card.row);
      };
      const from = card.key.startsWith('check:')
        ? [card.key.slice(6)]
        : card.key.startsWith('exam:')
          ? []
          : (this.progress().needs.get(card.key) ?? []);
      return from.filter(before).map((id) => line(id, card));
    });
  });
  /** Topics of other subjects that this one builds on, and those that build on it. */
  protected readonly around = computed(() => {
    const here = new Set(this.topics());
    const needs = this.progress().needs;
    const needed = new Set([...here].flatMap((id) => needs.get(id) ?? []));
    const others = [...this.progress().blocks.values()].filter((b) => !b.exam && !here.has(b.id));
    const link = (b: (typeof others)[number]) => ({
      ...b,
      where: this.progress().parts.get(b.id) + (b.state === 'done' ? ', done' : ''),
    });
    return [
      { title: 'Best before this', topics: others.filter((b) => needed.has(b.id)).map(link) },
      {
        title: 'These build on it',
        topics: others.filter((b) => needs.get(b.id)?.some((id) => here.has(id))).map(link),
      },
    ].filter((side) => side.topics.length);
  });

  private info(id: string) {
    return this.progress().blocks.get(id)!;
  }
  private card(card: DesignCard) {
    if (card.objectiveId) {
      const info = this.info(card.objectiveId);
      return { ...info, title: card.title ?? info.title, about: card.summary ?? info.about };
    }
    const exam = this.course().blueprints.find((b) => b.id === card.blueprintId);
    const check = card.crossCheckId ? this.info(card.crossCheckId) : undefined;
    const finished = exam ? this.progress().blocks.get(exam.id)?.state === 'done' : false;
    return {
      exam: true,
      optional: false,
      state: 'ready' as const,
      title: card.title ?? exam?.title ?? `Cross-check: ${check?.title}`,
      about: card.summary ?? '',
      meta: exam ? `Exam, ${exam.minutes} min${finished ? ', done' : ''}` : 'Cross-check',
      link: exam ? examLink(this.course().id, exam.id) : check!.link,
      picture: undefined,
    };
  }
}
