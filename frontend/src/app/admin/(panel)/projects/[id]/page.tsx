import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { getTranslations } from "next-intl/server";
import { BackLink } from "@/components/admin/BackLink";
import { ProjectForm } from "@/components/admin/projects/ProjectForm";
import { SectionHeader } from "@/components/ui/SectionHeader";
import { projectValues } from "@/lib/admin/projects";
import { adminLocale, getAdminProject, getTechOptions, setupAdminLocale } from "@/lib/admin/server";
import { formatDateTime } from "@/lib/format/date";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations({
    locale: await adminLocale(),
    namespace: "admin.projects.edit",
  });
  return { title: t("title") };
}

/** `/admin/projects/{id}`: edit one project. */
export default async function EditProjectPage({ params }: PageProps<"/admin/projects/[id]">) {
  const locale = await setupAdminLocale();
  const { id } = await params;
  const [t, techOptions, project] = await Promise.all([
    getTranslations("admin.projects"),
    getTechOptions(locale),
    getAdminProject(id),
  ]);
  if (!project) notFound();

  return (
    <div className="max-w-4xl">
      <BackLink href="/admin/projects">{t("back")}</BackLink>
      <SectionHeader
        as="h1"
        title={t("edit.title")}
        description={t(`edit.description.${project.language}`, {
          date: formatDateTime(project.updatedAt, locale),
        })}
      />
      {/* The key makes another project's page a new form; without it React would keep the old one's text. */}
      <ProjectForm
        key={project.id}
        target={{ kind: "edit", id: project.id }}
        language={project.language}
        initial={projectValues(project)}
        techOptions={techOptions}
      />
    </div>
  );
}
