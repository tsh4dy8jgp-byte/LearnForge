import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { CourseNetworkView } from './course-network';
import { networkCourse, networkProgress } from './testing/network-course';

async function render(inputs: Record<string, unknown> = {}, routeUrl?: string) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
  });
  const fixture = TestBed.createComponent(CourseNetworkView);
  const all = { course: networkCourse, signedIn: true, progress: networkProgress, ...inputs };
  for (const [name, value] of Object.entries(all)) fixture.componentRef.setInput(name, value);
  fixture.detectChanges();
  TestBed.tick();
  const http = TestBed.inject(HttpTestingController);
  if (routeUrl)
    http.expectOne(routeUrl).flush({
      to: 'meet',
      legs: [{ lineId: 'b', objectiveIds: ['b1', 'meet'] }],
      stops: 2,
      changes: 0,
      minutes: 65,
    });
  await fixture.whenStable();
  fixture.detectChanges();
  http.verify();
  const element = fixture.nativeElement as HTMLElement;
  const text = (selector: string) =>
    element.querySelector(selector)?.textContent?.replace(/\s+/g, ' ').trim();
  return { fixture, element, text };
}

describe('course network', () => {
  it('routes to the nearest unfinished interchange and names every stop', async () => {
    const { element, text } = await render({}, '/api/me/courses/made-up/route?to=meet');
    expect(text('.route-banner')).toBe('To Where they meet: 2 stops, no changes, about 1 h 5 min.');
    const names = Array.from(element.querySelectorAll('.map-stop'), (b) =>
      b.getAttribute('aria-label'),
    );
    expect(names).toEqual([
      'First of A, Line A, done',
      'First of B, Line B, ready to start, on your route',
      'Where they meet, interchange for Line A, Line B and Line C, further along, on your route',
      'Something later, Line C, coming later',
    ]);
    expect(text('.itinerary')).toContain('Take Line B for 2 stops');
  });

  it('shows planned lines without offering them as destinations or lessons', async () => {
    const { element, text } = await render({}, '/api/me/courses/made-up/route?to=meet');
    expect(text('.planned-lines')).toContain('Leaves from Where they meet');
    expect(text('.planned-lines')).toContain('Not written yet.');
    expect(element.querySelector('.planned-lines a')).toBeNull();
    const options = Array.from(element.querySelectorAll('option'), (o) => o.value);
    expect(options).toEqual(['a1', 'b1', 'meet']);
  });

  it('explains planned and finished destinations instead of asking for a route', async () => {
    const planned = await render({ to: 'later' });
    expect(planned.text('.route-banner')).toContain('is coming later. Not written yet.');
    TestBed.resetTestingModule();
    const done = await render({ to: 'a1' });
    expect(done.text('.route-banner')).toContain('You have already reached First of A.');
    expect(done.text('.route-banner button')).toBe('Where they meet');
  });

  it('plans from the start for a signed-out visitor', async () => {
    const { element } = await render(
      { signedIn: false, progress: null },
      '/api/catalog/made-up/route?to=meet',
    );
    expect(element.querySelector('[data-stop="a1"]')?.getAttribute('data-state')).toBe('open');
    expect(element.querySelector('[data-stop="later"]')?.getAttribute('data-state')).toBe(
      'planned',
    );
  });

  it('puts a chosen stop in the address', async () => {
    const { element } = await render({}, '/api/me/courses/made-up/route?to=meet');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    element.querySelector<HTMLButtonElement>('[data-stop="later"]')!.click();
    expect(navigate).toHaveBeenCalledWith(['/courses', 'made-up'], {
      queryParams: { tab: 'map', to: 'later' },
    });
  });
});
