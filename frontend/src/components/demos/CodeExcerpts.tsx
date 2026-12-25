import { useTranslations } from "next-intl";
import type { CodeExcerpt } from "./code-excerpt";

/** "The code that does it": excerpts from this repository, folded away until somebody wants them. */
export function CodeExcerpts({ excerpts }: { excerpts: readonly CodeExcerpt[] }) {
  const t = useTranslations("demos.code");

  return (
    <details className="mt-5">
      <summary className="w-fit cursor-pointer text-sm font-medium text-accent">
        {t("title")}
      </summary>
      <div className="mt-3 flex flex-col gap-5">
        {excerpts.map(({ language, file, url, code }) => (
          <figure key={code} className="min-w-0">
            {/* Focusable, so the keyboard can scroll a long line into view. */}
            <pre
              tabIndex={0}
              aria-label={t("excerpt", { language })}
              className="overflow-x-auto rounded-xl border border-border bg-surface p-4 text-xs"
            >
              <code>{code}</code>
            </pre>
            <figcaption className="mt-1 text-xs text-muted">
              <a
                href={url}
                rel="noopener"
                className="text-accent underline-offset-4 hover:underline"
              >
                {t("source")} <code className="break-all">{file.split("/").at(-1)}</code>
              </a>
            </figcaption>
          </figure>
        ))}
      </div>
    </details>
  );
}
