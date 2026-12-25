import type { Metadata } from "next";
import { notFound, redirect } from "next/navigation";
import { connection } from "next/server";
import { hasLocale } from "next-intl";
import { getTranslations, setRequestLocale } from "next-intl/server";
import { RichText } from "@/components/content/RichText";
import { DemoSection } from "@/components/demos/DemoSection";
import { CoverImage } from "@/components/projects/CoverImage";
import { LiveStatus } from "@/components/projects/LiveStatus";
import { ProjectFacts } from "@/components/projects/ProjectFacts";
import { SystemMap } from "@/components/projects/SystemMap";
import { BackLink } from "@/components/ui/BackLink";
import { Badge } from "@/components/ui/Badge";
import { isLiveDemo } from "@/lib/demos/live-demos";
import { type Locale, locales } from "@/lib/i18n/config";
import { otherLocale } from "@/lib/i18n/locale-cookie";
import { getPathname } from "@/lib/i18n/navigation";
import { getProject } from "@/lib/projects/get-projects";
import { getSiteInfo } from "@/lib/site/get-site-info";

/**
 * The language switcher keeps the path, but a translation has a slug of its own and may not exist at all. So a slug
 * this language doesn't know, but the other one does, leads to the translation, or to the list when there is none.
 * Anything else is a 404. Temporary redirects: the translation may be written tomorrow.
 */
async function redirectOrNotFound(locale: Locale, slug: string): Promise<never> {
  const original = await getProject(otherLocale(locale), slug);
  if (!original) notFound();

  const translation = original.translations.find((other) => other.language === locale);
  redirect(
    getPathname({ locale, href: translation ? `/projects/${translation.slug}` : "/projects" }),
  );
}

export async function generateMetadata({
  params,
}: PageProps<"/[locale]/projects/[slug]">): Promise<Metadata> {
  const { locale, slug } = await params;
  if (!hasLocale(locales, locale)) notFound();

  await connection();
  const [site, project, t] = await Promise.all([
    getSiteInfo(),
    getProject(locale, slug),
    getTranslations({ locale, namespace: "projects" }),
  ]);
  if (!project) return redirectOrNotFound(locale, slug);

  return {
    title: t("meta.projectTitle", { title: project.title, name: site.name[locale] }),
    description: project.summary,
  };
}

/** One project's case study (P6-T7): the facts in a side column, the text beside it. */
export default async function ProjectPage({ params }: PageProps<"/[locale]/projects/[slug]">) {
  const { locale, slug } = await params;
  if (!hasLocale(locales, locale)) notFound();
  setRequestLocale(locale);

  await connection();
  const [project, t] = await Promise.all([
    getProject(locale, slug),
    getTranslations({ locale, namespace: "projects" }),
  ]);
  if (!project) return redirectOrNotFound(locale, slug);

  return (
    <article className="mx-auto max-w-6xl px-4 py-10 md:py-16">
      <BackLink href={getPathname({ locale, href: "/projects" })}>{t("all")}</BackLink>
      <header>
        <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
          <h1 className="text-3xl font-bold text-text md:text-4xl">{project.title}</h1>
          <Badge status={project.status} />
          {project.liveCheck && <LiveStatus check={project.liveCheck} />}
        </div>
        <p className="mt-3 max-w-3xl text-lg text-muted">{project.summary}</p>
      </header>

      {project.cover && (
        <CoverImage
          cover={project.cover}
          first
          className="mt-8 max-h-[28rem] rounded-2xl border border-border"
        />
      )}

      <div className="mt-10 grid gap-10 lg:grid-cols-[17rem_minmax(0,1fr)] lg:gap-14">
        <ProjectFacts project={project} />
        <div className="flex min-w-0 flex-col gap-10">
          <SystemMap tech={project.techStack} title={project.title} />
          {isLiveDemo(project.demoKey) && <DemoSection demo={project.demoKey} />}
          {project.bodyHtml && <RichText html={project.bodyHtml} />}
        </div>
      </div>
    </article>
  );
}
