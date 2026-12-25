"use client";

import dynamic from "next/dynamic";
import { useTranslations } from "next-intl";
import { type ReactNode, useId, useState } from "react";
import { Button } from "@/components/ui/Button";
import { Link } from "@/lib/i18n/navigation";

// A chunk of its own, asked for by the first click: most visitors of the home page never open it.
const Assistant = dynamic(() => import("./Assistant").then((module) => module.Assistant), {
  loading: Loading,
});

function Loading() {
  const t = useTranslations("home.ai.assistant");
  return (
    <p role="status" className="text-sm text-muted">
      {t("loading")}
    </p>
  );
}

type AssistantDisclosureProps = {
  /** The other items of the AI card's list, rendered on the server. */
  children: ReactNode;
  /** The words of the assistant's own item. */
  intro: ReactNode;
  listClassName: string;
  itemClassName: string;
};

/**
 * The AI card's list while the assistant is switched on: its item gets the button, and the assistant opens under the list,
 * over the card's whole width. Closed again it is only hidden, so an answer is still there the next time.
 */
export function AssistantDisclosure({
  children,
  intro,
  listClassName,
  itemClassName,
}: AssistantDisclosureProps) {
  const t = useTranslations("home.ai.assistant");
  const panelId = useId();
  const [state, setState] = useState<"new" | "open" | "closed">("new");
  const isOpen = state === "open";

  return (
    <>
      <ul role="list" className={listClassName}>
        {children}
        <li className={itemClassName}>
          {intro}
          <div className="mt-4 flex flex-wrap items-center gap-x-5 gap-y-2">
            <Button
              aria-expanded={isOpen}
              aria-controls={state === "new" ? undefined : panelId}
              onClick={() => setState(isOpen ? "closed" : "open")}
            >
              {t(isOpen ? "close" : "open")}
            </Button>
            <Link
              href="/assistant"
              className="text-sm text-accent underline-offset-4 hover:underline"
            >
              {t("page")}
            </Link>
          </div>
        </li>
      </ul>
      {state !== "new" && (
        <div id={panelId} hidden={!isOpen} className="mt-8 border-t border-border pt-8">
          <Assistant />
        </div>
      )}
    </>
  );
}
