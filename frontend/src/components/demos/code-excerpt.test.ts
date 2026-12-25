import { readFileSync } from "node:fs";
import { join } from "node:path";
import { describe, expect, it } from "vitest";
import { codeExcerpts as cinema } from "./cinema/code-excerpt";
import { codeExcerpts as gym } from "./gym/code-excerpt";

/** Without indentation: the excerpt starts at the left edge, the method in the file doesn't. */
function lines(text: string): string {
  return text
    .split(/\r?\n/)
    .map((line) => line.trim())
    .join("\n");
}

describe("the code excerpts", () => {
  // Vitest runs from frontend/; the back-end is next to it in the repository.
  it.each([...cinema, ...gym])("$file still contains the code the demo shows", ({ file, code }) => {
    const source = readFileSync(join(process.cwd(), "..", file), "utf8");

    expect(lines(source)).toContain(lines(code));
  });
});
