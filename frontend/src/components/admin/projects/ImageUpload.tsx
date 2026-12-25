"use client";

import { useTranslations } from "next-intl";
import { useRef, useState, useTransition } from "react";
import { Button } from "@/components/ui/Button";
import { FormField } from "@/components/ui/FormField";
import type { FailureKind } from "@/lib/admin/api-failure";
import {
  altTextMaxLength,
  imageTypes,
  type MediaFile,
  uploadImage,
} from "@/lib/admin/upload-image";

type ImageUploadProps = {
  /** Of the file input; the description gets `${name}Alt`. */
  name: string;
  fileLabel: string;
  altHint: string;
  submitLabel: string;
  onUploaded: (image: MediaFile, altText: string) => void;
};

/**
 * An image and its description, stored by the API at once and on their own: a rejected image is known immediately, and
 * saving the text never waits for a file. (An uploaded image that is not used in the end stays in the storage.)
 */
export function ImageUpload({
  name,
  fileLabel,
  altHint,
  submitLabel,
  onUploaded,
}: ImageUploadProps) {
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
      onUploaded(outcome.data, altText);
    });
  }

  return (
    <>
      <FormField
        ref={fileInput}
        label={fileLabel}
        name={name}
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
        label={t("imageAlt")}
        name={`${name}Alt`}
        hint={altHint}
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
      <Button variant="ghost" onClick={upload} disabled={!file || uploading} className="self-start">
        {uploading ? t("imageUploading") : submitLabel}
      </Button>
    </>
  );
}
