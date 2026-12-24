import { useLocale, useTranslations } from "next-intl";
import { formatDateTime, formatRelative } from "@/lib/format/date";
import type { LiveCheck } from "@/lib/projects/live-checks";
import { cn } from "@/lib/ui/cn";

// Both text colors are checked on the page and on cards by contrast.test.ts.
const styles: Record<LiveCheck["state"], { text: string; dot: string }> = {
  up: { text: "text-success", dot: "bg-success" },
  down: { text: "text-danger", dot: "bg-danger" },
};

/**
 * "Online · checked 3 minutes ago" (P6-T8). Always with the time of the check: the state alone would claim to know
 * how it is right now (ADR-018). The word carries the meaning, the dot only repeats it.
 */
export function LiveStatus({ check, className }: { check: LiveCheck; className?: string }) {
  const locale = useLocale();
  const t = useTranslations();
  const { state, checkedAt, readAt } = check;
  const style = styles[state];

  return (
    <p className={cn("flex flex-wrap items-center gap-x-2 text-sm", className)}>
      <span className={cn("inline-flex items-center gap-1.5 font-medium", style.text)}>
        <span aria-hidden="true" className={cn("size-2 rounded-full", style.dot)} />
        {t(`projects.live.${state}`)}
      </span>
      <time dateTime={checkedAt} title={formatDateTime(checkedAt, locale)} className="text-muted">
        {t("projects.live.checked", {
          when: formatRelative(checkedAt, { locale, now: readAt, justNow: t("time.justNow") }),
        })}
      </time>
    </p>
  );
}
