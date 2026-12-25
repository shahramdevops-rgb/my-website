import { readFileSync } from "node:fs";
import { join } from "node:path";
import { createProcessor } from "@mdx-js/mdx";
import { createTranslator } from "next-intl";
import { formatPeriod } from "@/components/resume/period";
import type { components } from "@/lib/api/schema";
import type { Locale } from "@/lib/i18n/config";
import en from "../../../messages/en.json";
import fa from "../../../messages/fa.json";

// The words of the pages that live in this app (MDX, messages) and of the résumé, as plain text for the API's content
// index (P12-T2): the API searches them and never asks this app for them. site-text.test.ts writes the result to
// src/PersonalSite.Api/Content/site-text.{fa,en}.json (`pnpm gen:content`) and fails while that file is out of date.
// Projects are not here: they are in the database, and the API reads them itself.

/** One page; `path` is its address without the language. */
export type PageText = { path: string; title: string; sections: SectionText[] };

/** A part of a page that makes sense on its own: what a search finds and an answer quotes. */
export type SectionText = { heading: string | null; text: string };

type Resume = components["schemas"]["ResumeProfile"];

const frontendDir = join(import.meta.dirname, "../../..");
const messages: Record<Locale, typeof en> = { fa, en };

export function buildSiteText(locale: Locale): { pages: PageText[] } {
  const t = createTranslator({ locale, messages: messages[locale] });
  const resume = JSON.parse(
    readFileSync(
      join(frontendDir, `../src/PersonalSite.Api/Content/resume.${locale}.json`),
      "utf8",
    ),
  ) as Resume;

  const prose = (page: "about" | "services" | "decisions") =>
    mdxSections(readFileSync(join(frontendDir, `content/${page}.${locale}.mdx`), "utf8"), {
      Challenge: t("decisions.parts.challenge"),
      Choice: t("decisions.parts.decision"),
      Why: t("decisions.parts.why"),
    });
  const period = (start: string, end: string | null | undefined) =>
    formatPeriod(start, end, locale, {
      range: (from, to) => t("resume.period.range", { start: from, end: to }),
      present: t("resume.period.present"),
    });

  const technologies = [...resume.techStack, ...resume.alsoUsed];
  const techNames = (ids: string[]) =>
    ids.map((id) => technologies.find((tech) => tech.id === id)?.name ?? id).join(", ");

  const pages: PageText[] = [
    {
      path: "/",
      title: t("nav.home"),
      sections: [
        { heading: null, text: t("home.hero.pitch") },
        {
          heading: t("home.ai.title"),
          text: lines(
            t("home.ai.body"),
            `${t("home.ai.llm.title")}: ${t("home.ai.llm.body")}`,
            `${t("home.ai.rag.title")}: ${t("home.ai.rag.body")}`,
          ),
        },
        ...(["backend", "frontend", "database", "devops"] as const).map((category) => ({
          heading: `${t("home.stack.title")}: ${t(`home.stack.categories.${category}`)}`,
          text: lines(
            ...technologies
              .filter((tech) => tech.category === category)
              .map((tech) => `${tech.name}: ${tech.description}`),
          ),
        })),
      ],
    },
    {
      path: "/about",
      title: t("nav.about"),
      sections: withLead(t("about.lead"), prose("about")),
    },
    {
      path: "/services",
      title: t("nav.services"),
      sections: withLead(t("services.lead"), prose("services")),
    },
    {
      path: "/decisions",
      title: t("decisions.title"),
      sections: withLead(t("decisions.lead"), prose("decisions")),
    },
    {
      path: "/resume",
      title: t("nav.resume"),
      sections: [
        {
          heading: resume.basics.name,
          text: lines(
            resume.basics.headline,
            resume.basics.summary,
            t("resume.location", { location: resume.basics.location }),
          ),
        },
        ...resume.experience.map((job) => ({
          heading: `${t("resume.experience.title")}: ${job.organization}`,
          text: lines(
            `${job.role}, ${period(job.start, job.end)}`,
            job.summary,
            ...job.highlights,
            `${t("resume.experience.tech")}: ${techNames(job.tech)}`,
          ),
        })),
        {
          heading: t("resume.education.title"),
          text: lines(
            ...resume.education.map(
              (study) =>
                `${t("resume.education.degree", { degree: study.degree, field: study.field })}, ${study.institution}, ${period(study.start, study.end)}`,
            ),
          ),
        },
        {
          heading: t("resume.skills.title"),
          text: lines(
            ...resume.skills.map((group) => `${group.category}: ${group.items.join(", ")}`),
          ),
        },
      ],
    },
    {
      path: "/contact",
      title: t("nav.contact"),
      sections: [
        {
          heading: t("contact.title"),
          text: lines(
            t("contact.lead.general"),
            ...(["email", "gitHub", "telegram"] as const).map(
              (way) => `${t(`contact.${way}.title`)}: ${t(`contact.${way}.body`)}`,
            ),
          ),
        },
      ],
    },
  ];

  return { pages: pages.map(clean) };
}

type MdxNode = {
  type: string;
  value?: string;
  depth?: number;
  name?: string | null;
  attributes?: { name?: string; value?: unknown }[];
  children?: MdxNode[];
};

// What the components of content/*.mdx mean as text.
/** Only arrange what is inside them. */
const containers = new Set(["ServiceList", "Steps", "Bridges", "DecisionList"]);
/** Show the résumé's data, which has a page of its own. */
const elsewhere = new Set(["Timeline", "Skills"]);
/** Make sense on their own: a section each, with this heading. */
const ownSection: Record<string, (attribute: (name: string) => string) => string> = {
  Service: (attribute) => attribute("title"),
  Bridge: (attribute) => `${attribute("from")} → ${attribute("to")}`,
  Decision: (attribute) => `${attribute("project")}: ${attribute("title")}`,
};

/**
 * The sections of an MDX text. `labels` are the words the page puts in front of a component's text (`Challenge`, …).
 * A component this function doesn't know is an error: its words would silently be missing from every search.
 */
export function mdxSections(source: string, labels: Record<string, string> = {}): SectionText[] {
  const intro = { heading: null as string | null, blocks: [] as string[] };
  const sections = [intro];
  let current = intro;

  const visit = (nodes: MdxNode[] = []) => {
    for (const node of nodes) {
      if (node.type === "heading") {
        current = { heading: plainText(node), blocks: [] };
        sections.push(current);
      } else if (node.type === "mdxJsxFlowElement") {
        visitComponent(node);
      } else if (isComponentOnOneLine(node)) {
        node.children?.filter(isComponent).forEach(visitComponent);
      } else if (node.type === "list") {
        for (const item of node.children ?? []) current.blocks.push(plainText(item));
      } else if (node.type !== "mdxFlowExpression") {
        // An expression is a comment here: the content files hold words only (rules.md §11).
        current.blocks.push(plainText(node));
      }
    }
  };

  const visitComponent = (node: MdxNode) => {
    const name = node.name ?? "";
    const attribute = (wanted: string) => {
      const value = node.attributes?.find((candidate) => candidate.name === wanted)?.value;
      if (typeof value !== "string") throw new Error(`<${name}> has no text in "${wanted}".`);
      return value;
    };

    const heading = ownSection[name];
    if (heading) {
      const outer = current;
      current = { heading: heading(attribute), blocks: [] };
      sections.push(current);
      visit(node.children);
      current = outer;
    } else if (name === "Step") {
      // Short, and only together do they answer "how do you work?".
      current.blocks.push(`${attribute("title")}: ${plainText(node)}`);
    } else if (name in labels) {
      current.blocks.push(`${labels[name]}: ${plainText(node)}`);
    } else if (containers.has(name)) {
      visit(node.children);
    } else if (!elsewhere.has(name)) {
      throw new Error(`<${name}> is new: say in site-text.ts what it means as text.`);
    }
  };

  visit((createProcessor().parse(source) as MdxNode).children);
  return sections
    .filter((section) => section.blocks.length > 0)
    .map(({ heading, blocks }) => ({ heading, text: lines(...blocks) }));
}

/** `<Step title="Plan">Write it down.</Step>` on one line: for the parser a paragraph, on the page a component. */
function isComponentOnOneLine(node: MdxNode): boolean {
  return (
    node.type === "paragraph" &&
    (node.children ?? []).some(isComponent) &&
    (node.children ?? []).every((child) => isComponent(child) || !plainText(child).trim())
  );
}

function isComponent(node: MdxNode): boolean {
  return node.type === "mdxJsxTextElement";
}

function plainText(node: MdxNode): string {
  // A line break in the source is only there to keep the file readable.
  if (node.type === "text" || node.type === "inlineCode")
    return node.value?.replace(/\s+/g, " ") ?? "";
  if (node.type === "break") return " ";
  const separator = node.children?.some((child) => child.type === "paragraph") ? " " : "";
  return (node.children ?? []).map(plainText).join(separator);
}

/** The page's introduction under its title opens the first section, or is one of its own. */
function withLead(lead: string, sections: SectionText[]): SectionText[] {
  const [first, ...rest] = sections;
  return first?.heading === null
    ? [{ heading: null, text: lines(lead, first.text) }, ...rest]
    : [{ heading: null, text: lead }, ...sections];
}

function lines(...texts: string[]): string {
  return texts.join("\n");
}

function clean({ path, title, sections }: PageText): PageText {
  return {
    path,
    title: cleanText(title),
    sections: sections.map(({ heading, text }) => ({
      heading: heading === null ? null : cleanText(heading),
      text: text.split("\n").map(cleanText).join("\n"),
    })),
  };
}

/** Without the invisible direction marks (they only arrange letters on a page) and with single spaces. */
function cleanText(text: string): string {
  return text
    .replace(/[\u200e\u200f\u202a-\u202e\u2066-\u2069]/g, "")
    .replace(/\s+/g, " ")
    .trim();
}
