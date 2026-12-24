import { describe, expect, it } from "vitest";
import { apiFailure, sendToApi } from "./api-failure";

describe("apiFailure", () => {
  it("names the first error of each field, list items under their list", () => {
    const failure = apiFailure(400, {
      code: "project.invalid",
      errors: {
        title: ["required"],
        slug: ["invalid_slug", "too_long"],
        "techStack[2]": ["unknown_tech"],
        summary: ["a_code_added_later"],
      },
    });

    expect(failure).toEqual({
      kind: "invalid",
      fields: {
        title: "required",
        slug: "invalidSlug",
        techStack: "unknownTech",
        summary: "invalidValue",
      },
    });
  });

  it("treats a taken slug (409) as an invalid field", () => {
    expect(apiFailure(409, { code: "project.slug_taken", errors: { slug: ["taken"] } })).toEqual({
      kind: "invalid",
      fields: { slug: "taken" },
    });
  });

  it.each([
    [401, undefined, "signedOut"],
    [403, {}, "signedOut"],
    [404, { code: "project.not_found" }, "notFound"],
    [409, { code: "project.order_outdated" }, "orderOutdated"],
    [
      409,
      { code: "project.translation_exists", errors: { language: ["exists"] } },
      "translationConflict",
    ],
    [413, "<html>", "fileTooLarge"],
    [400, { code: "media.unsupported_type" }, "fileType"],
    [400, {}, "unavailable"],
    [500, { code: "toString" }, "unavailable"],
    [502, "<html>Bad gateway</html>", "unavailable"],
  ])("%i %j → %s", (status, body, kind) => {
    expect(apiFailure(status, body).kind).toBe(kind);
  });
});

describe("sendToApi", () => {
  it("returns the data of a successful answer", async () => {
    const outcome = await sendToApi(async () => ({
      data: { id: "1" },
      response: new Response(null, { status: 201 }),
    }));

    expect(outcome).toEqual({ ok: true, data: { id: "1" } });
  });

  it("turns a request that got no answer into a failure", async () => {
    const outcome = await sendToApi(async () => {
      throw new TypeError("Failed to fetch");
    });

    expect(outcome).toEqual({ ok: false, failure: { kind: "unavailable", fields: {} } });
  });
});
