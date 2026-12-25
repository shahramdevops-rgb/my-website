"use client";

import { useLocale, useTranslations } from "next-intl";
import { type KeyboardEvent, useId, useState } from "react";
import { Alert } from "@/components/ui/Alert";
import { Button } from "@/components/ui/Button";
import { FormField } from "@/components/ui/FormField";
import type { Answer } from "@/lib/assistant/answer";
import { questionMaxLength } from "@/lib/assistant/ask";
import { withoutCitations } from "@/lib/assistant/citations";
import { formatNumber } from "@/lib/format/number";
import { AnswerView } from "./AnswerView";
import { useAssistant } from "./useAssistant";

/**
 * Keys of `assistant.examples`. Whoever clicks one must get an answer, so they are among the questions the search is tested
 * with (`isExample` in the API's questions.json): change them in both places.
 */
const examples = ["seat", "ai", "gym", "software"] as const;

/** Enter sends, as in every chat; Shift+Enter starts a new line. Not while an input method still builds a letter. */
function sendOnEnter(event: KeyboardEvent<HTMLTextAreaElement>) {
  if (event.key !== "Enter" || event.shiftKey || event.nativeEvent.isComposing) return;
  event.preventDefault();
  event.currentTarget.form?.requestSubmit();
}

/**
 * The public assistant (P12-T9, ADR-030): one question, one answer from this site's text with its sources. What it is and
 * where a question goes stands above the field, so everybody has read it before the first one.
 */
export function Assistant() {
  const locale = useLocale();
  const t = useTranslations("assistant");
  const examplesId = useId();
  const { answer, ask, stop } = useAssistant();
  const [isEmpty, setIsEmpty] = useState(false);

  function send(form: FormData) {
    const question = String(form.get("question") ?? "").trim();
    setIsEmpty(!question);
    if (question) void ask(question);
  }

  function pick(question: string) {
    setIsEmpty(false);
    void ask(question);
  }

  return (
    <div className="flex flex-col gap-6">
      <Alert title={t("notice.title")}>{t("notice.body")}</Alert>

      {/* An action, not onSubmit: until the page's code runs, the browser would send the form itself and put the question
          into the address. With an action React keeps it until then. It also empties the field afterwards. */}
      <form action={send} className="flex flex-col items-start gap-4">
        <div className="w-full">
          <FormField
            multiline
            name="question"
            label={t("form.question")}
            hint={t("form.hint", { max: formatNumber(questionMaxLength, locale) })}
            error={isEmpty ? t("form.empty") : undefined}
            rows={2}
            maxLength={questionMaxLength}
            dir="auto"
            enterKeyHint="send"
            autoComplete="off"
            onKeyDown={sendOnEnter}
          />
        </div>
        <Button type="submit">{t("form.send")}</Button>
      </form>

      <div>
        <p id={examplesId} className="text-sm font-medium text-text">
          {t("examples.title")}
        </p>
        <ul role="list" aria-labelledby={examplesId} className="mt-2 flex flex-wrap gap-2">
          {examples.map((example) => (
            <li key={example}>
              <button
                type="button"
                onClick={() => pick(t(`examples.${example}`))}
                className="rounded-2xl border border-border px-3 py-1.5 text-start text-sm text-muted hover:border-accent hover:text-text"
              >
                {t(`examples.${example}`)}
              </button>
            </li>
          ))}
        </ul>
      </div>

      {answer && (
        <AnswerView
          key={answer.id}
          answer={answer}
          onStop={stop}
          onRetry={() => void ask(answer.question)}
        />
      )}
      <Announcement answer={answer} isEmpty={isEmpty} />
    </div>
  );
}

/**
 * What a screen reader says by itself: that the search and the writing began, and the answer once, when it is complete.
 * Read out piece by piece as it streams, it would be a row of torn words. A failure speaks for itself (Alert).
 */
function Announcement({ answer, isEmpty }: { answer: Answer | null; isEmpty: boolean }) {
  const t = useTranslations("assistant");

  function words(): string {
    if (isEmpty) return t("form.empty");
    switch (answer?.state) {
      case "searching":
        return t("status.searching");
      case "writing":
        return t("status.writing");
      case "answered":
        return withoutCitations(answer.text);
      case "notFound":
        return t.markup("notFound", { contact: (contact) => contact });
      case "stopped":
        return t("stopped");
      default:
        return "";
    }
  }

  return (
    <p role="status" data-testid="assistant-announcement" className="sr-only">
      {words()}
    </p>
  );
}
