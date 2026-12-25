import { type KeyboardEvent, useState } from "react";

/** A cell of a demo's grid, counted from 1. */
export type GridCell = { row: number; column: number };
export type GridSize = { rows: number; columns: number };

/**
 * Where a key moves the focus in a grid: one cell at a time, Home/End to the ends of a row. The demos draw their grids
 * the same way round in both languages (a hall is a place, not a text), so "right" is always the next number.
 * Undefined for any other key.
 */
export function moveFocus(from: GridCell, key: string, size: GridSize): GridCell | undefined {
  const clamp = (value: number, max: number) => Math.min(Math.max(value, 1), max);
  switch (key) {
    case "ArrowRight":
      return { ...from, column: clamp(from.column + 1, size.columns) };
    case "ArrowLeft":
      return { ...from, column: clamp(from.column - 1, size.columns) };
    case "ArrowDown":
      return { ...from, row: clamp(from.row + 1, size.rows) };
    case "ArrowUp":
      return { ...from, row: clamp(from.row - 1, size.rows) };
    case "Home":
      return { ...from, column: 1 };
    case "End":
      return { ...from, column: size.columns };
    default:
      return undefined;
  }
}

const cellKey = ({ row, column }: GridCell) => `${row}-${column}`;

/**
 * One Tab stop for a whole grid of buttons and arrow keys inside it (the ARIA grid pattern): `onKeyDown` belongs on the
 * grid, `cellProps(cell)` on the button of each cell.
 */
export function useGridFocus(size: GridSize) {
  const [current, setCurrent] = useState<GridCell>({ row: 1, column: 1 });

  function onKeyDown(event: KeyboardEvent<HTMLElement>) {
    const next = moveFocus(current, event.key, size);
    if (!next) return;
    // The arrow keys would scroll the page as well.
    event.preventDefault();
    // Its onFocus makes it the current cell. In a last row that isn't full there may be none: then the focus stays.
    event.currentTarget.querySelector<HTMLElement>(`[data-cell="${cellKey(next)}"]`)?.focus();
  }

  const cellProps = (cell: GridCell) => ({
    "data-cell": cellKey(cell),
    tabIndex: cellKey(cell) === cellKey(current) ? 0 : -1,
    onFocus: () => setCurrent(cell),
  });

  return { onKeyDown, cellProps };
}
