import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import type { StudyTime } from '../../api-contracts';
import { StudyTimeSummary, roughTime } from './study-time-summary';

async function text(time: StudyTime, left?: number) {
  const fixture = TestBed.createComponent(StudyTimeSummary);
  fixture.componentRef.setInput('time', time);
  fixture.componentRef.setInput('left', left);
  await fixture.whenStable();
  return (fixture.nativeElement as HTMLElement).textContent!.replace(/\s+/g, ' ').trim();
}

describe('StudyTimeSummary', () => {
  it('rounds to whole hours, and keeps minutes below one hour', () => {
    expect([40, 60, 89, 90, 17_207].map(roughTime)).toEqual([
      '40 minutes',
      '1 hour',
      '1 hour',
      '2 hours',
      '287 hours',
    ]);
  });

  it('shows the total and what it is made of', async () => {
    const shown = await text({
      total: 900,
      lessons: 120,
      labs: 480,
      exercises: 180,
      crossChecks: 60,
      practice: 60,
    });
    expect(shown).toContain('About 15 hours for the whole course');
    expect(shown).toContain(
      '2 hours of reading, 8 hours of labs, 3 hours of exercises, 1 hour of cross-checks and 1 hour of answering each practice question once.',
    );
    expect(shown).not.toContain('left');
  });

  it('leaves out empty parts and shows what is left', async () => {
    const shown = await text(
      { total: 300, lessons: 300, labs: 0, exercises: 0, crossChecks: 0, practice: 0 },
      120,
    );
    expect(shown).toContain('5 hours of lessons. These are estimates.');
    expect(shown).toContain('You have about 2 hours of lessons left.');
  });
});
