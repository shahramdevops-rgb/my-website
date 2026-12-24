import { useLocale, useTranslations } from "next-intl";
import { formatPeriod } from "@/components/resume/period";
import { buttonClassName } from "@/components/ui/button-styles";
import { Card } from "@/components/ui/Card";
import type { ProjectDetails } from "@/lib/projects/get-projects";
import { LiveSiteLink } from "./ProjectCard";
import { ProjectTags } from "./ProjectTags";

/** The API sends full dates (`2026-09-01`); a project's period is shown in months, like the résumé's. */
const month = (date: string) => date.slice(0, 7);

/**
 * The side column of a case study: when, with what, where to see it, and the sections of the text. From lg it stays
 * in view while the text scrolls; on a phone it comes before the text.
 */
export function ProjectFacts({ project }: { project: ProjectDetails }) {
  const locale = useLocale();
  const t = useTranslations("projects");
  const tPeriod = useTranslations("resume.period");
  const { title, startedOn, finishedOn, techStack, liveUrl, sourceUrl, tableOfContents } = project;

  const period = startedOn
    ? formatPeriod(month(startedOn), finishedOn && month(finishedOn), locale, {
        range: (start, end) => tPeriod("range", { start, end }),
        present: tPeriod("present"),
      })
    : null;
  const sections = tableOfContents.filter((entry) => entry.level === 2);
  if (!period && techStack.length === 0 && !liveUrl && !sourceUrl && sections.length === 0) {
    return null;
  }

  return (
    <aside aria-label={t("facts")} className="lg:sticky lg:top-24 lg:self-start">
      <Card className="flex flex-col gap-5">
        {(period || techStack.length > 0) && (
          <dl className="flex flex-col gap-4">
            {period && (
              <div>
                <dt className="text-sm text-muted">{t("period")}</dt>
                <dd className="text-text">{period}</dd>
              </div>
            )}
            {techStack.length > 0 && (
              <div>
                <dt className="mb-2 text-sm text-muted">{t("tech")}</dt>
                <dd>
                  <ProjectTags tech={techStack} />
                </dd>
              </div>
            )}
          </dl>
        )}
        {(liveUrl || sourceUrl) && (
          <div className="flex flex-col gap-3">
            {liveUrl && (
              <LiveSiteLink url={liveUrl} title={title} className={buttonClassName("primary")} />
            )}
            {sourceUrl && (
              <a href={sourceUrl} rel="noopener" className={buttonClassName("ghost")}>
                {t("source")}
              </a>
            )}
          </div>
        )}
        {sections.length > 0 && (
          <nav
            aria-label={t("onThisPage")}
            className="border-t border-border pt-4 first:border-0 first:pt-0"
          >
            <ul role="list" className="flex flex-col gap-1 text-sm">
              {sections.map((entry) => (
                <li key={entry.id}>
                  <a
                    href={`#${entry.id}`}
                    dir="auto"
                    className="block py-1 text-muted hover:text-accent"
                  >
                    {entry.text}
                  </a>
                </li>
              ))}
            </ul>
          </nav>
        )}
      </Card>
    </aside>
  );
}
