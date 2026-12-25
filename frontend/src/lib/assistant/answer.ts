// One question and what has arrived of its answer, without React (P12-T9).
import type { askAssistant, AssistantFacts, AssistantFailure, AssistantPassage } from "./ask";

type AnswerEvent = ReturnType<typeof askAssistant> extends AsyncGenerator<infer T> ? T : never;

export type Answer = {
  /** Tells two askings of the same question apart. */
  id: number;
  question: string;
  /** `searching` until the passages are there, `writing` until the last word; the others are final. */
  state: "searching" | "writing" | "answered" | "notFound" | "stopped" | "failed";
  /** What the search found and the model got to read, best first. */
  passages: readonly AssistantPassage[];
  text: string;
  /** Numbers of the passages the text refers to; known at the end. */
  cited: readonly number[];
  facts: AssistantFacts | null;
  failure: AssistantFailure | null;
};

export function newAnswer(id: number, question: string): Answer {
  return {
    id,
    question,
    state: "searching",
    passages: [],
    text: "",
    cited: [],
    facts: null,
    failure: null,
  };
}

export function isRunning({ state }: Answer): boolean {
  return state === "searching" || state === "writing";
}

export function withEvent(answer: Answer, event: AnswerEvent): Answer {
  switch (event.type) {
    case "passages":
      return { ...answer, state: "writing", passages: event.passages };
    case "text":
      return { ...answer, text: answer.text + event.text };
    case "done":
      return { ...answer, state: event.outcome, cited: event.cited, facts: event.facts };
    case "failed":
      return { ...answer, state: "failed", failure: event.reason };
    default:
      // A kind of event this version of the page doesn't know yet.
      return answer;
  }
}

/** The passages the answer refers to, in the order in which it does. */
export function sourcesOf({ passages, cited }: Answer): AssistantPassage[] {
  return cited.flatMap((number) => passages.find((passage) => passage.number === number) ?? []);
}

const relatedCount = 3;

/** The pages the best passages are from, each once: worth a look when the answer names no source or there is none. */
export function relatedPages({ passages }: Answer): AssistantPassage[] {
  return passages
    .filter(({ path }, index) => passages.findIndex((other) => other.path === path) === index)
    .slice(0, relatedCount);
}
