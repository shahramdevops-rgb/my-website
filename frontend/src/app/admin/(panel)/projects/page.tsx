import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { ProjectList } from "@/components/admin/projects/ProjectList";
import { SectionHeader } from "@/components/ui/SectionHeader";
import type { ProjectListItem, ProjectRow } from "@/lib/admin/projects";
import { adminLocale, getAdminProjects, setupAdminLocale } from "@/lib/admin/server";
import { formatDateTime } from "@/lib/format/date";
import { type Locale, locales } from "@/lib/i18n/config";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations({ locale: await adminLocale(), namespace: "admin.projects" });
  return { title: t("title") };
}

/** `/admin/projects`: one ordered list per language, because each language's page has its own order. */
export default async function AdminProjectsPage() {
  const locale = await setupAdminLocale();
  const [t, projects] = await Promise.all([getTranslations("admin.projects"), getAdminProjects()]);
  const rows = toRows(projects, locale);
  // The panel's own language first.
  const languages = [...locales].sort((a, b) => Number(b === locale) - Number(a === locale));

  return (
    <div className="max-w-5xl">
      <SectionHeader as="h1" title={t("title")} description={t("description")} />
      <div className="mt-8 flex flex-col gap-10">
        {languages.map((language) => (
          <ProjectList
            key={language}
            language={language}
            projects={rows.filter((row) => row.language === language)}
          />
        ))}
      </div>
    </div>
  );
}

function toRows(projects: ProjectListItem[], locale: Locale): ProjectRow[] {
  return projects.map((project) => ({
    ...project,
    translationId:
      projects.find(
        (other) =>
          other.translationGroup === project.translationGroup &&
          other.language !== project.language,
      )?.id ?? null,
    updatedText: formatDateTime(project.updatedAt, locale),
  }));
}
