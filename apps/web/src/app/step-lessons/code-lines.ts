export interface CodeLine {
  text: string;
  /** Leading spaces, so that a wrapped line continues to the right of its own start. */
  indent: number;
}

export const codeLines = (source: string): CodeLine[] =>
  source.split('\n').map((text) => ({ text, indent: text.length - text.trimStart().length }));

/** Everything after a line "# Result" is what the program prints. */
export function splitOutput(source: string): { code: string; output: string | null } {
  const [code, output] = source.split(/\n+# Result\n/, 2);
  return { code, output: output ?? null };
}
