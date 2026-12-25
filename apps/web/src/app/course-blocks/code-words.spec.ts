import { describe, expect, it } from 'vitest';
import { codeWords } from './code-words';

const words = (code: string) =>
  codeWords(code)
    .filter((p) => p.word)
    .map((p) => p.text);

describe('code words', () => {
  it('finds keywords, but not inside quotes or longer names', () => {
    expect(words('async def ask():\n    return "wait for it"\nformat = 1')).toEqual([
      'async',
      'def',
      'return',
    ]);
  });

  it('knows Dockerfile instructions at the start of a line and loses no text', () => {
    const code = 'FROM python\nCOPY . /app';
    expect(words(code)).toEqual(['FROM', 'COPY']);
    expect(
      codeWords(code)
        .map((p) => p.text)
        .join(''),
    ).toBe(code);
  });
});
