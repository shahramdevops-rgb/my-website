import { useLocale, useTranslations } from "next-intl";
import { type KeyboardEvent, useRef, useState } from "react";
import {
  type CinemaSeat,
  isSameSeat,
  moveFocus,
  type SeatPlace,
  seatKey,
  seatRows,
  type SeatState,
} from "@/lib/demos/cinema";
import { formatNumber } from "@/lib/format/number";
import { cn } from "@/lib/ui/cn";

// Until the API has answered: an empty hall of the same size, so nothing moves when the seats arrive.
const emptyHall = { rows: 8, seats: 12 };

// One column for the row numbers, then the seats. At 360 px a seat is just over 24 px wide, the smallest comfortable
// target for a finger (WCAG 2.5.8); its button fills the whole cell, the drawn seat inside it is a little smaller.
const rowClassName =
  "grid grid-cols-[1.1rem_repeat(12,minmax(0,1fr))] items-center sm:grid-cols-[2rem_repeat(12,minmax(0,1fr))]";

type SeatMapProps = {
  seats: readonly CinemaSeat[] | null;
  disabled: boolean;
  isRefused: (seat: SeatPlace) => boolean;
  onToggle: (seat: CinemaSeat) => void;
};

/**
 * The hall as a grid of buttons (P6-T11). dir="ltr" in both languages: a hall is a place, not a text, so seat 1 stays
 * at the same side when the page's language changes. One Tab stop for all 96 seats, arrow keys inside it (the ARIA
 * grid pattern); a taken seat can be reached too, so a screen reader can explore the hall.
 */
export function SeatMap({ seats, disabled, isRefused, onToggle }: SeatMapProps) {
  const locale = useLocale();
  const t = useTranslations("demos.cinema");
  const grid = useRef<HTMLDivElement>(null);
  const [current, setCurrent] = useState<SeatPlace>({ row: 1, number: 1 });
  const rows = seatRows(seats ?? []);

  function handleKeyDown(event: KeyboardEvent) {
    const next = moveFocus(current, event.key, {
      rows: rows.length,
      seats: rows[0]?.length ?? 0,
    });
    if (!next) return;
    // The arrow keys would scroll the page as well.
    event.preventDefault();
    setCurrent(next);
    grid.current?.querySelector<HTMLElement>(`[data-seat="${seatKey(next)}"]`)?.focus();
  }

  return (
    <div dir="ltr">
      <p
        lang={locale}
        dir="auto"
        className="mx-auto mb-5 w-3/4 rounded-t-[50%] border-t-4 border-accent pt-2 text-center text-xs text-muted"
      >
        {t("screen")}
      </p>
      {seats ? (
        <div ref={grid} role="grid" aria-label={t("map")} onKeyDown={handleKeyDown}>
          {rows.map((row) => (
            <div key={row[0]?.row} role="row" className={rowClassName}>
              <span role="rowheader" className="text-xs text-muted">
                <span className="sr-only">
                  {t("row", { row: formatNumber(row[0]?.row ?? 0, locale) })}
                </span>
                <span aria-hidden="true">{formatNumber(row[0]?.row ?? 0, locale)}</span>
              </span>
              {row.map((seat) => (
                <SeatButton
                  key={seat.number}
                  seat={seat}
                  disabled={disabled}
                  refused={isRefused(seat)}
                  tabbable={isSameSeat(seat, current)}
                  onFocus={() => setCurrent({ row: seat.row, number: seat.number })}
                  onToggle={onToggle}
                />
              ))}
            </div>
          ))}
        </div>
      ) : (
        <div aria-hidden="true">
          {Array.from({ length: emptyHall.rows }, (_, row) => (
            <div key={row} className={rowClassName}>
              <span />
              {Array.from({ length: emptyHall.seats }, (_, number) => (
                <span key={number} className="block aspect-square p-0.5 sm:p-1">
                  <span className="block size-full rounded-t-md rounded-b-sm bg-surface-2" />
                </span>
              ))}
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

type SeatButtonProps = {
  seat: CinemaSeat;
  disabled: boolean;
  refused: boolean;
  tabbable: boolean;
  onFocus: () => void;
  onToggle: (seat: CinemaSeat) => void;
};

function SeatButton({ seat, disabled, refused, tabbable, onFocus, onToggle }: SeatButtonProps) {
  const locale = useLocale();
  const t = useTranslations("demos.cinema");
  const mine = seat.state === "yours";
  const canToggle = !disabled && (seat.state === "free" || mine);

  return (
    <div role="gridcell">
      {/* aria-disabled, not disabled: a disabled button can't be focused, and the arrow keys would get stuck on it. */}
      <button
        type="button"
        data-seat={seatKey(seat)}
        data-state={seat.state}
        tabIndex={tabbable ? 0 : -1}
        aria-pressed={mine}
        aria-disabled={!canToggle}
        aria-label={t("seatLabel", {
          row: formatNumber(seat.row, locale),
          number: formatNumber(seat.number, locale),
          state: t(`states.${seat.state}`),
          price: t("price", { amount: formatNumber(seat.price, locale) }),
        })}
        onFocus={onFocus}
        onClick={() => canToggle && onToggle(seat)}
        className={cn(
          "group block aspect-square w-full rounded-md p-0.5 sm:p-1",
          !canToggle && "cursor-not-allowed",
          refused && "motion-safe:animate-seat-refused",
        )}
      >
        {/* The key makes it a new element when the state changes, which starts the animation again. */}
        <SeatShape key={seat.state} state={seat.state} />
      </button>
    </div>
  );
}

// Every state has a shape of its own, not only a color. Each text/background pair is one contrast.test.ts checks.
const shapes: Record<SeatState, string> = {
  free: "border-2 border-muted group-hover:border-accent",
  yours: "bg-accent text-bg motion-safe:animate-seat-pop",
  held: "border-2 border-dashed border-muted text-muted",
  bought: "bg-success text-bg motion-safe:animate-seat-pop",
  sold: "bg-surface-2 text-muted",
};

const marks: Partial<Record<SeatState, string>> = {
  yours: "M6 12h12",
  held: "M12 7v5l3 3",
  bought: "m6 12.5 4 4 8-9",
  sold: "m8 8 8 8M16 8l-8 8",
};

/** A seat as it is drawn in the hall and in the legend: decoration, the words are next to it. */
export function SeatShape({ state }: { state: SeatState }) {
  return (
    <span
      aria-hidden="true"
      className={cn(
        "flex size-full items-center justify-center rounded-t-md rounded-b-sm",
        shapes[state],
      )}
    >
      {marks[state] && (
        <svg
          viewBox="0 0 24 24"
          className="size-4/5"
          fill="none"
          stroke="currentColor"
          strokeWidth="2.5"
          strokeLinecap="round"
          strokeLinejoin="round"
        >
          <path d={marks[state]} />
        </svg>
      )}
    </span>
  );
}
