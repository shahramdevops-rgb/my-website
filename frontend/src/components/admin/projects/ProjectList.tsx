"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { startTransition, useId, useOptimistic, useRef, useState } from "react";
import { useToast } from "@/components/admin/Toaster";
import { Badge } from "@/components/ui/Badge";
import { buttonClassName } from "@/components/ui/button-styles";
import { type ApiOutcome, sendToApi } from "@/lib/admin/api-failure";
import { moveItem, type ProjectRow } from "@/lib/admin/projects";
import { browserApi } from "@/lib/api/browser";
import { type Locale, textDirection } from "@/lib/i18n/config";
import { otherLocale } from "@/lib/i18n/locale-cookie";
import { cn } from "@/lib/ui/cn";
import { DeleteProjectDialog } from "./DeleteProjectDialog";

const iconButton =
  "inline-flex size-10 items-center justify-center rounded-full border border-border text-text hover:bg-surface-2 aria-disabled:cursor-not-allowed aria-disabled:opacity-40 aria-disabled:hover:bg-transparent";

/**
 * The projects of one language in their public order: move, feature, delete, open. Every change shows at once and
 * is sent in the background (useOptimistic): the assumed list lives as long as the transition. Then the page's
 * data is read again from the API, so a refused change jumps back by itself.
 */
export function ProjectList({ language, projects }: { language: Locale; projects: ProjectRow[] }) {
  const t = useTranslations("admin.projects");
  const tFailures = useTranslations("admin.failures");
  const router = useRouter();
  const toast = useToast();
  const headingId = useId();
  const headingRef = useRef<HTMLHeadingElement>(null);

  const [rows, showRows] = useOptimistic(projects);
  const queue = useRef<Promise<unknown>>(Promise.resolve());
  const [deleting, setDeleting] = useState<ProjectRow | null>(null);
  const [announcement, setAnnouncement] = useState("");

  function change(
    next: ProjectRow[],
    send: () => Promise<ApiOutcome<unknown>>,
    onSaved?: () => void,
  ) {
    startTransition(async () => {
      showRows(next);
      // One request after the other: two orders on their way at once could arrive the wrong way round. (send()
      // never rejects, so a failed change doesn't stop the ones behind it.)
      const turn = queue.current.then(send);
      queue.current = turn;
      const outcome = await turn;
      if (outcome.ok) onSaved?.();
      else toast(tFailures(outcome.failure.kind), "danger");
      router.refresh();
    });
  }

  function move(index: number, offset: number) {
    const project = rows[index];
    const target = index + offset;
    if (!project || target < 0 || target >= rows.length) return;

    const next = moveItem(rows, index, offset);
    change(
      next,
      () =>
        sendToApi(() =>
          browserApi.PUT("/api/admin/projects/order", {
            body: { language, ids: next.map((row) => row.id) },
          }),
        ),
      () =>
        setAnnouncement(
          t("list.moved", { title: project.title, position: target + 1, total: next.length }),
        ),
    );
  }

  function toggleFeatured(project: ProjectRow) {
    const isFeatured = !project.isFeatured;
    change(
      rows.map((row) => (row.id === project.id ? { ...row, isFeatured } : row)),
      () =>
        sendToApi(() =>
          browserApi.PUT("/api/admin/projects/{id}/featured", {
            params: { path: { id: project.id } },
            body: { isFeatured },
          }),
        ),
    );
  }

  function remove(project: ProjectRow) {
    change(
      rows.filter((row) => row.id !== project.id),
      () =>
        sendToApi(() =>
          browserApi.DELETE("/api/admin/projects/{id}", { params: { path: { id: project.id } } }),
        ),
      () => toast(t("deleted")),
    );
    // The button that opened the dialog is gone with its row; without this the focus would fall back to the page.
    headingRef.current?.focus();
  }

  return (
    <section aria-labelledby={headingId}>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2
          ref={headingRef}
          id={headingId}
          tabIndex={-1}
          className="text-xl font-bold text-text focus:outline-none"
        >
          {t(`list.language.${language}`)}
        </h2>
        <Link href={`/admin/projects/new?lang=${language}`} className={buttonClassName("ghost")}>
          {t(`list.new.${language}`)}
        </Link>
      </div>

      {/* Moving a row changes nothing a screen reader would notice: say the new place. */}
      <p role="status" className="sr-only">
        {announcement}
      </p>

      {rows.length === 0 ? (
        <p className="mt-4 rounded-2xl border border-dashed border-border p-6 text-sm text-muted">
          {t("list.empty")}
        </p>
      ) : (
        <ol aria-labelledby={headingId} className="mt-4 flex flex-col gap-3">
          {rows.map((project, index) => (
            <li
              key={project.id}
              className="flex flex-col gap-4 rounded-2xl border border-border bg-surface p-4 sm:flex-row sm:items-center"
            >
              <div className="min-w-0 flex-1">
                <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
                  <Link
                    href={`/admin/projects/${project.id}`}
                    lang={language}
                    dir={textDirection(language)}
                    className="font-medium text-text underline-offset-4 hover:underline"
                  >
                    {project.title}
                  </Link>
                  <Badge status={project.status} />
                </div>
                <p className="mt-1 flex flex-wrap gap-x-3 text-sm text-muted">
                  <span dir="ltr" className="break-all font-mono text-xs leading-5">
                    {project.slug}
                  </span>
                  <span>{t("list.updated", { date: project.updatedText })}</span>
                </p>
                <p className="mt-1 text-sm">
                  <TranslationLink project={project} />
                </p>
              </div>

              <div className="flex flex-wrap items-center gap-2">
                <FeaturedToggle project={project} onToggle={() => toggleFeatured(project)} />
                {/* aria-disabled, not disabled: a button that gets disabled under the finger (the row reached the
                    top) would drop the keyboard focus. move() ignores the press. */}
                <button
                  type="button"
                  aria-disabled={index === 0}
                  aria-label={t("list.moveUp", { title: project.title })}
                  onClick={() => move(index, -1)}
                  className={iconButton}
                >
                  <Icon path="M12 19V5M6 11l6-6 6 6" />
                </button>
                <button
                  type="button"
                  aria-disabled={index === rows.length - 1}
                  aria-label={t("list.moveDown", { title: project.title })}
                  onClick={() => move(index, 1)}
                  className={iconButton}
                >
                  <Icon path="M12 5v14M6 13l6 6 6-6" />
                </button>
                <button
                  type="button"
                  aria-label={t("list.delete", { title: project.title })}
                  onClick={() => setDeleting(project)}
                  className={cn(iconButton, "hover:text-danger")}
                >
                  <Icon path="M5 7h14M10 7V4h4v3M7 7l1 13h8l1-13" />
                </button>
              </div>
            </li>
          ))}
        </ol>
      )}

      {deleting && (
        <DeleteProjectDialog
          title={deleting.title}
          onClose={(confirmed) => {
            setDeleting(null);
            if (confirmed) remove(deleting);
          }}
        />
      )}
    </section>
  );
}

/** To the same project in the other language, or to a form that starts from this one. */
function TranslationLink({ project }: { project: ProjectRow }) {
  const t = useTranslations("admin.projects.list");
  const other = otherLocale(project.language);

  return project.translationId ? (
    <Link href={`/admin/projects/${project.translationId}`} className={buttonClassName("link")}>
      {t(`editTranslation.${other}`)}
    </Link>
  ) : (
    <Link
      href={`/admin/projects/new?lang=${other}&from=${project.id}`}
      className={buttonClassName("link")}
    >
      {t(`addTranslation.${other}`)}
    </Link>
  );
}

function FeaturedToggle({ project, onToggle }: { project: ProjectRow; onToggle: () => void }) {
  const t = useTranslations("admin.projects.list");
  // The API refuses it too; here the star just says so.
  const archived = project.status === "archived";

  return (
    <button
      type="button"
      aria-pressed={project.isFeatured}
      aria-label={t("feature", { title: project.title })}
      disabled={archived}
      title={archived ? t("archivedNotFeatured") : undefined}
      onClick={onToggle}
      className="inline-flex h-10 items-center gap-2 rounded-full border border-border px-4 text-sm text-muted hover:bg-surface-2 disabled:cursor-not-allowed disabled:opacity-50 aria-pressed:border-accent aria-pressed:text-accent"
    >
      <Icon
        path="m12 4 2.5 5.1 5.6.8-4 4 .9 5.6-5-2.7-5 2.7.9-5.6-4-4 5.6-.8z"
        filled={project.isFeatured}
      />
      {t(project.isFeatured ? "featured" : "notFeatured")}
    </button>
  );
}

function Icon({ path, filled = false }: { path: string; filled?: boolean }) {
  return (
    <svg
      viewBox="0 0 24 24"
      aria-hidden="true"
      className="size-4"
      fill={filled ? "currentColor" : "none"}
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      <path d={path} />
    </svg>
  );
}
