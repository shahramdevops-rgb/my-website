"use client";

import { useTranslations } from "next-intl";
import { Button } from "@/components/ui/Button";
import type { ProjectFormValues } from "@/lib/admin/projects";
import { FieldGroup } from "./FieldGroup";
import { ImageUpload } from "./ImageUpload";

type Cover = ProjectFormValues["cover"];

type CoverFieldProps = {
  value: Cover;
  error?: string;
  onChange: (value: Cover) => void;
};

/** The cover: the form keeps only the id of the uploaded image, and its address to show it. */
export function CoverField({ value, error, onChange }: CoverFieldProps) {
  const t = useTranslations("admin.projects.form");

  return (
    <FieldGroup legend={t("cover")} hint={t("imageRules")} error={error}>
      <div className="flex flex-col gap-5">
        {value && (
          <div className="flex flex-wrap items-end gap-4">
            {/* Not next/image: the panel shows the file exactly as it was stored, from /media on the API. */}
            {/* eslint-disable-next-line @next/next/no-img-element */}
            <img
              src={value.url}
              alt={t("coverPreview")}
              className="max-h-48 max-w-full rounded-xl border border-border bg-surface-2 object-contain"
            />
            <div className="flex flex-col items-start gap-2">
              <Button variant="ghost" onClick={() => onChange(null)}>
                {t("coverRemove")}
              </Button>
              <p className="text-sm text-muted">{t("coverReplaceHint")}</p>
            </div>
          </div>
        )}
        <ImageUpload
          name="cover"
          fileLabel={t("coverFile")}
          altHint={t("coverAltHint")}
          submitLabel={t("coverUpload")}
          onUploaded={({ id, url }) => onChange({ id, url })}
        />
      </div>
    </FieldGroup>
  );
}
