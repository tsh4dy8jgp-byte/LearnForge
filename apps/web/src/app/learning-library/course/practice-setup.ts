import { Component, computed, input, model } from '@angular/core';
import { RouterLink } from '@angular/router';
import { form, FormField, required, submit } from '@angular/forms/signals';
import { CourseCatalogDto } from '../../api-contracts';
import { blueprintsForMode, PracticeSelection } from './practice-selection';
import { Icon } from '../../icons/icon';

@Component({
  selector: 'lf-practice-setup',
  imports: [RouterLink, FormField, Icon],
  templateUrl: './practice-setup.html',
})
export class PracticeSetup {
  readonly course = input.required<CourseCatalogDto>();
  readonly setup = model.required<PracticeSelection>();
  readonly signedIn = input.required<boolean>();
  readonly busy = input(false);
  // Await the page mutation so Signal Forms keeps the submission in flight.
  readonly startSession = input.required<(selection: PracticeSelection) => Promise<void>>();
  protected readonly canLearn = computed(
    () =>
      this.course().capabilities.practice && blueprintsForMode(this.course(), 'learn').length > 0,
  );
  protected readonly blueprints = computed(() =>
    blueprintsForMode(this.course(), this.setup().mode),
  );
  protected readonly setupForm = form(this.setup, (path) => {
    required(path.blueprintId);
    required(path.objectiveId, {
      when: ({ valueOf }) => valueOf(path.mode) === 'learn' && valueOf(path.focus) === 'objective',
    });
  });
  protected setMode(mode: string) {
    const blueprints = blueprintsForMode(this.course(), mode);
    this.setup.update((current) => ({
      ...current,
      mode,
      blueprintId:
        blueprints.find((b) => b.id === current.blueprintId)?.id ?? blueprints[0]?.id ?? '',
    }));
  }
  protected async beginSession(event: Event) {
    event.preventDefault();
    if (!this.blueprints().some((b) => b.id === this.setup().blueprintId)) return;
    await submit(this.setupForm, async () => {
      await this.startSession()(this.setup());
      return undefined;
    });
  }
}
