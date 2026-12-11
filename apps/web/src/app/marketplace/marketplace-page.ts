import { httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { MarketplaceListing } from '../api-contracts';
import { message } from '../http/api-error';
import { Icon } from '../icons/icon';
import { monogram, priceLabel, stateLabel, statusLabel } from './listing-labels';

type PriceFilter = 'any' | 'free' | 'paid';

@Component({
  imports: [RouterLink, FormsModule, Icon],
  templateUrl: './marketplace-page.html',
  styleUrl: './marketplace-page.scss',
})
export class MarketplacePage {
  protected readonly listings = httpResource<MarketplaceListing[]>(() => '/api/marketplace');
  protected readonly query = signal('');
  protected readonly price = signal<PriceFilter>('any');
  protected readonly includeEarly = signal(true);
  protected readonly prices: ReadonlyArray<{ id: PriceFilter; name: string }> = [
    { id: 'any', name: 'Any price' },
    { id: 'free', name: 'Free' },
    { id: 'paid', name: 'Paid' },
  ];
  protected readonly all = computed(() => (this.listings.hasValue() ? this.listings.value() : []));
  protected readonly filtered = computed(() => {
    const query = this.query().trim().toLowerCase();
    return this.all().filter(
      (l) =>
        (this.price() === 'any' || (this.price() === 'free') === !l.price) &&
        (this.includeEarly() || l.status === 'ga') &&
        (!query ||
          [l.title, l.description, l.publisher, l.category]
            .join(' ')
            .toLowerCase()
            .includes(query)),
    );
  });
  protected readonly message = message;
  protected readonly monogram = monogram;
  protected readonly priceLabel = priceLabel;
  protected readonly stateLabel = stateLabel;
  protected readonly statusLabel = statusLabel;
}
