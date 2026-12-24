import type { Lesson, Objective } from '../api-contracts';

/** "Guardrails: guide" is only "Guide" on its own stop. */
export function partTitle(stop: Objective, lesson: Lesson): string {
  const prefix = stop.title + ': ';
  if (!lesson.title.startsWith(prefix)) return lesson.title;
  const rest = lesson.title.slice(prefix.length);
  return rest.charAt(0).toUpperCase() + rest.slice(1);
}

/** "about 3 hours", "about 20 minutes". */
export function aboutTime(minutes?: number | null): string {
  if (!minutes) return '';
  if (minutes < 60) return `about ${minutes} minutes`;
  const hours = Math.round(minutes / 30) / 2;
  return hours === 1 ? 'about 1 hour' : `about ${hours} hours`;
}
