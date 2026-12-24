import { describe, expect, it } from "vitest";
import { showcaseSpan } from "./showcase";

const spans = (total: number) =>
  Array.from({ length: total }, (_, index) => showcaseSpan(index, total));

function span(classes: string[], prefix: string): number {
  const found = classes.find((name) => name.startsWith(prefix));
  return found ? Number(found.slice(prefix.length)) : 1;
}

describe("showcaseSpan", () => {
  it("makes the first card the largest: three of five columns, two rows beside two others", () => {
    expect(spans(3)).toEqual([
      ["md:col-span-2", "lg:col-span-3", "lg:row-span-2"],
      ["lg:col-span-2"],
      ["lg:col-span-2"],
    ]);
  });

  it("gives two cards one row", () => {
    expect(spans(2).map((classes) => span(classes, "lg:col-span-"))).toEqual([3, 2]);
    expect(spans(2).flat()).not.toContain("lg:row-span-2");
  });

  it.each([1, 2, 3, 4, 5, 6, 7, 8, 9])("leaves no hole in the grid with %i cards", (total) => {
    const cells = (prefix: string, rows: string) =>
      spans(total).reduce(
        (sum, classes) => sum + span(classes, prefix) * (classes.includes(rows) ? 2 : 1),
        0,
      );

    expect(cells("lg:col-span-", "lg:row-span-2") % 5).toBe(0);
    expect(cells("md:col-span-", "md:row-span-2") % 2).toBe(0);
  });
});
