"use client";

import { useTranslations } from "next-intl";
import { useEffect, useId, useRef } from "react";
import { buttonClassName } from "@/components/ui/button-styles";

type DeleteProjectDialogProps = {
  title: string;
  /** Called once, when the dialog has closed: with true only after the delete button. */
  onClose: (confirmed: boolean) => void;
};

/**
 * Asks before a project is deleted. The browser's own <dialog>: showModal() keeps the focus inside, makes the page
 * behind it inert, closes on Escape and gives the focus back to the button that opened it. A form with
 * method="dialog" doesn't send anything: it closes the dialog and leaves the pressed button's value in
 * `returnValue` (Escape leaves it empty, which counts as "no").
 */
export function DeleteProjectDialog({ title, onClose }: DeleteProjectDialogProps) {
  const t = useTranslations("admin.projects.deleteDialog");
  const ref = useRef<HTMLDialogElement>(null);
  const id = useId();

  useEffect(() => {
    const dialog = ref.current;
    // Strict Mode runs effects twice; showModal() throws on a dialog that is already open.
    if (dialog && !dialog.open) dialog.showModal();
  }, []);

  return (
    <dialog
      ref={ref}
      aria-labelledby={`${id}-title`}
      aria-describedby={`${id}-description`}
      onClose={(event) => onClose(event.currentTarget.returnValue === "delete")}
      className="m-auto w-[calc(100%-2rem)] max-w-md rounded-2xl border border-border bg-surface p-6 text-text backdrop:bg-bg/80"
    >
      <h2 id={`${id}-title`} className="text-xl font-bold">
        {t("title", { title })}
      </h2>
      <p id={`${id}-description`} className="mt-3 text-sm text-muted">
        {t("description")}
      </p>
      <form method="dialog" className="mt-6 flex flex-wrap justify-end gap-3">
        {/* First, so it has the focus when the dialog opens: Enter pressed by reflex keeps the project. */}
        <button value="cancel" className={buttonClassName("ghost")}>
          {t("cancel")}
        </button>
        <button value="delete" className={buttonClassName("danger")}>
          {t("confirm")}
        </button>
      </form>
    </dialog>
  );
}
