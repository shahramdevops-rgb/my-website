// The model refers to passages like [2] or [1, 3], in Persian also [۲] or [۱، ۳]. Same rule as `ModelReply` in the API.
const citation = /\[\s*(\p{Nd}{1,2}(?:\s*[,،]\s*\p{Nd}{1,2})*)\s*\]/gu;
/** A citation whose end hasn't arrived yet. */
const unfinished = /\s*\[[\p{Nd},،\s]*$/u;

/** The text of an answer in parts: words, and where it refers to passages, their numbers. */
export function splitCitations(text: string): (string | number[])[] {
  return text
    .replace(unfinished, "")
    .split(citation)
    .map((part, index) => (index % 2 === 0 ? part : part.split(/[,،]/).map(toNumber)))
    .filter((part) => part.length > 0);
}

/** Only the words, for a screen reader to say in one go. */
export function withoutCitations(text: string): string {
  return text
    .replace(citation, "")
    .replace(/\s+/g, " ")
    .replace(/\s+(?=[.,،؛;:!?؟])/g, "")
    .trim();
}

/** Number() reads only 0-9. Persian digits lie together in Unicode, from ۰ (U+06F0) on, Arabic ones from ٠ (U+0660). */
function toNumber(digits: string): number {
  return Number(
    digits
      .trim()
      .replace(/[۰-۹]/g, (digit) => String(digit.charCodeAt(0) - 0x06f0))
      .replace(/[٠-٩]/g, (digit) => String(digit.charCodeAt(0) - 0x0660)),
  );
}
