"use client";

import { useTranslations } from "next-intl";
import { useRef, useState, useTransition } from "react";
import { Button } from "@/components/ui/Button";
import { FormField } from "@/components/ui/FormField";
import type { FailureKind } from "@/lib/admin/api-failure";
import type { ProjectFormValues } from "@/lib/admin/projects";
import { altTextMaxLength, imageTypes, uploadImage } from "@/lib/admin/upload-image";
import { FieldGroup } from "./FieldGroup";

type Cover = ProjectFormValues["cover"];

type CoverFieldProps = {
  value: Cover;
  error?: string;
  onChange: (value: Cover) => void;
};

/**
 * Uploads the cover on its own, before the project is saved: the API stores the image and the form only keeps its
 * id. That way a rejected image is known at once, and saving the text never waits for a file. (An uploaded image
 * whose project is never saved stays in the storage, unused.)
 */
export function CoverField({ value, error, onChange }: CoverFieldProps) {
  const t = useTranslations("admin.projects.form");
  const tFailures = useTranslations("admin.failures");
  const fileInput = useRef<HTMLInputElement>(null);
  const [file, setFile] = useState<File | null>(null);
  const [altText, setAltText] = useState("");
  const [failure, setFailure] = useState<FailureKind | null>(null);
  const [uploading, startUpload] = useTransition();

  function upload() {
    if (!file || uploading) return;
    startUpload(async () => {
      const outcome = await uploadImage(file, altText);
      if (!outcome.ok || !outcome.data) {
        setFailure(outcome.ok ? "unavailable" : outcome.failure.kind);
        return;
      }
      setFailure(null);
      setFile(null);
      setAltText("");
      // A file input can't be controlled by React; only the browser may set its value, except to empty.
      if (fileInput.current) fileInput.current.value = "";
      onChange({ id: outcome.data.id, url: outcome.data.url });
    });
  }

  return (
    <FieldGroup legend={t("cover")} hint={t("coverHint")} error={error}>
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
        <FormField
          ref={fileInput}
          label={t("coverFile")}
          name="cover"
          type="file"
          accept={imageTypes}
          className="file:me-3 file:rounded-full file:border file:border-solid file:border-border file:bg-surface file:px-4 file:py-1 file:text-sm file:text-text"
          error={failure ? tFailures(failure) : undefined}
          onChange={(event) => {
            setFile(event.target.files?.[0] ?? null);
            setFailure(null);
          }}
        />
        <FormField
          label={t("coverAlt")}
          name="coverAlt"
          hint={t("coverAltHint")}
          dir="auto"
          maxLength={altTextMaxLength}
          value={altText}
          onChange={(event) => setAltText(event.target.value)}
          onKeyDown={(event) => {
            // Enter in a text field submits its form: here that would save the project without the image.
            if (event.key !== "Enter") return;
            event.preventDefault();
            upload();
          }}
        />
        <Button
          variant="ghost"
          onClick={upload}
          disabled={!file || uploading}
          className="self-start"
        >
          {uploading ? t("coverUploading") : t("coverUpload")}
        </Button>
      </div>
    </FieldGroup>
  );
}
