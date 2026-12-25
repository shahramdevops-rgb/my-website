import { useLocale, useTranslations } from "next-intl";
import type { AssistantPassage } from "@/lib/assistant/ask";
import { splitCitations } from "@/lib/assistant/citations";
import { formatNumber } from "@/lib/format/number";
import { Link } from "@/lib/i18n/navigation";

type AnswerTextProps = { text: string; passages: readonly AssistantPassage[] };

/** What the model wrote, as plain text (never as HTML), with its citations as links to the pages they come from. */
export function AnswerText({ text, passages }: AnswerTextProps) {
  const locale = useLocale();
  const t = useTranslations("assistant");

  return (
    <p className="mt-3 whitespace-pre-line text-text">
      {splitCitations(text).map((part, index) =>
        typeof part === "string"
          ? part
          : // A number without a passage is a mistake of the model: there is nothing to link to.
            passages
              .filter(({ number }) => part.includes(number))
              .map(({ number, path, title }) => (
                <Link
                  key={`${index}-${number}`}
                  href={path}
                  aria-label={t("citation", { number: formatNumber(number, locale), title })}
                  // Inline, not inline-block: a line may break around a block, which would leave the full stop alone.
                  className="ms-0.5 rounded-md bg-accent-soft px-1.5 py-0.5 text-xs font-medium text-accent hover:underline"
                >
                  {formatNumber(number, locale)}
                </Link>
              )),
      )}
    </p>
  );
}
