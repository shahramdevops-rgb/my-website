import { useLocale } from "next-intl";
import { useId } from "react";
import type { AssistantPassage } from "@/lib/assistant/ask";
import { formatNumber } from "@/lib/format/number";
import { Link } from "@/lib/i18n/navigation";

type SourceListProps = {
  title: string;
  passages: readonly AssistantPassage[];
  /** With the numbers the answer uses, and the part of the page. Otherwise the pages alone. */
  numbered?: boolean;
};

/** Links to the pages behind an answer. */
export function SourceList({ title, passages, numbered = false }: SourceListProps) {
  const id = useId();
  const locale = useLocale();
  if (passages.length === 0) return null;

  return (
    <div className="mt-5 border-t border-border pt-4 text-sm">
      <p id={id} className="font-medium text-text">
        {title}
      </p>
      {/* role="list": Safari drops list semantics from a list without bullets. */}
      <ul role="list" aria-labelledby={id} className="mt-1 flex flex-col gap-1">
        {passages.map(({ number, path, title: page, heading }) => (
          <li key={number} className="flex gap-2 text-muted">
            {numbered && <span className="min-w-4 shrink-0">{formatNumber(number, locale)}</span>}
            <span>
              <Link href={path} className="text-accent underline-offset-4 hover:underline">
                {page}
              </Link>
              {numbered && heading && ` · ${heading}`}
            </span>
          </li>
        ))}
      </ul>
    </div>
  );
}
