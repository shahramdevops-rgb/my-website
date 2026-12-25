import { useLocale, useTranslations } from "next-intl";
import type { ComponentProps } from "react";
import { type Gym, type GymLocker, memberName } from "@/lib/demos/gym";
import { useGridFocus } from "@/lib/demos/grid-focus";
import { formatNumber } from "@/lib/format/number";
import { cn } from "@/lib/ui/cn";
import type { PendingLocker } from "./useGym";

const lockersPerRow = 5;
// Until the API has answered: as many empty lockers, so nothing moves when the real ones arrive.
const emptyLockers = 15;

const rowClassName = "grid grid-cols-5 gap-1 sm:gap-2";
const lockerClassName = "block h-22 w-full rounded-lg border-2";

type LockerGridProps = {
  gym: Gym | null;
  pending: readonly PendingLocker[];
  /** False while nobody can be let in: a free locker then does nothing. */
  canCheckIn: boolean;
  disabled: boolean;
  onPick: (locker: GymLocker) => void;
};

/**
 * The lockers as they stand in the gym, so dir="ltr" in both languages (see the cinema's seat map). A click on a free
 * one gives it to the member at the desk, a click on a taken one ends that visit.
 */
export function LockerGrid({ gym, pending, canCheckIn, disabled, onPick }: LockerGridProps) {
  const locale = useLocale();
  const t = useTranslations("demos.gym");
  const lockers = gym?.lockers ?? [];
  const rows = Array.from({ length: Math.ceil(lockers.length / lockersPerRow) }, (_, row) =>
    lockers.slice(row * lockersPerRow, (row + 1) * lockersPerRow),
  );
  const focus = useGridFocus({ rows: rows.length, columns: lockersPerRow });

  if (!gym) {
    return (
      <div dir="ltr" aria-hidden="true" className={rowClassName}>
        {Array.from({ length: emptyLockers }, (_, locker) => (
          <span key={locker} className={cn(lockerClassName, "border-transparent bg-surface-2")} />
        ))}
      </div>
    );
  }

  return (
    <div
      dir="ltr"
      role="grid"
      aria-label={t("lockers")}
      onKeyDown={focus.onKeyDown}
      className="flex flex-col gap-1 sm:gap-2"
    >
      {rows.map((row, rowIndex) => (
        <div key={row[0]?.number} role="row" className={rowClassName}>
          {row.map((locker, columnIndex) => {
            const click = pending.find((other) => other.locker === locker.number);
            const holder = click?.member ?? locker.visit?.memberNumber;
            return (
              <Locker
                key={locker.number}
                number={formatNumber(locker.number, locale)}
                holder={memberName(
                  gym.members.find(({ number }) => number === holder),
                  locale,
                )}
                pending={click !== undefined}
                disabled={disabled || click !== undefined || (!locker.visit && !canCheckIn)}
                cellProps={focus.cellProps({ row: rowIndex + 1, column: columnIndex + 1 })}
                onPick={() => onPick(locker)}
              />
            );
          })}
        </div>
      ))}
    </div>
  );
}

type LockerProps = {
  number: string;
  /** The name of the member who has it; empty when it is free. */
  holder: string;
  pending: boolean;
  disabled: boolean;
  cellProps: ComponentProps<"button">;
  onPick: () => void;
};

function Locker({ number, holder, pending, disabled, cellProps, onPick }: LockerProps) {
  const t = useTranslations("demos.gym");
  const words = holder || t("free");

  return (
    <div role="gridcell">
      {/* aria-disabled, not disabled: a disabled button can't be focused, and the arrow keys would get stuck on it. */}
      <button
        type="button"
        {...cellProps}
        data-state={pending ? "pending" : holder ? "taken" : "free"}
        aria-disabled={disabled}
        aria-label={t("locker", { number, state: words })}
        onClick={() => !disabled && onPick()}
        className={cn(
          lockerClassName,
          "flex flex-col items-center justify-center gap-1 px-0.5 text-center text-xs motion-safe:transition-colors motion-safe:duration-300",
          // A state is never only a color: free is an outline with the word in it, taken is filled and has a name.
          holder ? "bg-accent-soft text-text" : "text-muted",
          pending ? "border-dashed border-muted" : holder ? "border-transparent" : "border-border",
          disabled ? "cursor-not-allowed" : "hover:border-accent",
        )}
      >
        <span className="text-base font-bold">{number}</span>
        {/* dir="auto": the name is in the page's language, inside a grid that is always left to right. */}
        <span dir="auto">{words}</span>
      </button>
    </div>
  );
}
