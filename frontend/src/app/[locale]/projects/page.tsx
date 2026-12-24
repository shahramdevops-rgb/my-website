import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { connection } from "next/server";
import { hasLocale } from "next-intl";
import { getTranslations, setRequestLocale } from "next-intl/server";
import { ProjectCard } from "@/components/projects/ProjectCard";
import { Alert } from "@/components/ui/Alert";
import { BentoGrid } from "@/components/ui/BentoGrid";
import { SectionHeader } from "@/components/ui/SectionHeader";
import { locales } from "@/lib/i18n/config";
import { getProjects } from "@/lib/projects/get-projects";
import { showcaseSpan } from "@/lib/projects/showcase";
import { getSiteInfo } from "@/lib/site/get-site-info";
import { cn } from "@/lib/ui/cn";

export async function generateMetadata({
  params,
}: PageProps<"/[locale]/projects">): Promise<Metadata> {
  const { locale } = await params;
  if (!hasLocale(locales, locale)) notFound();

  await connection();
  const [site, t] = await Promise.all([
    getSiteInfo(),
    getTranslations({ locale, namespace: "projects" }),
  ]);
  return { title: t("meta.title", { name: site.name[locale] }), description: t("lead") };
}

/** The portfolio (P6-T7): every project of this language, the first one large. */
export default async function ProjectsPage({ params }: PageProps<"/[locale]/projects">) {
  const { locale } = await params;
  if (!hasLocale(locales, locale)) notFound();
  setRequestLocale(locale);

  await connection();
  const [projects, t] = await Promise.all([
    getProjects(locale),
    getTranslations({ locale, namespace: "projects" }),
  ]);

  return (
    <div className="mx-auto max-w-6xl px-4 py-10 md:py-16">
      <SectionHeader as="h1" title={t("title")} description={t("lead")} />
      {projects.length === 0 ? (
        <Alert className="mt-12">{t("none")}</Alert>
      ) : (
        <BentoGrid columns={5} className="mt-12">
          {projects.map((project, index) => (
            <ProjectCard
              key={project.slug}
              project={project}
              heading="h2"
              lead={index === 0}
              className={cn(...showcaseSpan(index, projects.length))}
            />
          ))}
        </BentoGrid>
      )}
    </div>
  );
}
