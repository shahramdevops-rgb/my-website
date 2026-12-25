// @vitest-environment node
import { join } from "node:path";
import { describe, expect, it } from "vitest";
import { locales } from "@/lib/i18n/config";
import { buildSiteText, mdxSections } from "./site-text";

const apiContentDir = join(import.meta.dirname, "../../../../src/PersonalSite.Api/Content");

describe("buildSiteText", () => {
  // Out of date (a page, a message or the résumé changed)? `pnpm gen:content` writes the files; commit them.
  it.each(locales)("%s matches the file the API reads", async (locale) => {
    await expect(`${JSON.stringify(buildSiteText(locale), null, 2)}\n`).toMatchFileSnapshot(
      join(apiContentDir, `site-text.${locale}.json`),
    );
  });

  it("has the same pages and sections in every language", () => {
    const [first, ...others] = locales.map((locale) =>
      buildSiteText(locale).pages.map((page) => [page.path, page.sections.length]),
    );
    for (const other of others) expect(other).toEqual(first);
  });
});

describe("mdxSections", () => {
  it("starts a section at a heading and at a component that stands on its own", () => {
    const source = `{/* A comment with <Unknown /> */}

Intro with a [link](/resume)
over two lines.

## Offer

<ServiceList>
    <Service title="APIs">
        First **bold** text.

        Second.
    </Service>
</ServiceList>

After the list.

## Process

<Steps>
    <Step title="Plan">Write it down.</Step>
</Steps>`;

    expect(mdxSections(source)).toEqual([
      { heading: null, text: "Intro with a link over two lines." },
      { heading: "Offer", text: "After the list." },
      { heading: "APIs", text: "First bold text.\nSecond." },
      { heading: "Process", text: "Plan: Write it down." },
    ]);
  });

  it("puts the page's label in front of a labelled part", () => {
    const source = `<Decision project="Gym" title="One app">
    <Challenge>
        Many rules.
    </Challenge>
</Decision>`;

    expect(mdxSections(source, { Challenge: "Problem" })).toEqual([
      { heading: "Gym: One app", text: "Problem: Many rules." },
    ]);
  });

  it("refuses a component it doesn't know", () => {
    expect(() => mdxSections("<Quote>Words</Quote>")).toThrow("<Quote>");
  });
});
