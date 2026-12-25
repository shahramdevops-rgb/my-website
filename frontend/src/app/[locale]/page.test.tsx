import { fireEvent, render, screen, within } from "@testing-library/react";
import { NextIntlClientProvider } from "next-intl";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { Locale } from "@/lib/i18n/config";
import type { Project } from "@/lib/projects/get-projects";
import type { Resume } from "@/lib/resume/get-resume";
import type { SiteInfo } from "@/lib/site/get-site-info";
import en from "../../../messages/en.json";
import fa from "../../../messages/fa.json";
import HomePage from "./page";

const site: SiteInfo = {
  name: { fa: "نام آزمایشی", en: "Test Name" },
  social: { email: null, gitHub: null, telegram: null },
  features: {
    newsletterSignup: false,
    comments: false,
    analytics: false,
    semanticSearch: false,
    assistant: false,
  },
};

const resume: Resume = {
  basics: {
    name: "Test Name",
    headline: "Test headline",
    summary: "Test summary",
    location: "Test",
  },
  links: [],
  experience: [],
  education: [],
  skills: [],
  alsoUsed: [],
  techStack: [
    { id: "csharp", name: "C#", description: "C# description", category: "backend" },
    {
      id: "postgresql",
      name: "PostgreSQL",
      description: "PostgreSQL description",
      category: "database",
    },
  ],
};

function project(n: number, isFeatured: boolean): Project {
  return {
    slug: `project-${n}`,
    title: `Project ${n}`,
    summary: "Summary",
    status: "live",
    isFeatured,
    liveUrl: null,
    techStack: [],
    cover: null,
    startedOn: null,
    finishedOn: null,
    demoKey: null,
  };
}

let projects: Project[] = [];

// The page's data and Next.js request APIs are replaced, so the test checks only what the page renders.
vi.mock("next/server", () => ({ connection: async () => {} }));
vi.mock("next-intl/server", () => ({ setRequestLocale: () => {}, getTranslations: vi.fn() }));
vi.mock("@/lib/site/get-site-info", () => ({ getSiteInfo: async () => site }));
vi.mock("@/lib/resume/get-resume", () => ({ getResume: async () => resume }));
vi.mock("@/lib/projects/get-projects", () => ({ getProjects: async () => projects }));

const messages = { fa, en };

// jsdom has no matchMedia; the grid asks it whether to run the cursor spotlight. A touch screen: no spotlight.
beforeEach(() => {
  projects = [];
  site.features.assistant = false;
  vi.stubGlobal("matchMedia", (query: string) => ({
    media: query,
    matches: false,
    addEventListener: () => {},
    removeEventListener: () => {},
  }));
});

// An async Server Component is a function that returns JSX: await it, then render the result. The provider gives
// the cards their messages, as next-intl does on the server.
async function renderHome(locale: Locale) {
  const page = await HomePage({
    params: Promise.resolve({ locale }),
    searchParams: Promise.resolve({}),
  });
  render(
    <NextIntlClientProvider locale={locale} messages={messages[locale]}>
      {page}
    </NextIntlClientProvider>,
  );
}

describe("HomePage", () => {
  it.each([
    ["fa", "نام آزمایشی"],
    ["en", "Test Name"],
  ] as const)(
    "shows the %s site name from the API as the only top-level heading",
    async (locale, name) => {
      await renderHome(locale);

      expect(screen.getByRole("heading", { level: 1 })).toHaveTextContent(name);
    },
  );

  it("introduces the name with the résumé's headline, the single source of that line", async () => {
    await renderHome("en");

    const hero = screen.getByRole("region", { name: "Test Name" });
    expect(within(hero).getByText("Test headline")).toBeInTheDocument();
  });

  it("gives every technology of the résumé's tech stack a keycap button with its key", async () => {
    await renderHome("en");

    const stack = screen.getByRole("region", { name: "Tech stack" });
    const buttons = within(stack).getAllByRole("button");
    expect(buttons.map((button) => button.textContent)).toEqual(["C#C", "PostgreSQLP"]);
    expect(buttons.map((button) => button.getAttribute("aria-keyshortcuts"))).toEqual(["C", "P"]);
  });

  it("sends employers to the résumé and the engineering decisions", async () => {
    await renderHome("fa");

    const hiring = screen.getByRole("region", { name: "ببینید چطور کار می‌کنم" });
    expect(within(hiring).getByRole("link", { name: "رزومه" })).toHaveAttribute(
      "href",
      "/fa/resume",
    );
    expect(within(hiring).getByRole("link", { name: "تصمیم‌های مهندسی" })).toHaveAttribute(
      "href",
      "/fa/decisions",
    );
  });

  it("sends clients to the contact form with the project type chosen, and to the services", async () => {
    await renderHome("en");

    const project = screen.getByRole("region", { name: "Let's build it together" });
    expect(within(project).getByRole("link", { name: "Start a project" })).toHaveAttribute(
      "href",
      "/en/contact?type=project",
    );
    expect(within(project).getByRole("link", { name: "Services" })).toHaveAttribute(
      "href",
      "/en/services",
    );
  });

  it("says what I build with AI, and that this site's own assistant isn't there while it is off", async () => {
    await renderHome("en");

    const ai = screen.getByRole("region", {
      name: "AI as a part of the system, not a box beside it",
    });
    const [llm, rag, assistant] = within(ai).getAllByRole("listitem");
    expect(llm).toHaveTextContent("Sales analysis with an LLM");
    expect(rag).toHaveTextContent("RAG");
    expect(within(assistant as HTMLElement).getByText("In progress")).toBeInTheDocument();
    expect(within(ai).getAllByText("In progress")).toHaveLength(1);
    expect(within(ai).queryByRole("button")).toBeNull();
    expect(within(ai).queryByRole("link")).toBeNull();
  });

  it("opens this site's own assistant in the AI card, and hides it again with its state", async () => {
    site.features.assistant = true;
    await renderHome("en");

    const ai = screen.getByRole("region", {
      name: "AI as a part of the system, not a box beside it",
    });
    expect(within(ai).queryByText("In progress")).toBeNull();
    expect(within(ai).getByRole("link", { name: "On its own page" })).toHaveAttribute(
      "href",
      "/en/assistant",
    );
    expect(within(ai).queryByRole("textbox")).toBeNull();

    const button = within(ai).getByRole("button", { name: "Ask the assistant" });
    expect(button).toHaveAttribute("aria-expanded", "false");
    fireEvent.click(button);
    const field = await within(ai).findByRole("textbox", { name: "Your question" });
    fireEvent.change(field, { target: { value: "Half a question" } });
    expect(button).toHaveAttribute("aria-expanded", "true");

    fireEvent.click(within(ai).getByRole("button", { name: "Close the assistant" }));
    expect(within(ai).queryByRole("textbox")).toBeNull();
    fireEvent.click(button);
    expect(within(ai).getByRole("textbox")).toHaveValue("Half a question");
  });

  it.each(["Featured projects", "Live demo", "Latest posts"])(
    "marks the %s card as in progress instead of showing sample data",
    async (title) => {
      await renderHome("en");

      expect(
        within(screen.getByRole("region", { name: title })).getByText("In progress"),
      ).toBeInTheDocument();
    },
  );

  it("shows the featured projects, and only those, in the place of the in-progress card", async () => {
    projects = [project(1, true), project(2, false), project(3, true)];
    await renderHome("en");

    const featured = screen.getByRole("region", { name: "Featured projects" });
    const cards = within(featured).getAllByRole("article");
    expect(cards.map((card) => within(card).getByRole("heading").textContent)).toEqual([
      "Project 1",
      "Project 3",
    ]);
    expect(within(featured).queryByText("In progress")).toBeNull();
    expect(within(featured).getByRole("link", { name: "All projects" })).toHaveAttribute(
      "href",
      "/en/projects",
    );
    expect(screen.getByRole("region", { name: "Live demo" })).toBeInTheDocument();
  });

  it("leads the demo card to every demo, each once, and marks its data as a sandbox", async () => {
    projects = [
      project(1, false),
      { ...project(2, false), demoKey: "gym" },
      { ...project(3, false), demoKey: "cinema" },
      { ...project(4, false), demoKey: "gym" },
    ];
    await renderHome("fa");

    const demo = screen.getByRole("region", { name: "دموی زنده" });
    const links = within(demo).getAllByRole("link");
    expect(links.map((link) => [link.textContent, link.getAttribute("href")])).toEqual([
      ["پشت پیشخوان بنشینید", "/fa/projects/project-2#demo"],
      ["صندلی انتخاب کنید", "/fa/projects/project-3#demo"],
    ]);
    expect(within(demo).getByText("دموی زنده — داده‌های آزمایشی")).toBeInTheDocument();
    expect(within(demo).queryByText("در حال ساخت")).toBeNull();
  });
});
