"use client";

import { useLocale, useTranslations } from "next-intl";
import { Alert } from "@/components/ui/Alert";
import { Button } from "@/components/ui/Button";
import { countStates, seatStates } from "@/lib/demos/cinema";
import { formatNumber } from "@/lib/format/number";
import { RacePanel } from "./RacePanel";
import { SeatCart } from "./SeatCart";
import { SeatMap, SeatShape } from "./SeatMap";
import { type Notice, useCinemaHall } from "./useCinemaHall";

/**
 * The cinema demo (P6-T11, ADR-027): seats held and bought through /api/demos/cinema, in a hall shared with everybody
 * else on the page. The server renders it with an empty hall of the same size; the seats come from the browser, because
 * the API answers each visitor differently and the cookie that tells them apart is set on the way.
 */
export function CinemaDemo() {
  const locale = useLocale();
  const t = useTranslations("demos.cinema");
  const cinema = useCinemaHall();
  const { hall, busy } = cinema;
  const seats = hall?.seats ?? [];
  const counts = countStates(seats);
  const waiting = hall === null || busy !== null;

  return (
    <div className="flex flex-col gap-6">
      {hall === null && cinema.unreachable && (
        <Alert variant="danger">
          <p>{t("unreachable")}</p>
          <Button variant="link" onClick={cinema.refresh}>
            {t("retry")}
          </Button>
        </Alert>
      )}

      <div className="grid gap-8 xl:grid-cols-[minmax(0,1fr)_15rem]">
        <div>
          <SeatMap
            seats={hall?.seats ?? null}
            disabled={waiting}
            isRefused={cinema.isRefused}
            onToggle={cinema.toggle}
          />
          <ul role="list" className="mt-5 flex flex-wrap gap-x-4 gap-y-2 text-xs text-muted">
            {seatStates.map((state) => (
              <li key={state} className="flex items-center gap-1.5">
                <span className="size-5">
                  <SeatShape state={state} />
                </span>
                {t(`states.${state}`)}
              </li>
            ))}
          </ul>
          <p className="mt-3 min-h-6 text-xs text-muted">
            {hall
              ? t("summary", {
                  free: formatNumber(counts.free, locale),
                  held: formatNumber(counts.held, locale),
                  sold: formatNumber(counts.sold + counts.bought, locale),
                })
              : t("loading")}
          </p>
        </div>

        <div className="flex flex-col gap-5">
          <SeatCart
            seats={seats.filter((seat) => seat.state === "yours")}
            secondsLeft={cinema.answered?.holdSecondsLeft ?? null}
            buying={busy === "buying"}
            disabled={waiting}
            onBuy={cinema.buyHeldSeats}
          />
          {cinema.notice && <NoticeAlert notice={cinema.notice} />}
          <Button variant="link" className="self-start" onClick={cinema.reset} disabled={waiting}>
            {t("reset")}
          </Button>
        </div>
      </div>

      <RacePanel
        result={cinema.race}
        running={busy === "racing"}
        disabled={waiting}
        onStart={cinema.startRace}
      />
    </div>
  );
}

function NoticeAlert({ notice }: { notice: Notice }) {
  const locale = useLocale();
  const t = useTranslations("demos.cinema");
  const failures = useTranslations("demos.failures");

  switch (notice.kind) {
    case "failure":
      return <Alert variant="danger">{failures(notice.failure)}</Alert>;
    case "full":
      return <Alert>{t("notices.full")}</Alert>;
    case "reset":
      return <Alert variant="success">{t("notices.reset")}</Alert>;
    case "bought":
      return (
        <Alert variant="success">
          {t("notices.bought", {
            count: formatNumber(notice.count, locale),
            total: t("price", { amount: formatNumber(notice.total, locale) }),
          })}
        </Alert>
      );
  }
}
