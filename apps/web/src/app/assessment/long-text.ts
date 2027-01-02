/** Above this length a prompt or a case is a text to read and no longer a heading. */
export const LONG_TEXT = 400;

export function isLongText(text: string): boolean {
  return text.length > LONG_TEXT;
}
