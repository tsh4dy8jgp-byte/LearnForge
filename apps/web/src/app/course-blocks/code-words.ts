export interface CodePart {
  text: string;
  word: boolean;
}

// Python keywords, and Dockerfile instructions at the start of a line.
const words =
  /\b(?:async|await|def|class|return|yield|for|in|if|elif|else|raise|assert|with|import|from|not|and|or|lambda|try|except)\b|^(?:FROM|COPY|CMD|RUN|WORKDIR|ENV|EXPOSE)\b/gm;

/** Splits a short piece of code so that its keywords can stand out. Words inside quotes stay plain. */
export function codeWords(code: string): CodePart[] {
  const parts: CodePart[] = [];
  let at = 0;
  const quoted = [...code.matchAll(/"[^"\n]*"/g)].map((m) => [m.index, m.index + m[0].length]);
  for (const match of code.matchAll(words)) {
    if (quoted.some(([from, to]) => match.index > from && match.index < to)) continue;
    if (match.index > at) parts.push({ text: code.slice(at, match.index), word: false });
    parts.push({ text: match[0], word: true });
    at = match.index + match[0].length;
  }
  if (at < code.length) parts.push({ text: code.slice(at), word: false });
  return parts;
}
