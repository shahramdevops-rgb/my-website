import type { components } from "@/lib/api/schema";

type Schemas = components["schemas"];

export type ProjectListItem = Schemas["ProjectListItemDto"];
export type ProjectDetails = Schemas["ProjectDetailsDto"];
export type ProjectFields = Schemas["UpdateProjectCommand"];
export type ProjectStatus = Schemas["ProjectStatus"];
export type DemoKey = NonNullable<Schemas["DemoKey"]>;
export type TechCategory = Schemas["TechCategory"];

// In the order the form lists them. `satisfies` keeps them values the API knows.
export const projectStatuses = [
  "inProgress",
  "live",
  "archived",
] as const satisfies readonly ProjectStatus[];
export const demoKeys = ["cinema", "gym"] as const satisfies readonly DemoKey[];

/** The API's limits (constants on the `Project` entity); repeated here only to stop typing early. */
export const projectLimits = { title: 120, summary: 300, url: 2048, techStack: 20 } as const;

/** A list row: the project plus what the page prepared on the server (no Intl or lookups in the browser). */
export type ProjectRow = ProjectListItem & {
  /** The same project in the other language, if it was written. */
  translationId: string | null;
  updatedText: string;
};

/** A technology of the résumé, as the form offers it. */
export type TechOption = { id: string; name: string; category: TechCategory };

/** The form's state. Inputs hold text, so "not set" is an empty string here and null in the API's command. */
export type ProjectFormValues = {
  title: string;
  slug: string;
  summary: string;
  bodyMarkdown: string;
  status: ProjectStatus;
  isFeatured: boolean;
  liveUrl: string;
  sourceUrl: string;
  healthUrl: string;
  demoKey: DemoKey | "";
  techStack: string[];
  cover: { id: string; url: string } | null;
  startedOn: string;
  finishedOn: string;
};

/** A new project: empty, except that the body starts with the case-study headings. */
export function newProjectValues(bodyTemplate: string): ProjectFormValues {
  return {
    title: "",
    slug: "",
    summary: "",
    bodyMarkdown: bodyTemplate,
    status: "inProgress",
    isFeatured: false,
    liveUrl: "",
    sourceUrl: "",
    healthUrl: "",
    demoKey: "",
    techStack: [],
    cover: null,
    startedOn: "",
    finishedOn: "",
  };
}

export function projectValues(project: ProjectDetails): ProjectFormValues {
  return {
    title: project.title,
    slug: project.slug,
    summary: project.summary,
    bodyMarkdown: project.bodyMarkdown,
    status: project.status,
    isFeatured: project.isFeatured,
    liveUrl: project.liveUrl ?? "",
    sourceUrl: project.sourceUrl ?? "",
    healthUrl: project.healthUrl ?? "",
    demoKey: project.demoKey ?? "",
    techStack: project.techStack,
    cover:
      project.coverImageId && project.coverImageUrl
        ? { id: project.coverImageId, url: project.coverImageUrl }
        : null,
    startedOn: project.startedOn ?? "",
    finishedOn: project.finishedOn ?? "",
  };
}

/** A translation starts with the facts of the original (links, dates, slug, cover …); only the text is written anew. */
export function translationValues(
  original: ProjectDetails,
  bodyTemplate: string,
): ProjectFormValues {
  return { ...projectValues(original), title: "", summary: "", bodyMarkdown: bodyTemplate };
}

/** What the API takes, for a create (plus language and translation group) and an update alike. */
export function toProjectFields(values: ProjectFormValues): ProjectFields {
  return {
    title: values.title.trim(),
    slug: values.slug.trim(),
    summary: values.summary.trim(),
    bodyMarkdown: values.bodyMarkdown,
    status: values.status,
    // An archived project is never on the home page; the form disables the box, whatever it held before.
    isFeatured: values.isFeatured && values.status !== "archived",
    liveUrl: values.liveUrl.trim() || null,
    sourceUrl: values.sourceUrl.trim() || null,
    healthUrl: values.healthUrl.trim() || null,
    demoKey: values.demoKey || null,
    techStack: values.techStack,
    coverImageId: values.cover?.id ?? null,
    startedOn: values.startedOn || null,
    finishedOn: values.finishedOn || null,
  };
}

/** The Markdown a case study starts with: one empty section per heading. */
export function caseStudyTemplate(headings: readonly string[]): string {
  return headings.map((heading) => `## ${heading}\n`).join("\n\n");
}

/** `items` with the one at `index` moved by `offset` places; unchanged when that leaves the list. */
export function moveItem<T>(items: readonly T[], index: number, offset: number): T[] {
  const target = index + offset;
  const moved = items[index];
  if (moved === undefined || target < 0 || target >= items.length) return [...items];

  const rest = items.filter((_, i) => i !== index);
  return [...rest.slice(0, target), moved, ...rest.slice(target)];
}
