import { describe, expect, it } from "vitest";
import {
  caseStudyTemplate,
  moveItem,
  newProjectValues,
  type ProjectDetails,
  projectValues,
  toProjectFields,
  translationValues,
} from "./projects";

const project: ProjectDetails = {
  id: "0192f0c1-0000-7000-8000-000000000001",
  language: "en",
  translationGroup: "0192f0c1-0000-7000-8000-00000000000a",
  slug: "gym-system",
  title: "Gym system",
  summary: "Check-ins and lockers.",
  bodyMarkdown: "## Problem\n\nText.",
  bodyHtml: "<h2>Problem</h2><p>Text.</p>",
  status: "live",
  isFeatured: true,
  sortOrder: 0,
  liveUrl: "https://gym.example.com",
  sourceUrl: null,
  healthUrl: "https://gym.example.com/health",
  demoKey: "gym",
  techStack: ["csharp", "react"],
  coverImageId: "0192f0c1-0000-7000-8000-0000000000c0",
  coverImageUrl: "/media/2026/12/cover.webp",
  startedOn: "2024-03-01",
  finishedOn: null,
  createdAt: "2026-12-24T10:00:00Z",
  updatedAt: "2026-12-24T10:00:00Z",
};

describe("project form values", () => {
  it("opening and saving a project without a change sends the same project", () => {
    expect(toProjectFields(projectValues(project))).toEqual({
      slug: project.slug,
      title: project.title,
      summary: project.summary,
      bodyMarkdown: project.bodyMarkdown,
      status: project.status,
      isFeatured: project.isFeatured,
      liveUrl: project.liveUrl,
      sourceUrl: null,
      healthUrl: project.healthUrl,
      demoKey: project.demoKey,
      techStack: project.techStack,
      coverImageId: project.coverImageId,
      startedOn: project.startedOn,
      finishedOn: null,
    });
  });

  it("sends empty optional fields as null and trims the text", () => {
    const fields = toProjectFields({
      ...newProjectValues("## Problem\n"),
      title: "  Title ",
      liveUrl: "  ",
    });

    expect(fields).toMatchObject({
      title: "Title",
      bodyMarkdown: "## Problem\n",
      liveUrl: null,
      demoKey: null,
      coverImageId: null,
      startedOn: null,
    });
  });

  it("never sends an archived project as featured", () => {
    const values = { ...projectValues(project), status: "archived" as const, isFeatured: true };

    expect(toProjectFields(values).isFeatured).toBe(false);
  });

  it("a translation keeps the facts and starts its text anew", () => {
    const values = translationValues(project, "## مسئله\n");

    expect(values).toMatchObject({
      title: "",
      summary: "",
      bodyMarkdown: "## مسئله\n",
      slug: "gym-system",
      liveUrl: "https://gym.example.com",
      techStack: ["csharp", "react"],
      cover: { id: project.coverImageId, url: project.coverImageUrl },
    });
  });
});

describe("caseStudyTemplate", () => {
  it("makes one Markdown section per heading", () => {
    expect(caseStudyTemplate(["Problem", "Results"])).toBe("## Problem\n\n\n## Results\n");
  });
});

describe("moveItem", () => {
  it.each([
    [1, -1, ["b", "a", "c"]],
    [1, 1, ["a", "c", "b"]],
    [0, -1, ["a", "b", "c"]],
    [2, 1, ["a", "b", "c"]],
    [9, -1, ["a", "b", "c"]],
  ])("index %i by %i → %j", (index, offset, expected) => {
    expect(moveItem(["a", "b", "c"], index, offset)).toEqual(expected);
  });
});
