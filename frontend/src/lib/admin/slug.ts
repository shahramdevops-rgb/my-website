/** The API's limit (`Slug.MaxLength` in the domain). */
export const slugMaxLength = 80;

// Names whose symbols carry the meaning: dropping them would leave "c" and "net".
const spelledOut: [RegExp, string][] = [
  [/\bc#/gi, "csharp"],
  [/(^|\s)\.net\b/gi, "$1dotnet"],
  [/&/g, " and "],
];

/**
 * A slug suggestion from a title: `Gym system — Pasargad Plus` → `gym-system-pasargad-plus`. The API accepts only
 * Latin letters, digits and single hyphens, so a Persian title suggests nothing (or just its Latin words): the
 * admin writes the slug, no automatic transliteration guesses it.
 */
export function suggestSlug(title: string): string {
  const latin = spelledOut
    .reduce((text, [pattern, replacement]) => text.replace(pattern, replacement), title)
    // é → e + accent mark; the mark is dropped, the letter stays.
    .normalize("NFKD")
    .replace(/\p{M}/gu, "")
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-|-$/g, "");

  if (latin.length <= slugMaxLength) return latin;
  // Too long: end at the last whole word that fits.
  const cut = latin.slice(0, slugMaxLength + 1);
  return cut.includes("-") ? cut.slice(0, cut.lastIndexOf("-")) : cut.slice(0, slugMaxLength);
}
