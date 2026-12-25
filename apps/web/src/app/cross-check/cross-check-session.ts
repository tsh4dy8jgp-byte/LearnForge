import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import type { CourseCatalogDto, RunResult } from '../api-contracts';
import { AttemptState } from '../attempts/attempt-state';
import { lineColors } from '../network/network-geometry';
import { list, plural } from '../network/stop-words';
import { PackLooks, showsTopics } from '../pack-design/pack-look';

// One part from each skill, several situations, and a verdict for each skill. The server decides every result.
@Component({
  selector: 'lf-cross-check-session',
  imports: [RouterLink],
  templateUrl: './cross-check-session.html',
})
export class CrossCheckSession {
  protected readonly state = inject(AttemptState);
  private readonly router = inject(Router);
  private readonly looks = inject(PackLooks);
  /** Adds line names and colours once loaded; the session works without it. */
  readonly course = input<CourseCatalogDto>();
  protected readonly plural = plural;

  protected readonly question = computed(() => this.state.attempt()!.questions[0]);
  protected readonly check = computed(() => this.question().crossCheck!);
  protected readonly title = computed(() => {
    const a = this.state.attempt()!;
    return a.objectives.find((o) => o.id === a.focusObjectiveId)?.title ?? 'Cross-check';
  });
  // Keeps the learner's choices when a failed or stale run reloads the attempt.
  protected readonly choices = linkedSignal<string, Record<string, string>>({
    source: () => this.state.attempt()!.id,
    computation: () => ({ ...this.state.attempt()!.answers[this.question().id]?.slots }),
  });
  protected readonly result = signal<RunResult | null>(null);
  private readonly ran = signal<Record<string, string>>({});
  protected readonly topics = computed(() =>
    showsTopics(this.looks.resolve(this.course()?.design)),
  );
  protected readonly parts = computed(() => {
    const course = this.course();
    // Beside a topic tree, parts go by their files, because lines are not shown there.
    const network = this.topics() ? undefined : course?.network;
    const colors = network
      ? lineColors(network, this.looks.resolve(course?.design) ? course?.design?.map : null)
      : undefined;
    const objectives = this.state.attempt()!.objectives;
    const here = this.state.attempt()!.focusObjectiveId ?? '';
    // The line that carries each part's skill into the interchange.
    const lines = this.check().parts.map((part) =>
      network?.lines.find(
        (l) =>
          l.objectiveIds.includes(here) &&
          part.objectiveIds.some((id) => l.objectiveIds.includes(id)),
      ),
    );
    return this.check().parts.map((part, i) => {
      const slot = this.question().slots.find((s) => s.id === part.slotId)!;
      const line = lines[i];
      // Two parts on one line would read "Tools held" and "Tools broke", so they go by their files.
      const shared = lines.filter((l) => l === line).length > 1;
      const chosen = this.choices()[part.slotId] ?? '';
      const option = slot.options.find((o) => o.id === chosen);
      return {
        ...part,
        file: slot.text,
        options: slot.options,
        chosen,
        chosenText: option?.text,
        after: part.afterByOption?.[chosen] ?? part.after,
        skill: line && !shared ? line.title : slot.text,
        label: line ? `${line.title}, ${slot.text}` : slot.text,
        code: line?.code,
        color: line && colors?.get(line.id),
        revisit: part.objectiveIds.map((id) => ({
          id,
          title: objectives.find((o) => o.id === id)?.title ?? id,
        })),
        verdict: this.result()?.parts.find((p) => p.slotId === part.slotId),
      };
    });
  });
  protected readonly complete = computed(() => this.parts().every((p) => p.chosen));
  protected readonly changed = computed(
    () => !!this.result() && this.parts().some((p) => this.ran()[p.slotId] !== p.chosen),
  );
  protected readonly rows = computed(() =>
    this.check().situations.map((s) => ({
      ...s,
      result: this.result()?.situations.find((r) => r.id === s.id),
    })),
  );
  protected readonly verdict = computed(() => {
    const broke = this.parts().filter((p) => p.verdict && !p.verdict.held);
    return broke.length ? `${list(broke.map((p) => p.skill))} let you down` : 'Every part held';
  });
  protected readonly resultWords = { right: 'Right', wrong: 'Wrong', crashed: 'Crashed' };

  protected pick(slotId: string, event: Event) {
    const value = (event.target as HTMLSelectElement).value;
    this.choices.update((c) => ({ ...c, [slotId]: value }));
  }
  protected async run() {
    const choices = { ...this.choices() };
    const result = await this.state.run(this.question().id, choices);
    if (!result) return;
    this.ran.set(choices);
    this.result.set(result);
  }
  protected async leave() {
    const a = this.state.attempt()!;
    if (a.status === 'inProgress' && Object.keys(this.choices()).length) {
      await this.state.save({ selected: [], slots: { ...this.choices() } });
      if (this.state.error()) return;
    }
    await this.router.navigate(['/courses', a.packId, 'stops', a.focusObjectiveId]);
  }
}
