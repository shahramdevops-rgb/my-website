import { readFileSync } from "node:fs";
import { join } from "node:path";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { askAssistant, questionMaxLength } from "./ask";

const api = vi.hoisted(() => ({ POST: vi.fn() }));
vi.mock("@/lib/api/browser", () => ({ browserApi: api }));

const passages = { type: "passages", passages: [] };
const text = { type: "text", text: "Hello" };
const done = { type: "done", outcome: "answered", cited: [], facts: {} };

function answerWith(...events: object[]) {
  const body = events.map((event) => `data: ${JSON.stringify(event)}\n\n`).join("");
  api.POST.mockResolvedValue({ data: new Response(body).body, response: { status: 200 } });
}

async function ask(signal = new AbortController().signal) {
  const events: unknown[] = [];
  for await (const event of askAssistant("Hi?", "en", signal)) events.push(event);
  return events;
}

beforeEach(() => void api.POST.mockReset());

describe("askAssistant", () => {
  it("sends question and language and hands on every part", async () => {
    answerWith(passages, text, done);

    expect(await ask()).toEqual([passages, text, done]);
    expect(api.POST).toHaveBeenCalledWith(
      "/api/assistant/messages",
      expect.objectContaining({ body: { language: "en", question: "Hi?" } }),
    );
  });

  it("says that an answer without an end broke off", async () => {
    answerWith(passages, text);

    expect(await ask()).toEqual([passages, text, { type: "failed", reason: "unavailable" }]);
  });

  it.each([
    [429, "rateLimited"],
    [404, "unavailable"],
    [500, "unavailable"],
  ])("turns a refusal with %i into %s", async (status, reason) => {
    api.POST.mockResolvedValue({ error: {}, response: { status } });

    expect(await ask()).toEqual([{ type: "failed", reason }]);
  });

  it("turns a request that got no answer into a failure, but a stopped one into silence", async () => {
    const stopped = new AbortController();
    api.POST.mockRejectedValue(new TypeError("Failed to fetch"));

    expect(await ask()).toEqual([{ type: "failed", reason: "unavailable" }]);
    stopped.abort();
    expect(await ask(stopped.signal)).toEqual([]);
  });

  it("knows the API's limit for a question", () => {
    // Vitest runs from frontend/; the back-end is next to it in the repository.
    const service = readFileSync(
      join(process.cwd(), "../src/PersonalSite.Application/Assistant/AssistantService.cs"),
      "utf8",
    );

    expect(service).toContain(`QuestionMaxLength = ${questionMaxLength};`);
  });
});
