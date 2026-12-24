import { browserApi } from "@/lib/api/browser";
import type { components } from "@/lib/api/schema";
import { type ApiOutcome, sendToApi } from "./api-failure";

export type MediaFile = components["schemas"]["MediaFileDto"];

/** What the API accepts (`ImageInspector`: it checks the file's own bytes, not this list). */
export const imageTypes = "image/jpeg,image/png,image/webp";
export const altTextMaxLength = 300;

const maxBytes = 5 * 1024 * 1024;

/** `POST /api/admin/media`: stores one image and returns its record. */
export async function uploadImage(file: File, altText: string): Promise<ApiOutcome<MediaFile>> {
  // Checked by the API too. Asking here saves sending a big file only to have the connection closed halfway,
  // which the browser reports as a network error instead of "too large".
  if (file.size > maxBytes) return { ok: false, failure: { kind: "fileTooLarge", fields: {} } };

  const form = new FormData();
  form.set("file", file);
  if (altText.trim()) form.set("altText", altText.trim());

  return sendToApi(() =>
    browserApi.POST("/api/admin/media", {
      // The generated type describes the file part as text ("binary"); the serializer sends the real form. The
      // browser then writes the multipart Content-Type with its boundary by itself.
      body: { file: file.name },
      bodySerializer: () => form,
    }),
  );
}
