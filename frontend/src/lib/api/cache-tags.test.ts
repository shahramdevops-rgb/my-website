import { describe, expect, it } from "vitest";
import { cacheTags, isCacheTag } from "./cache-tags";

const id = "0192f0c1-0000-7000-8000-00000000abcd";

describe("cache tags", () => {
  // The literal texts are the contract with the API; HttpFrontendRevalidatorTests checks the same ones there.
  it("have the names the API sends", () => {
    expect([cacheTags.blog, cacheTags.projects, cacheTags.post(id), cacheTags.project(id)]).toEqual(
      ["blog", "projects", `post:${id}`, `project:${id}`],
    );
  });

  it("are recognized", () => {
    for (const tag of ["blog", "projects", cacheTags.post(id), cacheTags.project(id)]) {
      expect(isCacheTag(tag), tag).toBe(true);
    }
  });

  it.each([
    "",
    "project",
    "Projects",
    "project:",
    "project:1",
    `tag:${id}`,
    `project:${id}x`,
    1,
    null,
  ])("%j is not one", (value) => {
    expect(isCacheTag(value)).toBe(false);
  });
});
