import { Injectable, signal } from '@angular/core';

/** Choices on a block map that stay while the learner visits topics and comes back. */
@Injectable({ providedIn: 'root' })
export class BlockChoices {
  readonly showOptional = signal(true);
}
