// Turns a failed admin write into what the panel says. The API's ProblemDetails carry a stable `code` and, for
// invalid input, `errors: { field: [fieldCode, …] }` (rules.md §8); the words come from messages
// (admin.failures.*, admin.fieldErrors.*), never from the API.

/** Field codes of the API (`FieldErrorCodes` in PersonalSite.Application) → keys of `admin.fieldErrors`. */
const fieldErrorKeys = {
  required: "required",
  too_long: "tooLong",
  too_many: "tooMany",
  invalid_value: "invalidValue",
  invalid_slug: "invalidSlug",
  invalid_url: "invalidUrl",
  https_required: "httpsRequired",
  unknown_tech: "unknownTech",
  featured_archived: "featuredArchived",
  period_reversed: "periodReversed",
  not_found: "notFound",
  taken: "taken",
  exists: "exists",
} as const;

export type FieldErrorKey = (typeof fieldErrorKeys)[keyof typeof fieldErrorKeys];

/** Problem codes that need their own words → keys of `admin.failures`. */
const failureKinds = {
  "project.order_outdated": "orderOutdated",
  "project.translation_exists": "translationConflict",
  "project.translation_group_not_found": "translationConflict",
  "content_index.disabled": "contentIndexDisabled",
  "media.too_large": "fileTooLarge",
  "media.unsupported_type": "fileType",
  "media.dimensions_too_large": "fileDimensions",
  "media.alt_text_too_long": "altTextTooLong",
} as const;

export type FailureKind =
  | (typeof failureKinds)[keyof typeof failureKinds]
  | "signedOut"
  | "notFound"
  | "invalid"
  | "unavailable";

export type ApiFailure = { kind: FailureKind; fields: Record<string, FieldErrorKey> };

type ApiAnswer<T> = { data?: T; error?: unknown; response: Response };

export type ApiOutcome<T> = { ok: true; data: T | undefined } | { ok: false; failure: ApiFailure };

/**
 * Sends one request of the generated client and returns its data or the reason it failed. A request that never
 * got an answer (network down) rejects; it becomes "unavailable" like a 5xx, so callers handle one shape.
 */
export async function sendToApi<T>(request: () => Promise<ApiAnswer<T>>): Promise<ApiOutcome<T>> {
  try {
    const { data, error, response } = await request();
    if (response.ok) return { ok: true, data };
    return { ok: false, failure: apiFailure(response.status, error) };
  } catch {
    return { ok: false, failure: { kind: "unavailable", fields: {} } };
  }
}

export function apiFailure(status: number, body: unknown): ApiFailure {
  const problem = isRecord(body) ? body : {};
  const fields = fieldErrors(problem.errors);
  return { kind: failureKind(status, problem.code, fields), fields };
}

function failureKind(status: number, code: unknown, fields: object): FailureKind {
  // The session ended (or the account lost its role) while the page was open.
  if (status === 401 || status === 403) return "signedOut";
  if (typeof code === "string" && Object.hasOwn(failureKinds, code)) {
    return failureKinds[code as keyof typeof failureKinds];
  }
  if (status === 404) return "notFound";
  // Without a code: the gateway or Kestrel refused the body before our endpoint saw it.
  if (status === 413) return "fileTooLarge";
  if (Object.keys(fields).length > 0) return "invalid";
  return "unavailable";
}

/** The first known error of each field. `techStack[2]` counts for `techStack`: the form shows them as one field. */
function fieldErrors(errors: unknown): Record<string, FieldErrorKey> {
  const fields: Record<string, FieldErrorKey> = {};
  if (!isRecord(errors)) return fields;

  for (const [path, codes] of Object.entries(errors)) {
    const field = path.replace(/[[.].*$/, "");
    const code: unknown = Array.isArray(codes) ? codes[0] : undefined;
    // A code added to the API later still marks its field, with the general text.
    fields[field] ??=
      typeof code === "string" && Object.hasOwn(fieldErrorKeys, code)
        ? fieldErrorKeys[code as keyof typeof fieldErrorKeys]
        : "invalidValue";
  }
  return fields;
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null;
}
