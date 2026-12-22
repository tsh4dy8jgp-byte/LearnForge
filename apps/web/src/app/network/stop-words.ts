import type { StopState } from '../api-contracts';

export const stopWords: Record<StopState, string> = {
  done: 'Done',
  testedOut: 'Tested out',
  open: 'Ready to start',
  ahead: 'Further along',
  planned: 'Coming later',
};

/** "A", "A and B", "A, B and C". */
export function list(names: string[]): string {
  return names.length < 2
    ? (names[0] ?? '')
    : `${names.slice(0, -1).join(', ')} and ${names[names.length - 1]}`;
}

export function minutesText(minutes: number): string {
  const hours = Math.floor(minutes / 60);
  const rest = minutes % 60;
  return [hours ? `${hours} h` : '', rest || !hours ? `${rest} min` : ''].filter(Boolean).join(' ');
}

export const plural = (n: number, one: string, many = one + 's') => `${n} ${n === 1 ? one : many}`;
