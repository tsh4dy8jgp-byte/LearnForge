export type TextPart = { text: string } | { start: number; items: string[] };

/** Paragraphs, with lines such as "1. Open the portal" gathered into ordered lists. */
export function textParts(text: string): TextPart[] {
  const parts: TextPart[] = [];
  for (const line of text.split('\n').filter((l) => l.trim())) {
    const item = /^(\d+)\. (.+)$/.exec(line);
    const last = parts.at(-1);
    if (!item) parts.push({ text: line });
    else if (last && 'items' in last) last.items.push(item[2]);
    else parts.push({ start: Number(item[1]), items: [item[2]] });
  }
  return parts;
}
