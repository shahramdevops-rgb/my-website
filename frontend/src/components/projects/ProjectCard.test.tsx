import { render, screen, within } from "@testing-library/react";
import { NextIntlClientProvider } from "next-intl";
import { describe, expect, it } from "vitest";
import type { Project } from "@/lib/projects/get-projects";
import en from "../../../messages/en.json";
import { ProjectCard } from "./ProjectCard";

const project: Project = {
  slug: "locker-system",
  title: "Locker system",
  summary: "A summary.",
  status: "live",
  isFeatured: false,
  liveUrl: null,
  techStack: [
    { id: "postgresql", name: "PostgreSQL", category: "database" },
    { id: "docker", name: "Docker", category: "devops" },
    { id: "csharp", name: "C#", category: "backend" },
    { id: "dotnet", name: ".NET", category: "backend" },
  ],
  cover: null,
  startedOn: null,
  finishedOn: null,
  demoKey: null,
};

function renderCard(fields: Partial<Project> = {}, lead = false) {
  render(
    <NextIntlClientProvider locale="en" messages={en}>
      <ProjectCard project={{ ...project, ...fields }} heading="h2" lead={lead} />
    </NextIntlClientProvider>,
  );
  return screen.getByRole("article", { name: "Locker system" });
}

describe("ProjectCard", () => {
  it("links its title to the case study and says the status", () => {
    const card = renderCard();

    expect(within(card).getByRole("link", { name: "Locker system" })).toHaveAttribute(
      "href",
      "/en/projects/locker-system",
    );
    expect(within(card).getByText("Live")).toBeInTheDocument();
  });

  it("has no link to a live site without a public address", () => {
    const card = renderCard();

    expect(within(card).queryByRole("link", { name: /Visit site/ })).toBeNull();
  });

  it("links to the live site, named after the project", () => {
    const card = renderCard({ liveUrl: "https://example.com" });

    expect(within(card).getByRole("link", { name: "Visit site Locker system" })).toHaveAttribute(
      "href",
      "https://example.com",
    );
  });

  it.each([
    ["cinema", 1],
    ["gym", 1],
    [null, 0],
  ] as const)("announces a live demo only when it has one (%s)", (demoKey, labels) => {
    const card = renderCard({ demoKey });

    expect(within(card).queryAllByText("Live demo — sandbox data")).toHaveLength(labels);
  });

  it("says nothing about the live status when nobody checked", () => {
    const card = renderCard();

    expect(within(card).queryByText(/checked/)).toBeNull();
  });

  it.each([
    ["up", "Online"],
    ["down", "Not responding"],
  ] as const)("shows a check that found the site %s, with its time", (state, words) => {
    const card = renderCard({
      liveCheck: {
        state,
        checkedAt: "2026-12-25T10:00:00Z",
        readAt: new Date("2026-12-25T10:03:20Z"),
      },
    });

    expect(within(card).getByText(words)).toBeInTheDocument();
    expect(within(card).getByText("checked 3 minutes ago")).toHaveAttribute(
      "datetime",
      "2026-12-25T10:00:00Z",
    );
  });

  it("without a cover draws the system map: the request's path, then what it runs on", () => {
    const card = renderCard();

    const map = within(card).getByRole("list", { name: "System map: Locker system" });
    expect(
      within(map)
        .getAllByRole("listitem")
        .map((item) => item.textContent),
    ).toEqual(["Back-endC# · .NET", "DatabasePostgreSQL", "DevOpsDocker"]);
  });

  it("with a cover shows the picture, with its size reserved, and the technologies as tags", () => {
    const card = renderCard({
      cover: { url: "/media/a.png", width: 1200, height: 600, altText: "The locker map" },
    });

    const image = within(card).getByRole("img", { name: "The locker map" });
    expect(image).toHaveAttribute("width", "1200");
    expect(image).toHaveAttribute("height", "600");
    const tags = within(card).getByRole("list", { name: "Technologies" });
    expect(within(tags).getAllByRole("listitem")).toHaveLength(4);
    expect(within(card).queryByRole("list", { name: /System map/ })).toBeNull();
  });
});
