import type { ListingPrice, ListingStatus, MarketplaceListing } from '../api-contracts';

const statusNames: Record<ListingStatus, string> = { ga: 'GA', preview: 'Preview', beta: 'Beta' };

export function statusLabel(status: ListingStatus): string {
  return statusNames[status];
}

/** "Free", or the formatted amount with its billing period, in the browser's locale. */
export function priceLabel(price: ListingPrice | null, locale?: string): string {
  if (!price) return 'Free';
  const amount = new Intl.NumberFormat(locale, {
    style: 'currency',
    currency: price.currency,
    maximumFractionDigits: Number.isInteger(price.amount) ? 0 : 2,
  }).format(price.amount);
  return price.billing === 'monthly' ? `${amount} / month` : amount;
}

/** Up to two initials for the listing tile. */
export function monogram(title: string): string {
  const words = title.split(/\s+/).filter((word) => /\p{L}/u.test(word));
  return (
    words.length > 1 ? words[0][0] + words[1][0] : (words[0] ?? '?').slice(0, 2)
  ).toUpperCase();
}

export function stateLabel(listing: MarketplaceListing): string {
  if (listing.state === 'installed') return 'Installed';
  if (listing.state === 'updateAvailable') return `Update to ${listing.version}`;
  return listing.price ? 'Not for sale yet' : 'Available';
}
