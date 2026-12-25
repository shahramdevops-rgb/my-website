import { browserApi } from "@/lib/api/browser";
import { readEventStream } from "@/lib/api/event-stream";
import type { components } from "@/lib/api/schema";
import type { Locale } from "@/lib/i18n/config";

export type AssistantEvent = components["schemas"]["AssistantEvent"];
export type AssistantPassage = components["schemas"]["AssistantPassage"];
export type AssistantFacts = components["schemas"]["AssistantFacts"];

/** Why there is no (complete) answer; keys of `assistant.failures`. The API's reasons, and its refusal with a 429. */
export type AssistantFailure = components["schemas"]["AssistantFailure"] | "rateLimited";

/** The API's limit (`AssistantService.QuestionMaxLength`): checked there, repeated here only to stop typing early. */
export const questionMaxLength = 300;

/**
 * Asks one question and hands on the parts of the answer as they come (architecture.md §5.7). Never throws: the last part
 * is always `done` or `failed`, also when the API refuses, can't be reached or breaks off. Only after `signal` was
 * aborted it just ends, because then nobody is waiting any more.
 */
export async function* askAssistant(
  question: string,
  language: Locale,
  signal: AbortSignal,
): AsyncGenerator<AssistantEvent | { type: "failed"; reason: AssistantFailure }> {
  try {
    const { data, response } = await browserApi.POST("/api/assistant/messages", {
      body: { language, question },
      parseAs: "stream",
      signal,
    });
    if (response.status === 429) {
      yield { type: "failed", reason: "rateLimited" };
      return;
    }
    if (data) {
      for await (const event of readEventStream<AssistantEvent>(data)) {
        yield event;
        if (event.type === "done" || event.type === "failed") return;
      }
    }
  } catch {
    if (signal.aborted) return;
  }
  yield { type: "failed", reason: "unavailable" };
}
