import { describe, expect, it } from "vitest";
import { moveFocus } from "./grid-focus";

describe("moveFocus", () => {
  const size = { rows: 8, columns: 12 };

  it.each([
    ["ArrowRight", { row: 3, column: 6 }],
    ["ArrowLeft", { row: 3, column: 4 }],
    ["ArrowDown", { row: 4, column: 5 }],
    ["ArrowUp", { row: 2, column: 5 }],
    ["Home", { row: 3, column: 1 }],
    ["End", { row: 3, column: 12 }],
  ])("%s moves one step or to the end of the row", (key, expected) => {
    expect(moveFocus({ row: 3, column: 5 }, key, size)).toEqual(expected);
  });

  it.each([
    [{ row: 1, column: 1 }, "ArrowLeft"],
    [{ row: 1, column: 1 }, "ArrowUp"],
    [{ row: 8, column: 12 }, "ArrowRight"],
    [{ row: 8, column: 12 }, "ArrowDown"],
  ])("stays inside the grid (%o, %s)", (from, key) => {
    expect(moveFocus(from, key, size)).toEqual(from);
  });

  it("leaves other keys to the browser", () => {
    expect(moveFocus({ row: 1, column: 1 }, "Tab", size)).toBeUndefined();
  });
});
