import { useTranslations } from "next-intl";
import { BentoGrid } from "@/components/ui/BentoGrid";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { SectionHeader } from "@/components/ui/SectionHeader";
import type { Project } from "@/lib/projects/get-projects";
import { ProjectCard } from "./ProjectCard";

const headingId = "home-projects";

/** Home's featured projects, two to a row; one without a partner takes the whole row. */
export function FeaturedProjects({
  projects,
  className,
}: {
  projects: Project[];
  className?: string;
}) {
  const t = useTranslations();

  return (
    <section aria-labelledby={headingId} className={className}>
      <SectionHeader
        id={headingId}
        title={t("home.projects.title")}
        action={
          <ButtonLink href="/projects" variant="link">
            {t("projects.all")}
          </ButtonLink>
        }
      />
      <BentoGrid className="mt-6">
        {projects.map((project, index) => (
          <ProjectCard
            key={project.slug}
            project={project}
            heading="h3"
            columns={index === projects.length - 1 && index % 2 === 0 ? 4 : 2}
          />
        ))}
      </BentoGrid>
    </section>
  );
}
