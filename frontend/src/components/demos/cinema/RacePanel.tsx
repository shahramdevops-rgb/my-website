import { useLocale, useTranslations } from "next-intl";
import { Button } from "@/components/ui/Button";
import { formatNumber } from "@/lib/format/number";
import { cn } from "@/lib/ui/cn";
import { CodeExcerpts } from "../CodeExcerpts";
import { codeExcerpts } from "./code-excerpt";
import type { RaceAnswer, RaceResult } from "./useCinemaHall";

type RacePanelProps = {
  result: RaceResult | null;
  running: boolean;
  disabled: boolean;
  onStart: () => void;
};

/** "Simulate simultaneous purchase": two real requests for one seat, what each was told, and the code that decided. */
export function RacePanel({ result, running, disabled, onStart }: RacePanelProps) {
  const locale = useLocale();
  const t = useTranslations("demos.cinema.race");
  const oneWon =
    result !== null && (result.you.outcome === "bought") !== (result.stranger.outcome === "bought");

  return (
    <section aria-labelledby="cinema-race" className="border-t border-border pt-6">
      <h3 id="cinema-race" className="text-xl font-bold text-text">
        {t("title")}
      </h3>
      <p className="mt-2 max-w-2xl text-muted">{t("body")}</p>
      <Button variant="ghost" className="mt-4" onClick={onStart} disabled={disabled}>
        {running ? t("running") : t("start")}
      </Button>

      {/* Always there, so a screen reader announces what appears in it. */}
      <div role="status" data-testid="cinema-race-result">
        {result && (
          <div className="mt-5">
            <p className="text-sm text-muted">
              {t("seat", {
                row: formatNumber(result.seat.row, locale),
                number: formatNumber(result.seat.number, locale),
              })}
            </p>
            <dl className="mt-2 grid gap-3 sm:grid-cols-2">
              <Buyer name={t("you")} answer={result.you} />
              <Buyer name={t("stranger")} answer={result.stranger} />
            </dl>
            {oneWon && <p className="mt-4 max-w-2xl text-sm text-text">{t("why")}</p>}
          </div>
        )}
      </div>

      <CodeExcerpts excerpts={codeExcerpts} />
    </section>
  );
}

const outcomeColors: Record<RaceAnswer["outcome"], { box: string; text: string }> = {
  bought: { box: "border-success", text: "text-success" },
  taken: { box: "border-danger", text: "text-danger" },
  failed: { box: "border-border", text: "text-muted" },
};

function Buyer({ name, answer }: { name: string; answer: RaceAnswer }) {
  const locale = useLocale();
  const t = useTranslations("demos.cinema.race");
  const color = outcomeColors[answer.outcome];

  return (
    <div className={cn("rounded-xl border bg-surface-2 p-4", color.box)}>
      <dt className="text-sm text-muted">{name}</dt>
      <dd>
        <p className={cn("font-bold", color.text)}>{t(`outcomes.${answer.outcome}`)}</p>
        <p className="text-xs text-muted">
          {t("answered", { ms: formatNumber(Math.round(answer.ms), locale) })}
        </p>
      </dd>
    </div>
  );
}
