import { useTranslations } from "next-intl";
import { FeaturedProjects } from "@/components/projects/FeaturedProjects";
import { BentoGrid } from "@/components/ui/BentoGrid";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { isLiveDemo } from "@/lib/demos/live-demos";
import { buildKeycaps } from "@/lib/keyboard/keycaps";
import type { Project } from "@/lib/projects/get-projects";
import type { Resume } from "@/lib/resume/get-resume";
import { AiCard } from "./AiCard";
import { DemoCard } from "./DemoCard";
import { HeroCard } from "./HeroCard";
import { PathCard } from "./PathCard";
import { StackCard } from "./StackCard";
import { UpcomingCard } from "./UpcomingCard";

/**
 * The home page's Bento grid (ADR-024). At lg (4 columns):
 *
 *   [ hero 2×2        ][ keyboard 2×2      ]
 *   [ AI engineering, the full row         ]
 *   [ hiring path     ][ project path      ]
 *   [ featured project ][ featured project ]   under a heading of their own (P6-T7)
 *   [ demo            ][ posts             ]
 *
 * Until a project is featured in the admin panel, one "In progress" card stands in for them, in a row with demo and
 * posts. The demo card leads to the first project with a live demo (P6-T11), and is "In progress" without one.
 *
 * At md (2 columns) every 2-wide card fills the row and demo + posts share one; on phones it is one column in this
 * same order, which is also the reading and Tab order.
 */
export function HomeBento({
  name,
  resume,
  projects,
}: {
  name: string;
  resume: Resume;
  projects: Project[];
}) {
  const t = useTranslations("home");
  const featured = projects.filter((project) => project.isFeatured);
  const withDemo = projects.find((project) => isLiveDemo(project.demoKey));
  const lastRow = (columns: 1 | 2) => (
    <>
      {withDemo ? (
        <DemoCard project={withDemo} columns={columns} />
      ) : (
        <UpcomingCard
          id="home-demo"
          columns={columns}
          title={t("demo.title")}
          body={t("demo.body")}
        />
      )}
      <UpcomingCard
        id="home-posts"
        columns={columns}
        title={t("posts.title")}
        body={t("posts.body")}
      />
    </>
  );

  return (
    <>
      <BentoGrid>
        <HeroCard
          name={name}
          headline={resume.basics.headline}
          pitch={t("hero.pitch")}
          status={t("hero.status")}
        />
        <StackCard keycaps={buildKeycaps(resume)} />
        <AiCard />
        <PathCard
          id="home-hiring"
          eyebrow={t("hiring.eyebrow")}
          title={t("hiring.title")}
          body={t("hiring.body")}
        >
          <ButtonLink href="/resume">{t("hiring.resume")}</ButtonLink>
          <ButtonLink href="/decisions" variant="ghost">
            {t("hiring.decisions")}
          </ButtonLink>
        </PathCard>
        <PathCard
          id="home-project"
          eyebrow={t("project.eyebrow")}
          title={t("project.title")}
          body={t("project.body")}
        >
          {/* ?type=project preselects the request type on the contact form (P9-T1). */}
          <ButtonLink href={{ pathname: "/contact", query: { type: "project" } }}>
            {t("project.contact")}
          </ButtonLink>
          <ButtonLink href="/services" variant="ghost">
            {t("project.services")}
          </ButtonLink>
        </PathCard>
        {featured.length === 0 && (
          <>
            <UpcomingCard
              id="home-projects"
              columns={2}
              title={t("projects.title")}
              body={t("projects.body")}
            />
            {lastRow(1)}
          </>
        )}
      </BentoGrid>
      {featured.length > 0 && (
        <>
          <FeaturedProjects projects={featured} className="mt-14" />
          <BentoGrid className="mt-4">{lastRow(2)}</BentoGrid>
        </>
      )}
    </>
  );
}
