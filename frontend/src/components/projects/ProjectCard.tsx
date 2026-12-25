import { useTranslations } from "next-intl";
import { DemoLabel } from "@/components/demos/DemoLabel";
import { Badge } from "@/components/ui/Badge";
import { BentoCard } from "@/components/ui/BentoCard";
import { buttonClassName } from "@/components/ui/button-styles";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { isLiveDemo } from "@/lib/demos/live-demos";
import { Link } from "@/lib/i18n/navigation";
import type { Project } from "@/lib/projects/get-projects";
import { cn } from "@/lib/ui/cn";
import { CoverImage } from "./CoverImage";
import { LiveStatus } from "./LiveStatus";
import { ProjectTags } from "./ProjectTags";
import { SystemMap } from "./SystemMap";

type ProjectCardProps = {
  project: Project;
  /** The level that fits the page: h2 on the project list, h3 under Home's "Featured projects". */
  heading: "h2" | "h3";
  /** The large first card of the project list. */
  lead?: boolean;
  /** Columns in Home's 4-column grid; the project list sets its own spans through className. */
  columns?: 1 | 2 | 4;
  className?: string;
};

/**
 * One project in a BentoGrid. The whole card is a click target: the title's link is stretched over it with ::after,
 * so there is still one real link with the project's name. The live site's link lies above that layer (z-10). It
 * shows only when the project has a public address (P6-T9: a client's admin panel is never linked).
 */
export function ProjectCard({
  project,
  heading: Heading,
  lead = false,
  columns = 1,
  className,
}: ProjectCardProps) {
  const t = useTranslations("projects");
  const { slug, title, summary, status, liveUrl, techStack, cover, liveCheck, demoKey } = project;
  const headingId = `project-${slug}`;
  const href = `/projects/${slug}`;

  return (
    <BentoCard
      as="article"
      labelledBy={headingId}
      columns={columns}
      className={cn("flex flex-col gap-4", className)}
    >
      {cover ? (
        // Out to the card's edges, over its padding.
        <div className="-mx-6 -mt-6 overflow-hidden rounded-t-2xl border-b border-border">
          <CoverImage cover={cover} first={lead} className="aspect-[2/1]" />
        </div>
      ) : (
        <SystemMap tech={techStack} title={title} />
      )}

      <div
        className={cn(
          "flex gap-x-3 gap-y-2",
          lead ? "flex-col-reverse items-start" : "flex-wrap items-center",
        )}
      >
        <Heading
          id={headingId}
          className={cn("font-bold text-text", lead ? "text-2xl md:text-3xl" : "text-xl")}
        >
          <Link href={href} className="after:absolute after:inset-0 hover:text-accent">
            {title}
          </Link>
        </Heading>
        <div className="flex flex-wrap gap-2">
          <Badge status={status} />
          {isLiveDemo(demoKey) && <DemoLabel />}
        </div>
      </div>

      <p className="text-muted">{summary}</p>
      {/* The system map already names every technology. */}
      {cover && <ProjectTags tech={techStack} />}

      {(lead || liveUrl || liveCheck) && (
        <div className="mt-auto flex flex-wrap items-center gap-x-4 gap-y-3 pt-2">
          {lead && (
            <ButtonLink href={href} className="relative z-10">
              {t("caseStudy")}
            </ButtonLink>
          )}
          {liveUrl && (
            <LiveSiteLink
              url={liveUrl}
              title={title}
              className={cn("relative z-10", buttonClassName(lead ? "ghost" : "link"))}
            />
          )}
          {liveCheck && <LiveStatus check={liveCheck} />}
        </div>
      )}
    </BentoCard>
  );
}

/** "Visit site", with the project's name for screen readers: on a list several links would read the same. */
export function LiveSiteLink({
  url,
  title,
  className,
}: {
  url: string;
  title: string;
  className: string;
}) {
  const t = useTranslations("projects");

  return (
    <a href={url} rel="noopener" className={className}>
      <span>
        {t("visitSite")} <span className="sr-only">{title}</span>
      </span>
    </a>
  );
}
