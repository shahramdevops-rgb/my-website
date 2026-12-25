import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { type GymMovement, movementKey } from "@/lib/demos/gym";
import { formatNumber } from "@/lib/format/number";
import { cn } from "@/lib/ui/cn";

/** Room for this many movements (as many as the API sends), so the columns keep their width while there are fewer. */
const columnCount = 24;
const tickStep = 5;

type CapacityChartProps = {
  /** Oldest first; empty until the API has answered. */
  movements: readonly GymMovement[];
  capacity: number;
  /** A movement in words, for the line above the columns. */
  describe: (movement: GymMovement) => string;
};

/**
 * How many were inside after each of the latest movements. Not over time: a gym that was busy an hour ago would be one
 * long flat line, and two quick clicks would fall on the same spot. For a screen reader it is one picture with its
 * numbers in words; the list beside it has every movement.
 */
export function CapacityChart({ movements, capacity, describe }: CapacityChartProps) {
  const locale = useLocale();
  const t = useTranslations("demos.gym.chart");
  const [pointedAt, setPointedAt] = useState<string | null>(null);
  const shown = movements.slice(-columnCount);
  const newest = shown.at(-1);
  const read = shown.find((movement) => movementKey(movement) === pointedAt) ?? newest;
  const counts = shown.map(({ inside }) => inside);
  const number = (value: number) => formatNumber(value, locale);
  const height = (inside: number) => `${(inside / capacity) * 100}%`;
  // The capacity has a line and a label of its own.
  const ticks = Array.from({ length: Math.ceil(capacity / tickStep) }, (_, i) => i * tickStep);

  return (
    <figure>
      <figcaption>
        <h3 className="text-xl font-bold text-text">{t("title")}</h3>
        <p className="text-xs text-muted">{t("caption", { count: number(shown.length) })}</p>
      </figcaption>
      <p data-testid="gym-chart-readout" className="mt-3 min-h-6 text-sm text-text">
        {read && describe(read)}
      </p>

      {/* dir="ltr": the newest column is at the right in both languages, like the lockers' numbers. */}
      <div
        dir="ltr"
        role="img"
        aria-label={
          newest &&
          t("label", {
            now: number(newest.inside),
            capacity: number(capacity),
            min: number(Math.min(...counts)),
            max: number(Math.max(...counts)),
          })
        }
        // A finger leaves the chart with every tap; what it pointed at should stay readable.
        onPointerLeave={(event) => event.pointerType === "mouse" && setPointedAt(null)}
        className="h-48 px-6 pt-6 pb-2 text-xs"
      >
        {newest && (
          <div className="relative h-full">
            {ticks.map((tick) => (
              <div
                key={tick}
                className="absolute inset-x-0 border-t border-border"
                style={{ bottom: height(tick) }}
              >
                <span className="absolute -start-6 -translate-y-1/2 text-muted">
                  {number(tick)}
                </span>
              </div>
            ))}
            <div className="absolute inset-x-0 top-0 border-t-[1.5px] border-dashed border-muted">
              <span className="absolute start-0 bottom-0.5 text-muted">
                <bdi>{t("capacity", { count: number(capacity) })}</bdi>
              </span>
            </div>

            <div className="absolute inset-0 grid grid-cols-24">
              {shown.map((movement, index) => {
                const key = movementKey(movement);
                return (
                  <div
                    key={key}
                    data-testid="gym-chart-column"
                    // The whole height answers to the pointer, not only the column that is drawn.
                    onPointerEnter={() => setPointedAt(key)}
                    className={cn("relative px-px", key === pointedAt && "bg-surface-2")}
                    style={{ gridColumnStart: columnCount - shown.length + index + 1 }}
                  >
                    <div
                      className={cn(
                        "absolute inset-x-px bottom-0 mx-auto max-w-6 rounded-t",
                        // Gray, still 3:1 on the card in both themes: the newest one is what the eye should find.
                        // Mixed, not transparent, or the grid lines would shine through.
                        movement === newest
                          ? "bg-accent"
                          : "bg-[color-mix(in_srgb,var(--color-muted)_70%,var(--color-surface))]",
                      )}
                      style={{ height: height(movement.inside) }}
                    />
                    {movement === newest && (
                      // Beside the column, not on top: there the taller one next to it would be in the way.
                      <span
                        className="absolute start-full translate-y-1/2 ps-1 font-bold text-text"
                        style={{ bottom: height(movement.inside) }}
                      >
                        {number(movement.inside)}
                      </span>
                    )}
                  </div>
                );
              })}
            </div>
          </div>
        )}
      </div>
    </figure>
  );
}
