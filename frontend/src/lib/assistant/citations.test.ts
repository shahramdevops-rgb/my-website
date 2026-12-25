import { describe, expect, it } from "vitest";
import { splitCitations, withoutCitations } from "./citations";

describe("splitCitations", () => {
  it.each([
    ["Studied in Mashhad [2].", ["Studied in Mashhad ", [2], "."]],
    ["Both [1, 3] and [12]", ["Both ", [1, 3], " and ", [12]]],
    ["برق خوانده است [۲]، [۱، ۳].", ["برق خوانده است ", [2], "، ", [1, 3], "."]],
    ["An array[i] and [a note]", ["An array[i] and [a note]"]],
    ["", []],
  ])("%s", (text, parts) => {
    expect(splitCitations(text)).toEqual(parts);
  });

  it.each(["Studied [", "Studied [1", "Studied [1,", "Studied [1, "])(
    "keeps an unfinished citation back: %s",
    (text) => {
      expect(splitCitations(text)).toEqual(["Studied"]);
    },
  );
});

describe("withoutCitations", () => {
  it("leaves only the words", () => {
    expect(withoutCitations("Studied in Mashhad [2].\nBuilds [1, 3] systems [4].")).toBe(
      "Studied in Mashhad. Builds systems.",
    );
    expect(withoutCitations("برق خوانده است [۲]، و نرم‌افزار [۱].")).toBe(
      "برق خوانده است، و نرم‌افزار.",
    );
  });
});
