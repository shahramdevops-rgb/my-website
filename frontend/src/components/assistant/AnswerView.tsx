import { useTranslations } from "next-intl";
import { useCallback, useEffect, useId, useRef } from "react";
import { Alert } from "@/components/ui/Alert";
import { Button } from "@/components/ui/Button";
import { type Answer, isRunning, relatedPages, sourcesOf } from "@/lib/assistant/answer";
import { Link } from "@/lib/i18n/navigation";
import { AnswerText } from "./AnswerText";
import { HowAnswered } from "./HowAnswered";
import { SourceList } from "./SourceList";

type AnswerViewProps = { answer: Answer; onStop: () => void; onRetry: () => void };

/**
 * One question with its answer, from the search to the sources. Mounted anew for every question (`key`), and takes the
 * focus then: the next Tab is the stop button, and on a phone the keyboard closes and makes room for the answer.
 */
export function AnswerView({ answer, onStop, onRetry }: AnswerViewProps) {
  const t = useTranslations("assistant");
  const questionId = useId();
  const region = useRef<HTMLElement>(null);
  const { state, failure } = answer;
  const sources = sourcesOf(answer);

  useEffect(() => region.current?.focus(), []);

  // The stop button disappears with the last word. Whoever is on it at that moment must not be thrown to the page's top.
  const keepFocus = useCallback((button: HTMLButtonElement | null) => {
    return () => {
      if (button && document.activeElement === button) region.current?.focus();
    };
  }, []);

  return (
    <section
      ref={region}
      tabIndex={-1}
      aria-labelledby={questionId}
      // Not under the sticky header when the focus scrolls it into view.
      className="scroll-mt-24 rounded-xl border border-border bg-surface-2 p-4 focus:outline-none sm:p-6"
    >
      {/* auto: a question can be in another language than the page. */}
      <p id={questionId} dir="auto" className="font-bold wrap-anywhere text-text">
        {answer.question}
      </p>
      {answer.text && <AnswerText text={answer.text} passages={answer.passages} />}

      {isRunning(answer) && (
        <div className="mt-3 flex flex-wrap items-center justify-between gap-x-6 gap-y-2">
          <p className="flex items-center gap-2 text-sm text-muted">
            <span
              aria-hidden="true"
              className="size-2 rounded-full bg-accent motion-safe:animate-pulse"
            />
            {t(state === "searching" ? "status.searching" : "status.writing")}
          </p>
          <Button ref={keepFocus} variant="ghost" onClick={onStop}>
            {t("stop")}
          </Button>
        </div>
      )}
      {state === "stopped" && <p className="mt-3 text-sm text-muted">{t("stopped")}</p>}
      {state === "notFound" && (
        <p className="mt-3 text-text">
          {t.rich("notFound", {
            contact: (words) => (
              <Link href="/contact" className="text-accent underline underline-offset-4">
                {words}
              </Link>
            ),
          })}
        </p>
      )}
      {failure && (
        // Used up for today is a rule doing its job, not a fault.
        <Alert variant={failure === "unavailable" ? "danger" : "info"} className="mt-4">
          {failure === "unavailable" ? (
            <span className="flex flex-wrap gap-x-3">
              {t(answer.text ? "failures.brokenOff" : "failures.unavailable")}
              <Button variant="link" onClick={onRetry}>
                {t("retry")}
              </Button>
            </span>
          ) : (
            t(`failures.${failure}`)
          )}
        </Alert>
      )}

      {sources.length > 0 ? (
        <SourceList title={t("sources")} passages={sources} numbered />
      ) : (
        !isRunning(answer) &&
        state !== "stopped" && <SourceList title={t("related")} passages={relatedPages(answer)} />
      )}
      {answer.facts && <HowAnswered answer={answer} facts={answer.facts} />}
    </section>
  );
}
