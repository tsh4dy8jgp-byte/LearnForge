import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it } from 'vitest';
import type { MarketplaceListing } from '../api-contracts';
import { Session } from '../authentication/session';
import { ListingPage } from './listing-page';
import { monogram, priceLabel } from './listing-labels';
import { MarketplacePage } from './marketplace-page';

function listing(overrides: Partial<MarketplaceListing>): MarketplaceListing {
  return {
    packId: 'study-habits',
    title: 'Study habits that last',
    description: 'Plan short sessions.',
    version: '0.9.0',
    publisher: 'Example publisher',
    category: 'Study skills',
    status: 'preview',
    price: null,
    license: 'CC0-1.0',
    lessonCount: 2,
    questionCount: 4,
    objectiveCount: 2,
    profile: 'hybrid',
    capabilities: { lessons: true, practice: true, assessments: false },
    objectives: ['Space practice over time'],
    state: 'available',
    installedVersion: null,
    rating: { average: 0, count: 0 },
    myRating: null,
    ...overrides,
  };
}

const listings = [
  listing({}),
  listing({
    packId: 'web',
    title: 'Web foundations',
    status: 'ga',
    price: { amount: 9, currency: 'USD', billing: 'oneTime' },
    rating: { average: 4.5, count: 2 },
  }),
];

async function list() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
  });
  const fixture = TestBed.createComponent(MarketplacePage);
  fixture.detectChanges();
  TestBed.tick();
  TestBed.inject(HttpTestingController).expectOne('/api/marketplace').flush(listings);
  await fixture.whenStable();
  return fixture;
}

describe('MarketplacePage', () => {
  it('lists packs with price, status and rating, then filters them', async () => {
    const fixture = await list();
    const page = fixture.nativeElement as HTMLElement;
    const titles = () =>
      [...page.querySelectorAll('.listing-card h2')].map((h) => h.textContent?.trim());
    expect(titles()).toEqual(['Study habits that last', 'Web foundations']);
    expect(page.textContent).toContain('Preview');
    expect(page.textContent).toContain('$9');
    expect(page.textContent).toContain('4.5');
    expect(page.textContent).toContain('No ratings yet');

    page.querySelector<HTMLInputElement>('input[value="free"]')!.click();
    await fixture.whenStable();
    expect(titles()).toEqual(['Study habits that last']);

    page.querySelector<HTMLInputElement>('input[value="any"]')!.click();
    page.querySelector<HTMLInputElement>('.market-toggle input')!.click();
    await fixture.whenStable();
    expect(titles()).toEqual(['Web foundations']);
  });
});

describe('ListingPage', () => {
  async function detail(data: MarketplaceListing, publisher: boolean) {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    TestBed.inject(Session).user.set({
      id: 'u',
      email: 'u@example.test',
      displayName: 'U',
      publisher,
    } as never);
    const fixture = TestBed.createComponent(ListingPage);
    fixture.componentRef.setInput('id', data.packId);
    fixture.detectChanges();
    TestBed.tick();
    TestBed.inject(HttpTestingController).expectOne(`/api/marketplace/${data.packId}`).flush(data);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('offers publishers an install and explains preview releases', async () => {
    const page = await detail(listing({}), true);
    expect(page.textContent).toContain('Preview release.');
    expect(page.querySelector('button')?.textContent).toContain('Install for everyone');
    expect(page.textContent).toContain('Ratings open once the pack is installed here.');
  });

  it('never offers an install for a paid listing, and lets learners rate installed packs', async () => {
    const paid = await detail(listings[1], true);
    expect(paid.querySelector('button')).toBeNull();
    expect(paid.textContent).toContain("Purchasing isn't available yet");
    TestBed.resetTestingModule();
    const installed = await detail(
      listing({ state: 'installed', installedVersion: '0.9.0', myRating: 4 }),
      false,
    );
    const stars = installed.querySelectorAll<HTMLInputElement>('.star-rating input');
    expect(stars.length).toBe(5);
    expect(stars[3].checked).toBe(true);
    expect(installed.querySelector('a.button')?.textContent).toContain('Open in library');
  });
});

describe('listing labels', () => {
  it('formats prices and monograms', () => {
    expect(priceLabel(null)).toBe('Free');
    expect(priceLabel({ amount: 12.5, currency: 'EUR', billing: 'monthly' }, 'en')).toBe(
      '€12.50 / month',
    );
    expect(monogram('Study habits that last')).toBe('SH');
    expect(monogram('SQL')).toBe('SQ');
  });
});
