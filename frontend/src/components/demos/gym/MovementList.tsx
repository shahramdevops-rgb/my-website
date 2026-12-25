import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { type GymMovement, movementKey } from "@/lib/demos/gym";
import { formatNumber } from "@/lib/format/number";
import { formatRelative } from "@/lib/format/date";

type MovementListProps = {
  /** Oldest first, as the API sends them. */
  movements: readonly GymMovement[];
  now: Date;
  /** "Sara M. came in". */
  headline: (movement: GymMovement) => string;
};

/** Every movement of the chart in words, the newest on top. */
export function MovementList({ movements, now, headline }: MovementListProps) {
  const locale = useLocale();
  const t = useTranslations();
  const justNow = t("time.justNow");

  return (
    <section aria-labelledby="gym-movements">
      <h3 id="gym-movements" className="text-xl font-bold text-text">
        {t("demos.gym.movements.title")}
      </h3>
      {/* Focusable, so the keyboard can scroll it. */}
      <ol
        role="list"
        tabIndex={0}
        aria-labelledby="gym-movements"
        className="mt-3 h-60 overflow-y-auto rounded-xl border border-border px-4 text-sm"
      >
        {movements.toReversed().map((movement) => (
          <li key={movementKey(movement)} className="border-t border-border py-2 first:border-t-0">
            <p className="flex flex-wrap items-baseline justify-between gap-x-3">
              <span className="text-text">{headline(movement)}</span>
              <time dateTime={movement.at} className="text-xs text-muted">
                {formatRelative(movement.at, { locale, now, justNow })}
              </time>
            </p>
            <p className="text-xs text-muted">
              {t("demos.gym.movements.details", {
                locker: formatNumber(movement.lockerNumber, locale),
                inside: formatNumber(movement.inside, locale),
              })}
            </p>
          </li>
        ))}
      </ol>
    </section>
  );
}

/**
 * Tells a screen reader what just happened, whoever did it. Render it together with the first picture of the gym: that one
 * is not news, and a live region reads out only what appears in it later.
 */
export function MovementNews({
  newest,
  describe,
}: {
  newest: GymMovement;
  describe: (movement: GymMovement) => string;
}) {
  const [known] = useState(() => movementKey(newest));

  return (
    <p role="status" className="sr-only">
      {movementKey(newest) === known ? "" : describe(newest)}
    </p>
  );
}
