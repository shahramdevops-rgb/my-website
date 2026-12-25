type MarkdownImage = { altText: string; url: string };

/**
 * `text` with the image at `position` (a textarea's cursor), as a paragraph of its own, and the position behind it.
 * Inside a paragraph Markdown would set the picture between the words.
 */
export function insertMarkdownImage(
  text: string,
  position: number,
  { altText, url }: MarkdownImage,
): { text: string; position: number } {
  const before = text.slice(0, position).trimEnd();
  // Empty lines only: the spaces in front of the next text may mean something (code, a nested list).
  const after = text.slice(position).replace(/^\s*\n/, "");
  // One line, and no bracket that Markdown would take for the end of the description.
  const description = altText
    .trim()
    .replace(/\s+/g, " ")
    .replace(/[\\[\]]/g, "\\$&");

  const upToImage = `${before}${before && "\n\n"}![${description}](${url})`;
  return { text: `${upToImage}${after && "\n\n"}${after}`, position: upToImage.length };
}
