import { useTranslations } from "next-intl";
import { cn } from "@/lib/ui/cn";

/**
 * "Live demo — sandbox data" (ADR-027): on every live demo, so nobody takes its invented members or seats for real
 * ones. Always the full sentence, never only a color or an icon.
 */
export function DemoLabel({ className }: { className?: string }) {
  const t = useTranslations("demos");

  // The text/background pair is checked by contrast.test.ts.
  return (
    <p
      className={cn(
        "inline-flex w-fit items-center rounded-full bg-accent-soft px-2.5 py-0.5 text-xs font-medium text-accent",
        className,
      )}
    >
      {t("label")}
    </p>
  );
}
