import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import type { CourseCatalogDto, CourseProgressDto, StopState } from '../api-contracts';
import { Session } from '../authentication/session';
import { BlockChoices } from '../course-blocks/block-choices';
import { blockProgress } from '../course-blocks/block-progress';
import { CourseFrame } from '../course-frame/course-frame';
import { ApiClient } from '../http/api-client';
import { message } from '../http/api-error';
import { Icon } from '../icons/icon';
import { LessonContent } from '../learning/lesson-content';
import { PackDesign } from '../pack-design/pack-design';
import { PackLooks, showsTopics } from '../pack-design/pack-look';
import { topicPlace } from '../topic-tree/topic-place';
import { StepStop, StopLine } from '../step-lessons/step-stop';
import { met, stopStates } from './course-progress-map';
import { lineColors } from './network-geometry';
import { list, plural, stopWords } from './stop-words';

type Way = Pick<StopLine, 'id' | 'title' | 'opens' | 'opensId'> & { code?: string; color?: string };

// One stop: its lesson and, at an interchange, which lines have arrived and the cross-check.
@Component({
  imports: [RouterLink, LessonContent, Icon, PackDesign, StepStop],
  templateUrl: './stop-page.html',
})
export class StopPage {
  protected readonly session = inject(Session);
  private readonly api = inject(ApiClient);
  private readonly router = inject(Router);
  private readonly looks = inject(PackLooks);
  readonly id = input.required<string>();
  readonly objectiveId = input.required<string>();
  /** The open part of a stop whose design shows one part at a time. */
  readonly part = input<string>();

  protected readonly catalog = httpResource<CourseCatalogDto>(() => `/api/catalog/${this.id()}`);
  protected readonly progress = httpResource<CourseProgressDto>(() =>
    this.session.user() ? `/api/me/courses/${this.id()}` : undefined,
  );
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly words = stopWords;
  protected readonly plural = plural;
  protected readonly message = message;
  protected readonly course = computed(() =>
    this.catalog.hasValue() ? this.catalog.value() : undefined,
  );
  protected readonly stop = computed(() =>
    this.course()?.objectives.find((o) => o.id === this.objectiveId()),
  );
  protected readonly states = computed(() => {
    const course = this.course();
    return course
      ? stopStates(course, this.progress.hasValue() ? this.progress.value().stops : null)
      : new Map<string, StopState>();
  });
  protected readonly state = computed(() => this.states().get(this.objectiveId()));
  protected readonly steps = computed(
    () => this.looks.resolve(this.course()?.design)?.lessons === 'steps',
  );
  protected readonly lessons = computed(
    () => this.course()?.lessons.filter((l) => l.objectiveIds.includes(this.objectiveId())) ?? [],
  );
  protected readonly completed = computed(
    () => new Set(this.progress.hasValue() ? this.progress.value().completedLessons : []),
  );
  protected readonly hasCrossCheck = computed(
    () => !!this.course()?.crossCheckObjectiveIds?.includes(this.objectiveId()),
  );
  protected readonly lines = computed(() => {
    const course = this.course();
    if (!course?.network) return [];
    const map = this.looks.resolve(course.design) ? course.design?.map : null;
    const colors = lineColors(course.network, map);
    const title = (id: string) => course.objectives.find((o) => o.id === id)!.title;
    const optional = new Set(course.objectives.filter((o) => o.optional).map((o) => o.id));
    return course.network.lines
      .filter((l) => l.objectiveIds.includes(this.objectiveId()))
      .map((line) => {
        const at = line.objectiveIds.indexOf(this.objectiveId());
        const before = line.objectiveIds.slice(0, at);
        const waiting = before.filter((id) => !met(this.states().get(id)) && !optional.has(id));
        const next = line.objectiveIds[at + 1];
        return {
          ...line,
          color: colors.get(line.id)!,
          // The stops since the previous interchange are what this line contributes.
          bring: list(before.slice(-2).map(title)),
          away: waiting.length,
          nextToDo: waiting[0],
          nextToDoTitle: waiting[0] && title(waiting[0]),
          opens: next && title(next),
          opensId: next,
        };
      });
  });
  /** Set when the course opens on a topic tree, where lines are not shown. */
  protected readonly topic = computed(() => {
    const course = this.course();
    return course && showsTopics(this.looks.resolve(course.design))
      ? topicPlace(course, this.states(), this.objectiveId())
      : undefined;
  });
  protected readonly incoming = computed(() =>
    this.topic() ? [] : this.lines().filter((l) => !l.planned && l.bring),
  );
  protected readonly outgoing = computed<Way[]>(
    () => this.topic()?.next ?? this.lines().filter((l) => l.opens),
  );
  protected readonly arrival = computed(() => {
    const topic = this.topic();
    if (topic) return topic.waiting;
    const incoming = this.incoming();
    const late = incoming.filter((l) => l.away);
    if (!late.length) return 'Every line has arrived.';
    const here = incoming.length - late.length;
    return `${here} of ${incoming.length} lines ${here === 1 ? 'has' : 'have'} arrived. ${list(
      late.map((l) => `${l.title} is ${plural(l.away, 'stop')} away`),
    )}.`;
  });
  protected readonly holding = computed<Pick<StopLine, 'nextToDo' | 'nextToDoTitle'> | undefined>(
    () =>
      this.topic()?.begin ??
      this.incoming()
        .filter((l) => l.away)
        .sort((a, b) => a.away - b.away)[0],
  );

  private readonly choices = inject(BlockChoices);
  constructor() {
    inject(CourseFrame).follow(() => {
      const course = this.course();
      if (!course) return this.catalog.error() ? null : undefined;
      const learner = this.progress.hasValue() ? this.progress.value() : undefined;
      const progress = blockProgress(course, this.looks.resolve(course.design), learner);
      // A design whose map does not fit this release has no sections to lead to.
      if (!progress) return null;
      return {
        course,
        section: 'map',
        within: true,
        count: this.session.user() ? progress.count(this.choices.showOptional()) : undefined,
      };
    });
  }

  protected complete(lessonId: string) {
    const contentHash = this.course()?.lessonHashes?.[lessonId];
    return this.run(async () => {
      await this.api.put(`/me/courses/${this.id()}/lessons/${lessonId}`, { contentHash });
      this.progress.reload();
    });
  }
  protected startCrossCheck() {
    return this.run(async () => {
      try {
        const attempt = await this.api.post<{ id: string }>('/me/attempts', {
          packId: this.id(),
          blueprintId: null,
          mode: 'learn',
          focus: 'crossCheck',
          objectiveId: this.objectiveId(),
          requestId: crypto.randomUUID(),
        });
        await this.router.navigate(['/attempts', attempt.id]);
      } catch (e) {
        // An unfinished cross-check for this stop is resumed instead of started again.
        const open = /existing session: ([0-9a-f]{32})/.exec(message(e))?.[1];
        if (!open) throw e;
        await this.router.navigate(['/attempts', open]);
      }
    });
  }
  private async run(action: () => Promise<unknown>) {
    this.busy.set(true);
    this.error.set('');
    try {
      await action();
    } catch (e) {
      this.error.set(message(e));
    } finally {
      this.busy.set(false);
    }
  }
}
