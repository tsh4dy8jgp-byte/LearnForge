import { Session } from '../../authentication/session';
import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { httpResource } from '@angular/common/http';
import { Router, RouterLink } from '@angular/router';
import { Tab, TabContent, TabList, TabPanel, Tabs } from '@angular/aria/tabs';
import { ApiClient } from '../../http/api-client';
import { message } from '../../http/api-error';
import { CourseCatalogDto, CourseProgressDto, EnrollmentStatus } from '../../api-contracts';
import { NextSteps } from '../../learning/next-steps';
import { SiteSettingsStore } from '../../site/site-settings-store';

import { CourseLessons } from './course-lessons';
import { ObjectiveMap } from './objective-map';
import { PracticeSetup } from './practice-setup';
import { blueprintsForMode, PracticeSelection } from './practice-selection';
import { StudyTimeSummary } from './study-time-summary';
import { CourseFlashcards } from '../../flashcards/course-flashcards';
import { Icon } from '../../icons/icon';
import { CourseNetworkView } from '../../network/course-network';
import { BlockChoices } from '../../course-blocks/block-choices';
import { BlockMap } from '../../course-blocks/block-map';
import { BlockProgress } from '../../course-blocks/block-progress';
import { SubjectScreen } from '../../course-blocks/subject-screen';
import { CourseTopics } from '../../topic-tree/course-topics';
import { PackDesign } from '../../pack-design/pack-design';
import { PackLooks } from '../../pack-design/pack-look';
import { ProgressView, supportsView } from '../../pack-design/progress-view';

@Component({
  imports: [
    RouterLink,
    Tabs,
    TabList,
    Tab,
    TabPanel,
    TabContent,
    NextSteps,
    CourseLessons,
    ObjectiveMap,
    PracticeSetup,
    StudyTimeSummary,
    CourseFlashcards,
    CourseNetworkView,
    CourseTopics,
    BlockMap,
    SubjectScreen,
    PackDesign,
    ProgressView,
    Icon,
  ],
  templateUrl: './course-page.html',
})
export class CoursePage {
  protected readonly session = inject(Session);
  private readonly api = inject(ApiClient);
  protected readonly site = inject(SiteSettingsStore);
  private readonly router = inject(Router);
  // Route and query parameters, bound through withComponentInputBinding().
  readonly id = input.required<string>();
  readonly tab = input<string>();
  readonly lesson = input<string>();
  readonly objective = input<string>();
  readonly blueprint = input<string>();
  readonly mode = input<string>();
  readonly to = input<string>();

  protected readonly catalog = httpResource<CourseCatalogDto>(() => `/api/catalog/${this.id()}`);
  protected readonly progress = httpResource<CourseProgressDto>(() =>
    this.session.user() ? `/api/me/courses/${this.id()}` : undefined,
  );
  private readonly looks = inject(PackLooks);
  protected readonly look = computed(() => this.looks.resolve(this.course()?.design));
  protected readonly showTopics = computed(
    () => this.look()?.view === 'tree' && !!this.course()?.design?.tree,
  );
  /** Where the learner stands on the block map; set only when the course opens on one. */
  protected readonly blocks = computed(() => {
    const course = this.course();
    if (!course?.design?.blocks || !course.design.tree || this.look()?.view !== 'blocks')
      return undefined;
    const progress = this.progress.hasValue() ? this.progress.value() : undefined;
    return new BlockProgress(course, progress?.stops, progress?.finishedExams ?? []);
  });
  private readonly choices = inject(BlockChoices);
  protected readonly count = computed(() => this.blocks()?.count(this.choices.showOptional()));
  /** The topic whose subject fills the page instead of the course map. */
  protected readonly subject = computed(() => {
    const to = this.to();
    return to && this.selectedTab() === 'map' && this.course()?.objectives.some((o) => o.id === to)
      ? this.blocks() && to
      : undefined;
  });
  protected readonly shownBlock = signal<{ id: string } | undefined>(undefined);
  // A pack with a network shows it unless its design chooses another view.
  protected readonly showNetwork = computed(() => {
    const view = this.look()?.view ?? 'network';
    return (
      !!this.course()?.network &&
      !this.showTopics() &&
      !this.blocks() &&
      ['network', 'tree', 'blocks'].includes(view)
    );
  });
  /** The network, the topic tree and the block map are ways into the course, so they come before the other tabs. */
  private readonly mapFirst = computed(
    () => this.showNetwork() || this.showTopics() || !!this.blocks(),
  );
  /** The block map shows what comes next, so only reviews are suggested beside it. */
  protected readonly nextSteps = computed(() => {
    const steps = this.progress.hasValue() ? this.progress.value().nextSteps : [];
    return this.blocks()
      ? steps.filter(
          (s) => s.kind === 'review' || (s.kind === 'reviewFlashcards' && s.reason === 'cardsDue'),
        )
      : steps;
  });
  protected readonly progressView = computed(() => {
    const course = this.course();
    const view = this.look()?.view;
    return course && supportsView(course, view) ? view : undefined;
  });
  // A pack whose only questions are cross-checks has nothing to set up here.
  protected readonly hasSessions = computed(() => {
    const course = this.course();
    return (
      !!course?.blueprints.length &&
      (course.capabilities.practice || course.capabilities.assessments)
    );
  });
  protected readonly error = signal('');
  protected readonly busy = signal(false);
  protected readonly tabs = computed(() => {
    const features = this.course()?.capabilities;
    const map = {
      id: 'map',
      title: this.blocks()
        ? 'Course map'
        : this.showTopics()
          ? 'Topics'
          : this.showNetwork()
            ? 'Network'
            : 'Content map',
    };
    return [
      ...(this.mapFirst() ? [map] : []),
      ...(features?.lessons ? [{ id: 'learn', title: 'Lessons' }] : []),
      ...(this.mapFirst() ? [] : [map]),
      ...(features?.flashcards ? [{ id: 'flashcards', title: 'Flashcards' }] : []),
      ...(features && this.hasSessions()
        ? [
            {
              id: 'practice',
              title:
                features.practice && features.assessments
                  ? 'Practice & exams'
                  : features.practice
                    ? 'Practice'
                    : 'Exams',
            },
          ]
        : []),
      { id: 'sources', title: 'References' },
    ];
  });
  // string | undefined matches the ngTabList selectedTab model for two-way binding.
  protected readonly selectedTab = linkedSignal<string | undefined>(() => {
    const requested = this.tab();
    return requested && this.tabs().some((t) => t.id === requested)
      ? requested
      : this.course()?.capabilities.lessons && !this.mapFirst()
        ? 'learn'
        : !this.mapFirst() && this.tabs().some((t) => t.id === 'practice')
          ? 'practice'
          : !this.mapFirst() && this.course()?.capabilities.flashcards
            ? 'flashcards'
            : 'map';
  });
  protected readonly lessonId = linkedSignal(() => this.lesson() ?? '');
  protected readonly course = computed(() =>
    this.catalog.hasValue() ? this.catalog.value() : undefined,
  );
  protected readonly completed = computed(
    () => new Set(this.progress.hasValue() ? this.progress.value().completedLessons : []),
  );
  protected readonly revised = computed(
    () => new Set(this.progress.hasValue() ? this.progress.value().revisedLessons : []),
  );
  /** Minutes of lessons still to do; unknown until the learner has completed one. */
  protected readonly lessonTimeLeft = computed(() => {
    const done = this.completed();
    return done.size
      ? this.course()!
          .lessons.filter((l) => !done.has(l.id))
          .reduce((sum, l) => sum + (l.minutes ?? 0), 0)
      : undefined;
  });
  protected readonly mastery = computed(
    () =>
      new Map(
        (this.progress.hasValue() ? this.progress.value().objectives : []).map(
          (o) => [o.id, o] as const,
        ),
      ),
  );
  // Deep links from next steps preselect the session; the learner can still change every field.
  protected readonly setup = linkedSignal<PracticeSelection>(() => {
    const course = this.course();
    const mode =
      course?.capabilities.assessments &&
      (this.mode() === 'mock' ||
        !course.capabilities.practice ||
        !blueprintsForMode(course, 'learn').length)
        ? 'mock'
        : 'learn';
    const blueprints = course ? blueprintsForMode(course, mode) : [];
    return {
      blueprintId: blueprints.find((b) => b.id === this.blueprint())?.id ?? blueprints[0]?.id ?? '',
      mode,
      focus: this.objective() ? 'objective' : '',
      objectiveId: this.objective() ?? '',
    };
  });
  protected readonly startSession = (selection: PracticeSelection) => this.start(selection);

  protected errorText(e: unknown) {
    return message(e);
  }
  protected goToBlock(id: string) {
    this.selectedTab.set('map');
    this.shownBlock.set({ id });
  }
  protected openLesson(id: string) {
    this.lessonId.set(id);
    this.selectedTab.set('learn');
  }
  protected practise(objectiveId: string) {
    const course = this.course();
    if (!course) return;
    const blueprints = blueprintsForMode(course, 'learn');
    if (!blueprints.length) return;
    this.setup.update((s) => ({
      ...s,
      blueprintId: blueprints.find((b) => b.id === s.blueprintId)?.id ?? blueprints[0].id,
      mode: 'learn',
      focus: 'objective',
      objectiveId,
    }));
    this.selectedTab.set('practice');
  }
  protected complete(lessonId: string) {
    const contentHash = this.course()?.lessonHashes?.[lessonId];
    if (!contentHash) {
      this.error.set('Reload the course before marking this lesson complete.');
      return;
    }
    return this.run(() =>
      this.api.put(`/me/courses/${this.id()}/lessons/${lessonId}`, { contentHash }),
    );
  }
  protected setEnrollment(status: EnrollmentStatus) {
    return this.run(() => this.api.put(`/me/enrollments/${this.id()}`, { status }));
  }
  private async start(s: PracticeSelection) {
    const learn = s.mode === 'learn';
    this.busy.set(true);
    this.error.set('');
    try {
      const attempt = await this.api.post<{ id: string }>('/me/attempts', {
        packId: this.id(),
        blueprintId: s.blueprintId,
        mode: s.mode,
        requestId: crypto.randomUUID(),
        focus: learn && s.focus ? s.focus : null,
        objectiveId: learn && s.focus === 'objective' ? s.objectiveId : null,
      });
      await this.router.navigate(['/attempts', attempt.id]);
    } catch (e) {
      this.error.set(message(e));
    } finally {
      this.busy.set(false);
    }
  }
  private async run(action: () => Promise<unknown>) {
    this.busy.set(true);
    this.error.set('');
    try {
      await action();
      this.progress.reload();
    } catch (e) {
      this.error.set(message(e));
    } finally {
      this.busy.set(false);
    }
  }
}
