import { readFileSync } from "node:fs";
import { join } from "node:path";
import { act, fireEvent, render, screen, within } from "@testing-library/react";
import { NextIntlClientProvider } from "next-intl";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { AssistantEvent, AssistantPassage } from "@/lib/assistant/ask";
import type { Locale } from "@/lib/i18n/config";
import en from "../../../messages/en.json";
import fa from "../../../messages/fa.json";
import { Assistant } from "./Assistant";

const api = vi.hoisted(() => ({ POST: vi.fn() }));
vi.mock("@/lib/api/browser", () => ({ browserApi: api }));

type Sent = { body: { language: string; question: string }; signal: AbortSignal };

/** The API's side of one question: the test sends the parts of the answer when it wants to. */
class Connection {
  private readonly encoder = new TextEncoder();
  private controller!: ReadableStreamDefaultController<Uint8Array>;
  readonly body = new ReadableStream<Uint8Array>({
    start: (controller) => void (this.controller = controller),
  });

  constructor(readonly sent: Sent) {
    // As fetch does: an aborted request breaks its answer off.
    sent.signal.addEventListener("abort", () => this.controller.error(sent.signal.reason));
  }

  send = (...events: AssistantEvent[]) =>
    act(async () => {
      for (const event of events)
        this.controller.enqueue(this.encoder.encode(`data: ${JSON.stringify(event)}\n\n`));
    });

  breakOff = () => act(async () => this.controller.close());
}

let connections: Connection[] = [];
const api1 = () => connections[0] as Connection;
const api2 = () => connections[1] as Connection;

beforeEach(() => {
  connections = [];
  api.POST.mockReset();
  api.POST.mockImplementation(async (_path: string, sent: Sent) => {
    const connection = new Connection(sent);
    connections.push(connection);
    return { data: connection.body, response: { status: 200 } };
  });
});

const passage = (number: number, path: string, title: string): AssistantPassage => ({
  number,
  path,
  title,
  heading: `Part ${number}`,
  text: `Text ${number}`,
  similarity: 0.84,
});
const passages: AssistantEvent = {
  type: "passages",
  passages: [
    passage(1, "/about", "About"),
    passage(2, "/resume", "Resume"),
    passage(3, "/resume", "Resume"),
  ],
};
const text = (words: string): AssistantEvent => ({ type: "text", text: words });
const done = (
  outcome: "answered" | "notFound",
  cited: number[] = [],
  facts: object = {},
): AssistantEvent => ({
  type: "done",
  outcome,
  cited,
  facts: {
    embeddingMs: 12,
    searchMs: 3,
    model: "test-model",
    firstTextMs: 640,
    modelMs: 2310,
    inputTokens: 1830,
    outputTokens: 64,
    ...facts,
  },
});

function renderAssistant(locale: Locale = "en") {
  render(
    <NextIntlClientProvider locale={locale} messages={{ en, fa }[locale]}>
      <Assistant />
    </NextIntlClientProvider>,
  );
}

const field = () => screen.getByRole<HTMLTextAreaElement>("textbox");

async function ask(question: string) {
  fireEvent.change(field(), { target: { value: question } });
  await act(async () => void fireEvent.keyDown(field(), { key: "Enter" }));
}

const answer = (question: string) => screen.getByRole("region", { name: question });
const announced = () => screen.getByTestId("assistant-announcement");
const links = (container: HTMLElement) =>
  within(container)
    .queryAllByRole("link")
    .map((link) => [
      link.getAttribute("aria-label") ?? link.textContent,
      link.getAttribute("href"),
    ]);

describe("Assistant", () => {
  it("says what it is and where a question goes before the first one", () => {
    renderAssistant();

    expect(screen.getByText("You are asking an AI")).toBeInTheDocument();
    expect(screen.getByText(/can be wrong/)).toHaveTextContent("an AI service outside this site");
    expect(api.POST).not.toHaveBeenCalled();
  });

  it("shows the answer while it is written, with links to its sources", async () => {
    renderAssistant();
    await ask("Where did you study?");
    const region = answer("Where did you study?");

    expect(api1().sent.body).toEqual({ language: "en", question: "Where did you study?" });
    expect(field()).toHaveValue("");
    expect(region).toHaveFocus();
    expect(region).toHaveTextContent("Searching the text of this site…");

    await api1().send(passages, text("Studied electronics [2"));
    expect(region).toHaveTextContent("Studied electronicsWriting the answer…");
    expect(announced()).toHaveTextContent("Writing the answer…");

    await api1().send(text("]. Builds systems [1, 9]."), done("answered", [2, 1]));
    expect(links(region)).toEqual([
      ["Source 2: Resume", "/en/resume"],
      ["Source 1: About", "/en/about"],
      ["Resume", "/en/resume"],
      ["About", "/en/about"],
    ]);
    expect(within(region).queryByRole("button", { name: "Stop" })).toBeNull();
    expect(announced()).toHaveTextContent("Studied electronics. Builds systems.");
  });

  it("answers in the page's language, with its digits", async () => {
    renderAssistant("fa");
    await ask("Where did you study?");
    await api1().send(passages, text("برق خوانده است [۲]."), done("answered", [2]));

    expect(api1().sent.body.language).toBe("fa");
    const region = answer("Where did you study?");
    expect(within(region).getByRole("link", { name: "منبع ۲: Resume" })).toHaveTextContent("۲");
    expect(within(region).getByText("۲٬۳۱۰ میلی‌ثانیه")).toBeInTheDocument();
  });

  it("tells how the answer came about, and leaves out what wasn't measured", async () => {
    renderAssistant();
    await ask("Hi?");
    await api1().send(
      passages,
      text("Yes [2]."),
      done("answered", [2], { inputTokens: null, outputTokens: null }),
    );

    const how = screen.getByText("How was this answered?").closest("details") as HTMLElement;
    expect(within(how).getByText("Whole answer from the model").parentElement).toHaveTextContent(
      "2,310 ms",
    );
    expect(within(how).getByText("test-model")).toBeInTheDocument();
    expect(within(how).queryByText("Tokens read / written")).toBeNull();
    const read = within(how).getAllByRole("listitem");
    expect(read).toHaveLength(3);
    expect(read[1]).toHaveTextContent("2. Resume · Part 2similarity 0.840 · used in the answer");
    expect(read[0]).not.toHaveTextContent("used in the answer");
  });

  it("stops when asked to, keeps what is there, and doesn't lose the focus", async () => {
    renderAssistant();
    await ask("Hi?");
    await api1().send(passages, text("Half an"));
    const stop = screen.getByRole("button", { name: "Stop" });
    stop.focus();

    await act(async () => void fireEvent.click(stop));

    expect(api1().sent.signal.aborted).toBe(true);
    expect(answer("Hi?")).toHaveTextContent("Half anStopped. This answer isn't finished.");
    expect(answer("Hi?")).toHaveFocus();
    expect(screen.queryByRole("alert")).toBeNull();
  });

  it("lets the next question replace one that is still being answered", async () => {
    renderAssistant();
    await ask("First?");
    await api1().send(passages, text("Old words"));

    await act(
      async () =>
        void fireEvent.click(
          screen.getByRole("button", { name: "Which AI projects have you done?" }),
        ),
    );
    await api2().send(passages, text("New words [1]."), done("answered", [1]));

    expect(api1().sent.signal.aborted).toBe(true);
    expect(screen.queryByText(/Old words/)).toBeNull();
    expect(answer("Which AI projects have you done?")).toHaveTextContent("New words");
  });

  it("sends the visitor to me when the site doesn't know", async () => {
    renderAssistant();
    await ask("How is the weather?");
    await api1().send(passages, done("notFound"));

    expect(links(answer("How is the weather?"))).toEqual([
      ["ask me directly", "/en/contact"],
      ["About", "/en/about"],
      ["Resume", "/en/resume"],
    ]);
    expect(announced()).toHaveTextContent("You can ask me directly.");
  });

  it("says when today's budget is spent, and still shows the pages it found", async () => {
    renderAssistant();
    await ask("Hi?");
    await api1().send(passages, { type: "failed", reason: "budgetSpent" });

    expect(answer("Hi?")).toHaveTextContent("today's are used up");
    expect(links(answer("Hi?")).map(([name]) => name)).toEqual(["About", "Resume"]);
    expect(screen.queryByRole("button", { name: "Try again" })).toBeNull();
  });

  it("keeps the beginning of an answer that breaks off and offers another try", async () => {
    renderAssistant();
    await ask("Hi?");
    await api1().send(passages, text("Half an"));
    await api1().breakOff();

    expect(screen.getByRole("alert")).toHaveTextContent("The answer broke off here.");
    expect(answer("Hi?")).toHaveTextContent("Half an");

    await act(async () => void fireEvent.click(screen.getByRole("button", { name: "Try again" })));
    expect(api2().sent.body.question).toBe("Hi?");
    expect(screen.queryByRole("alert")).toBeNull();
  });

  it("asks for a question instead of sending an empty one", async () => {
    renderAssistant();
    await ask("   ");

    expect(field()).toBeInvalid();
    expect(field()).toHaveAccessibleDescription(/Write a question first/);
    expect(announced()).toHaveTextContent("Write a question first.");
    expect(api.POST).not.toHaveBeenCalled();
  });

  it("offers only examples the search is tested with", () => {
    // Vitest runs from frontend/; the back-end is next to it in the repository.
    const tested = JSON.parse(
      readFileSync(
        join(process.cwd(), "../tests/PersonalSite.UnitTests/Search/questions.json"),
        "utf8",
      ),
    ) as { en: string; fa: string; isExample?: boolean }[];
    const examples = tested.filter(({ isExample }) => isExample);

    expect(Object.values(en.assistant.examples).sort()).toEqual(
      ["For example", ...examples.map((question) => question.en)].sort(),
    );
    expect(Object.values(fa.assistant.examples).sort()).toEqual(
      ["برای نمونه", ...examples.map((question) => question.fa)].sort(),
    );
  });

  it("starts a new line with Shift+Enter", () => {
    renderAssistant();
    fireEvent.change(field(), { target: { value: "One" } });

    // false would mean that the browser's own reaction, the new line, was prevented.
    expect(fireEvent.keyDown(field(), { key: "Enter", shiftKey: true })).toBe(true);
    expect(api.POST).not.toHaveBeenCalled();
  });
});
