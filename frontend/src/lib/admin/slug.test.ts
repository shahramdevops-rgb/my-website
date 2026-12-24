import { describe, expect, it } from "vitest";
import { slugMaxLength, suggestSlug } from "./slug";

describe("suggestSlug", () => {
  it.each([
    ["Gym system — Pasargad Plus", "gym-system-pasargad-plus"],
    ["  Cinema: seats & races!  ", "cinema-seats-and-races"],
    ["Learning C# and .NET", "learning-csharp-and-dotnet"],
    ["An ASP.NET Core API", "an-asp-net-core-api"],
    ["Café résumé", "cafe-resume"],
    ["سیستم باشگاه", ""],
    ["یلفان (Yalfan) ۲", "yalfan"],
    ["", ""],
  ])("%s → %s", (title, slug) => {
    expect(suggestSlug(title)).toBe(slug);
  });

  it("cuts a long title at a whole word", () => {
    const slug = suggestSlug("word ".repeat(30));

    expect(slug.length).toBeLessThanOrEqual(slugMaxLength);
    expect(slug).toMatch(/^word(-word)*$/);
  });

  it("cuts a single word that is too long", () => {
    expect(suggestSlug("a".repeat(100))).toHaveLength(slugMaxLength);
  });
});
