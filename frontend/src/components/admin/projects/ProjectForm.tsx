"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import {
  type ChangeEvent,
  type ReactNode,
  useEffect,
  useId,
  useRef,
  useState,
  useTransition,
} from "react";
import { flushSync } from "react-dom";
import { useToast } from "@/components/admin/Toaster";
import { Alert } from "@/components/ui/Alert";
import { Button } from "@/components/ui/Button";
import { buttonClassName } from "@/components/ui/button-styles";
import { Checkbox } from "@/components/ui/Checkbox";
import { FormField } from "@/components/ui/FormField";
import { type ApiFailure, sendToApi } from "@/lib/admin/api-failure";
import { setFlash } from "@/lib/admin/flash";
import { insertMarkdownImage } from "@/lib/admin/markdown-image";
import {
  demoKeys,
  type ProjectFields,
  type ProjectFormValues,
  projectLimits,
  projectStatuses,
  type TechOption,
  toProjectFields,
} from "@/lib/admin/projects";
import { slugMaxLength, suggestSlug } from "@/lib/admin/slug";
import type { MediaFile } from "@/lib/admin/upload-image";
import { browserApi } from "@/lib/api/browser";
import { type Locale, textDirection } from "@/lib/i18n/config";
import { CoverField } from "./CoverField";
import { FieldGroup } from "./FieldGroup";
import { ImageUpload } from "./ImageUpload";
import { TechStackField } from "./TechStackField";

/** What saving means: change `id`, or create one — new, or as a translation of an existing project. */
export type ProjectFormTarget =
  { kind: "edit"; id: string } | { kind: "create"; translationGroup: string | null };

type ProjectFormProps = {
  target: ProjectFormTarget;
  /** The project's language: fixed once it exists, so it is chosen before the form opens. */
  language: Locale;
  initial: ProjectFormValues;
  techOptions: TechOption[];
};

/**
 * The project form, for new and existing projects. Unlike the login form its fields are controlled (React state
 * holds every value) and it doesn't use a form action: React empties an action's form after each attempt, and a
 * failed save must never cost the admin a long text. All rules live in the API; the form shows what it answers.
 */
export function ProjectForm({ target, language, initial, techOptions }: ProjectFormProps) {
  const t = useTranslations("admin.projects");
  const tFailures = useTranslations("admin.failures");
  const tFieldErrors = useTranslations("admin.fieldErrors");
  const tStatus = useTranslations("ui.badge");
  const router = useRouter();
  const toast = useToast();
  const formRef = useRef<HTMLFormElement>(null);
  const bodyRef = useRef<HTMLTextAreaElement>(null);

  const [values, setValues] = useState(initial);
  // The slug follows the title until it is typed by hand; an existing address never changes by itself.
  const [slugFollowsTitle, setSlugFollowsTitle] = useState(initial.slug === "");
  const [failure, setFailure] = useState<ApiFailure | null>(null);
  const [saving, startSaving] = useTransition();

  // After a failed save the focus goes to the first field to correct; the screen reader reads its error with it.
  useEffect(() => {
    if (failure?.kind !== "invalid") return;
    formRef.current?.querySelector<HTMLElement>('[aria-invalid="true"], [data-invalid]')?.focus();
  }, [failure]);

  function set(change: Partial<ProjectFormValues>) {
    setValues((current) => ({ ...current, ...change }));
  }

  function setTitle(title: string) {
    set(slugFollowsTitle ? { title, slug: suggestSlug(title) } : { title });
  }

  /** Puts an uploaded image into the case study, where the cursor was, and goes on from there. */
  function insertImage(image: MediaFile, altText: string) {
    const body = bodyRef.current;
    if (!body) return;
    // The field's own text, not `values`: this runs after the upload, and the text may have changed in the meantime.
    const inserted = insertMarkdownImage(body.value, body.selectionEnd, {
      altText,
      url: image.url,
    });
    // At once, so that the text is in the field before the cursor is set.
    flushSync(() => set({ bodyMarkdown: inserted.text }));
    body.focus();
    body.setSelectionRange(inserted.position, inserted.position);
  }

  /** The text of a field's error. The keys are the API's field names, which are the command's properties. */
  function errorOf(field: keyof ProjectFields): string | undefined {
    const key = failure?.fields[field];
    return key && tFieldErrors(key);
  }

  function save() {
    if (saving) return;
    const fields = toProjectFields(values);

    startSaving(async () => {
      const outcome =
        target.kind === "edit"
          ? await sendToApi(() =>
              browserApi.PUT("/api/admin/projects/{id}", {
                params: { path: { id: target.id } },
                body: fields,
              }),
            )
          : await sendToApi(() =>
              browserApi.POST("/api/admin/projects", {
                body: { ...fields, language, translationGroup: target.translationGroup },
              }),
            );

      if (!outcome.ok) {
        setFailure(outcome.failure);
        return;
      }

      setFailure(null);
      if (target.kind === "create" && outcome.data) {
        setFlash("projectCreated");
        // replace, not push: going back to the empty form and saving again would create a second project.
        router.replace(`/admin/projects/${outcome.data.id}`);
      } else {
        toast(t("saved"));
        router.refresh();
      }
    });
  }

  const text = { lang: language, dir: textDirection(language) };
  const url = {
    type: "url",
    dir: "ltr",
    maxLength: projectLimits.url,
    placeholder: "https://",
  } as const;
  const archived = values.status === "archived";

  return (
    <form
      ref={formRef}
      // The browser's own checks are off: one set of rules (the API's), one language for its messages.
      noValidate
      onSubmit={(event) => {
        event.preventDefault();
        save();
      }}
      className="mt-8 flex flex-col gap-6"
    >
      <FormSection title={t("form.text")}>
        <FormField
          label={t("form.titleLabel")}
          name="title"
          required
          maxLength={projectLimits.title}
          value={values.title}
          onChange={(event) => setTitle(event.target.value)}
          error={errorOf("title")}
          {...text}
        />
        <FormField
          label={t("form.slug")}
          name="slug"
          required
          maxLength={slugMaxLength}
          hint={t(target.kind === "edit" ? "form.slugEditHint" : "form.slugHint")}
          value={values.slug}
          onChange={(event) => {
            // Emptied again: back to following the title.
            setSlugFollowsTitle(event.target.value === "" && target.kind === "create");
            set({ slug: event.target.value });
          }}
          error={errorOf("slug")}
          dir="ltr"
          className="font-mono"
          autoCapitalize="none"
          spellCheck={false}
        />
        <FormField
          multiline
          label={t("form.summary")}
          name="summary"
          required
          rows={3}
          maxLength={projectLimits.summary}
          hint={t("form.summaryHint")}
          value={values.summary}
          onChange={(event) => set({ summary: event.target.value })}
          error={errorOf("summary")}
          {...text}
        />
        <FormField
          multiline
          ref={bodyRef}
          label={t("form.body")}
          name="bodyMarkdown"
          rows={20}
          hint={t("form.bodyHint")}
          value={values.bodyMarkdown}
          onChange={(event) => set({ bodyMarkdown: event.target.value })}
          error={errorOf("bodyMarkdown")}
          // Markdown reads better in monospace, but JetBrains Mono has no Persian letters.
          className={language === "fa" ? "leading-7" : "font-mono text-sm leading-7"}
          {...text}
        />
        <FieldGroup legend={t("form.bodyImage")} hint={t("form.imageRules")}>
          <div className="flex flex-col gap-5">
            <ImageUpload
              name="bodyImage"
              fileLabel={t("form.bodyImageFile")}
              altHint={t("form.bodyImageAltHint")}
              submitLabel={t("form.bodyImageInsert")}
              onUploaded={insertImage}
            />
          </div>
        </FieldGroup>
      </FormSection>

      <FormSection title={t("form.display")}>
        <div className="grid gap-5 sm:grid-cols-3">
          <FormField
            label={t("form.status")}
            name="status"
            options={projectStatuses.map((status) => ({ value: status, label: tStatus(status) }))}
            value={values.status}
            onChange={(event: ChangeEvent<HTMLSelectElement>) => {
              const status = projectStatuses.find((known) => known === event.target.value);
              if (status) set({ status });
            }}
            error={errorOf("status")}
          />
          <FormField
            label={t("form.startedOn")}
            name="startedOn"
            type="date"
            max="9999-12-31"
            value={values.startedOn}
            onChange={(event) => set({ startedOn: event.target.value })}
            error={errorOf("startedOn")}
          />
          <FormField
            label={t("form.finishedOn")}
            name="finishedOn"
            type="date"
            max="9999-12-31"
            hint={t("form.finishedOnHint")}
            value={values.finishedOn}
            onChange={(event) => set({ finishedOn: event.target.value })}
            error={errorOf("finishedOn")}
          />
        </div>
        <Checkbox
          name="isFeatured"
          label={t("form.featured")}
          hint={archived ? t("form.featuredArchived") : undefined}
          disabled={archived}
          checked={values.isFeatured && !archived}
          onChange={(event) => set({ isFeatured: event.target.checked })}
        />
      </FormSection>

      <FormSection>
        <TechStackField
          options={techOptions}
          value={values.techStack}
          onChange={(techStack) => set({ techStack })}
          error={errorOf("techStack")}
        />
      </FormSection>

      <FormSection title={t("form.links")}>
        <div className="grid gap-5 sm:grid-cols-2">
          <FormField
            label={t("form.liveUrl")}
            name="liveUrl"
            value={values.liveUrl}
            onChange={(event) => set({ liveUrl: event.target.value })}
            error={errorOf("liveUrl")}
            {...url}
          />
          <FormField
            label={t("form.sourceUrl")}
            name="sourceUrl"
            value={values.sourceUrl}
            onChange={(event) => set({ sourceUrl: event.target.value })}
            error={errorOf("sourceUrl")}
            {...url}
          />
          <FormField
            label={t("form.healthUrl")}
            name="healthUrl"
            hint={t("form.healthUrlHint")}
            value={values.healthUrl}
            onChange={(event) => set({ healthUrl: event.target.value })}
            error={errorOf("healthUrl")}
            {...url}
          />
          <FormField
            label={t("form.demo")}
            name="demoKey"
            options={[
              { value: "", label: t("form.demoNone") },
              ...demoKeys.map((key) => ({ value: key, label: t(`form.demos.${key}`) })),
            ]}
            value={values.demoKey}
            onChange={(event: ChangeEvent<HTMLSelectElement>) =>
              set({ demoKey: demoKeys.find((known) => known === event.target.value) ?? "" })
            }
            error={errorOf("demoKey")}
          />
        </div>
      </FormSection>

      <FormSection>
        <CoverField
          value={values.cover}
          onChange={(cover) => set({ cover })}
          error={errorOf("coverImageId")}
        />
      </FormSection>

      {/* Beside the button that was pressed: at the top of a long form nobody would see it. */}
      {failure && <Alert variant="danger">{tFailures(failure.kind)}</Alert>}

      <div className="flex flex-wrap items-center gap-3">
        <Button type="submit" disabled={saving}>
          {saving ? t("form.saving") : t(target.kind === "edit" ? "form.save" : "form.create")}
        </Button>
        <Link href="/admin/projects" className={buttonClassName("ghost")}>
          {t("form.cancel")}
        </Link>
      </div>
    </form>
  );
}

/** One card of the form. Without a title when its only field already has one (the legend of a FieldGroup). */
function FormSection({ title, children }: { title?: string; children: ReactNode }) {
  const id = useId();
  const card = "flex flex-col gap-5 rounded-2xl border border-border bg-surface p-4 sm:p-6";

  if (!title) return <div className={card}>{children}</div>;
  return (
    <section aria-labelledby={id} className={card}>
      <h2 id={id} className="text-lg font-bold text-text">
        {title}
      </h2>
      {children}
    </section>
  );
}
