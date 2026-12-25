import { useLocale } from "next-intl";
import { useEffect, useRef, useState } from "react";
import { type Answer, isRunning, newAnswer, withEvent } from "@/lib/assistant/answer";
import { askAssistant } from "@/lib/assistant/ask";

/** The assistant's one question at a time: the next one replaces it, because the assistant remembers nothing anyway. */
export function useAssistant() {
  const locale = useLocale();
  const [answer, setAnswer] = useState<Answer | null>(null);
  const request = useRef<AbortController | null>(null);

  // Whoever leaves the page doesn't need the rest: the API then stops the model, which costs money for every word.
  useEffect(() => () => request.current?.abort(), []);

  async function ask(question: string) {
    request.current?.abort();
    const { signal } = (request.current = new AbortController());
    setAnswer((shown) => newAnswer((shown?.id ?? 0) + 1, question));

    // Nothing comes any more once it is aborted, so an old answer can't write into a new one.
    for await (const event of askAssistant(question, locale, signal)) {
      setAnswer((shown) => shown && withEvent(shown, event));
    }
  }

  function stop() {
    request.current?.abort();
    setAnswer((shown) => (shown && isRunning(shown) ? { ...shown, state: "stopped" } : shown));
  }

  return { answer, ask, stop };
}
