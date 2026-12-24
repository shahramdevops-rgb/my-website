import { type ComponentProps, useId } from "react";
import { cn } from "@/lib/ui/cn";

type CheckboxProps = Omit<ComponentProps<"input">, "type" | "id"> & {
  label: string;
  /** Help or the reason it is disabled, under the label. */
  hint?: string;
};

/** A checkbox with its label beside it; the whole label is clickable. */
export function Checkbox({ label, hint, className, ...input }: CheckboxProps) {
  const id = useId();
  const hintId = `${id}-hint`;

  return (
    <div className={cn("flex items-start gap-2.5", className)}>
      {/* The native control, tinted: it keeps the keyboard, high-contrast mode and the check mark for free. */}
      <input
        type="checkbox"
        {...input}
        id={id}
        aria-describedby={hint ? hintId : undefined}
        className="mt-0.5 size-4 shrink-0 accent-accent disabled:opacity-50"
      />
      <div>
        {/* dir="auto": "C#" on a Persian page keeps its "#" at the end (see Tag). */}
        <label htmlFor={id} dir="auto" className="block text-sm text-text">
          {label}
        </label>
        {hint && (
          <p id={hintId} className="text-sm text-muted">
            {hint}
          </p>
        )}
      </div>
    </div>
  );
}
