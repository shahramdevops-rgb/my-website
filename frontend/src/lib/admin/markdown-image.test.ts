import { describe, expect, it } from "vitest";
import { insertMarkdownImage } from "./markdown-image";

const image = { altText: "The desk", url: "/media/2026/12/a.webp" };
const markdown = "![The desk](/media/2026/12/a.webp)";

describe("insertMarkdownImage", () => {
  it.each([
    ["an empty text", "", 0, markdown],
    ["the end of a text", "Before", 6, `Before\n\n${markdown}`],
    ["the start of a text", "After", 0, `${markdown}\n\nAfter`],
    ["the middle of a line", "BeforeAfter", 6, `Before\n\n${markdown}\n\nAfter`],
    [
      "an empty line between two paragraphs",
      "Before\n\nAfter",
      7,
      `Before\n\n${markdown}\n\nAfter`,
    ],
    ["before an indented block", "\n\n    code", 0, `${markdown}\n\n    code`],
    ["a line of its own", "Before\n\n\n\nAfter", 8, `Before\n\n${markdown}\n\nAfter`],
  ])("puts it into a paragraph of its own: %s", (_, text, position, expected) => {
    expect(insertMarkdownImage(text, position, image).text).toBe(expected);
  });

  it("says where to go on writing: right behind the image", () => {
    const { text, position } = insertMarkdownImage("Before\n\nAfter", 7, image);

    expect(text.slice(0, position)).toBe(`Before\n\n${markdown}`);
  });

  it("escapes what would end the description early", () => {
    const { text } = insertMarkdownImage("", 0, { ...image, altText: " Seats [A1]\n and \\ " });

    expect(text).toBe(String.raw`![Seats \[A1\] and \\](/media/2026/12/a.webp)`);
  });
});
