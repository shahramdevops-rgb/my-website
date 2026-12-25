import { useLocale, useTranslations } from "next-intl";
import type { ReactNode } from "react";
import type { Answer } from "@/lib/assistant/answer";
import type { AssistantFacts } from "@/lib/assistant/ask";
import { formatNumber } from "@/lib/format/number";

/**
 * "How was this answered?": the steps with the times the API measured for this very question, and everything the model got
 * to read (ADR-018). A step that wasn't measured has no line.
 */
export function HowAnswered({ answer, facts }: { answer: Answer; facts: AssistantFacts }) {
  const locale = useLocale();
  const t = useTranslations("assistant.how");
  const ms = (value: number | null) =>
    value === null ? null : t("ms", { ms: formatNumber(value, locale) });

  const lines: [label: string, value: ReactNode][] = [
    [t("embedding"), ms(facts.embeddingMs)],
    [t("search"), ms(facts.searchMs)],
    [t("firstText"), ms(facts.firstTextMs)],
    [t("model"), ms(facts.modelMs)],
    // A Latin name, also between Persian words.
    [t("name"), facts.model && <bdi key="model">{facts.model}</bdi>],
    [
      t("tokens"),
      facts.inputTokens === null || facts.outputTokens === null
        ? null
        : t("tokenCounts", {
            input: formatNumber(facts.inputTokens, locale),
            output: formatNumber(facts.outputTokens, locale),
          }),
    ],
  ];

  return (
    <details className="mt-5 border-t border-border pt-4 text-sm">
      <summary className="w-fit cursor-pointer font-medium text-accent">{t("title")}</summary>
      <p className="mt-3 max-w-2xl text-muted">{t("body")}</p>
      <dl className="mt-4 grid gap-x-6 gap-y-2 sm:grid-cols-2">
        {lines.map(
          ([label, value]) =>
            value !== null && (
              <div key={label} className="flex justify-between gap-4 border-b border-border pb-1">
                <dt className="text-muted">{label}</dt>
                <dd className="text-end wrap-anywhere text-text">{value}</dd>
              </div>
            ),
        )}
      </dl>
      {answer.passages.length > 0 && (
        <>
          <p id={`passages-${answer.id}`} className="mt-6 font-medium text-text">
            {t("passages")}
          </p>
          <p className="mt-1 max-w-2xl text-xs text-muted">{t("note")}</p>
          <ol
            role="list"
            aria-labelledby={`passages-${answer.id}`}
            className="mt-3 flex flex-col gap-4"
          >
            {answer.passages.map(({ number, title, heading, similarity, text }) => (
              <li key={number} className="border-s-2 border-border ps-3">
                <p className="text-text">
                  {formatNumber(number, locale)}. {title}
                  {heading && ` · ${heading}`}
                </p>
                <p className="text-xs text-muted">
                  {t("similarity", {
                    value: formatNumber(similarity, locale, { minimumFractionDigits: 3 }),
                  })}
                  {answer.cited.includes(number) && (
                    <span className="text-accent"> · {t("cited")}</span>
                  )}
                </p>
                <p className="mt-1 text-xs whitespace-pre-line text-muted">{text}</p>
              </li>
            ))}
          </ol>
        </>
      )}
    </details>
  );
}
