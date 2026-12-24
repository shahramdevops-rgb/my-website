import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { hasLocale } from "next-intl";
import { getTranslations } from "next-intl/server";
import { BackLink } from "@/components/admin/BackLink";
import { ProjectForm } from "@/components/admin/projects/ProjectForm";
import { SectionHeader } from "@/components/ui/SectionHeader";
import { caseStudyTemplate, newProjectValues, translationValues } from "@/lib/admin/projects";
import { adminLocale, getAdminProject, getTechOptions, setupAdminLocale } from "@/lib/admin/server";
import { type Locale, locales } from "@/lib/i18n/config";

export async function generateMetadata({
  searchParams,
}: PageProps<"/admin/projects/new">): Promise<Metadata> {
  const locale = await adminLocale();
  const t = await getTranslations({ locale, namespace: "admin.projects.new" });
  return { title: t(`title.${languageOf((await searchParams).lang, locale)}`) };
}

/**
 * `/admin/projects/new?lang=fa|en`: a new project, written in `lang`. With `&from=<id>` it becomes the translation
 * of that project and starts with its facts.
 */
export default async function NewProjectPage({ searchParams }: PageProps<"/admin/projects/new">) {
  const locale = await setupAdminLocale();
  const { lang, from } = await searchParams;
  const language = languageOf(lang, locale);

  const [t, template, techOptions, original] = await Promise.all([
    getTranslations("admin.projects"),
    templateFor(language),
    getTechOptions(locale),
    typeof from === "string" ? getAdminProject(from) : null,
  ]);
  // The original was deleted, or it already is in this language.
  if (from !== undefined && (!original || original.language === language)) notFound();

  return (
    <div className="max-w-4xl">
      <BackLink href="/admin/projects">{t("back")}</BackLink>
      <SectionHeader
        as="h1"
        title={
          original
            ? t(`new.translationTitle.${language}`, { title: original.title })
            : t(`new.title.${language}`)
        }
        description={original ? t("new.translationDescription") : undefined}
      />
      <ProjectForm
        target={{ kind: "create", translationGroup: original?.translationGroup ?? null }}
        language={language}
        initial={original ? translationValues(original, template) : newProjectValues(template)}
        techOptions={techOptions}
      />
    </div>
  );
}

function languageOf(lang: string | string[] | undefined, fallback: Locale): Locale {
  return hasLocale(locales, lang) ? lang : fallback;
}

/** The case-study headings in the project's language, which need not be the panel's. */
async function templateFor(language: Locale): Promise<string> {
  const t = await getTranslations({ locale: language, namespace: "admin.projects.template" });
  return caseStudyTemplate([
    t("problem"),
    t("architecture"),
    t("decisions"),
    t("results"),
    t("wentWrong"),
  ]);
}
