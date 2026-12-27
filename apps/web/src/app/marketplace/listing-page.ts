import { httpResource } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { MarketplaceListing } from '../api-contracts';
import { Session } from '../authentication/session';
import { ApiClient } from '../http/api-client';
import { message } from '../http/api-error';
import { Icon } from '../icons/icon';
import { monogram, priceLabel, statusLabel } from './listing-labels';
import { PackCover } from '../pack-design/pack-cover';

@Component({
  imports: [RouterLink, Icon, PackCover],
  templateUrl: './listing-page.html',
  styleUrl: './listing-page.scss',
})
export class ListingPage {
  private readonly api = inject(ApiClient);
  protected readonly session = inject(Session);
  // Route parameter, bound through withComponentInputBinding().
  readonly id = input.required<string>();
  protected readonly listing = httpResource<MarketplaceListing>(
    () => `/api/marketplace/${encodeURIComponent(this.id())}`,
  );
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly announcement = signal('');
  protected readonly stars = [1, 2, 3, 4, 5] as const;
  protected readonly message = message;
  protected readonly monogram = monogram;
  protected readonly priceLabel = priceLabel;
  protected readonly statusLabel = statusLabel;

  protected install() {
    return this.mutate(
      () =>
        this.api.post<MarketplaceListing>(`/marketplace/${encodeURIComponent(this.id())}/install`),
      (l) => `${l.title} ${l.version} is installed for everyone on this site.`,
    );
  }

  protected rate(stars: number) {
    return this.mutate(
      () =>
        this.api.put<MarketplaceListing>(`/marketplace/${encodeURIComponent(this.id())}/rating`, {
          stars,
        }),
      () => `You rated this pack ${stars} out of 5.`,
    );
  }

  private async mutate(
    call: () => Promise<MarketplaceListing>,
    done: (l: MarketplaceListing) => string,
  ) {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    try {
      const updated = await call();
      this.listing.set(updated);
      this.announcement.set(done(updated));
    } catch (e) {
      this.error.set(message(e));
    } finally {
      this.busy.set(false);
    }
  }
}
