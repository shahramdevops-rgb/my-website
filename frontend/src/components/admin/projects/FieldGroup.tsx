import { type ReactNode, useId } from "react";
import { cn } from "@/lib/ui/cn";

type FieldGroupProps = {
  legend: string;
  hint?: string;
  error?: string;
  className?: string;
  children: ReactNode;
};

/**
 * A field made of several controls (the technologies, the cover): one name, hint and error for all of them.
 * `aria-invalid` isn't allowed on a group, so an invalid one carries `data-invalid`; with tabIndex -1 the form can
 * still move the focus to it after a failed save.
 */
export function FieldGroup({ legend, hint, error, className, children }: FieldGroupProps) {
  const id = useId();
  const hintId = `${id}-hint`;
  const errorId = `${id}-error`;

  return (
    <fieldset
      tabIndex={error ? -1 : undefined}
      data-invalid={error ? true : undefined}
      aria-describedby={cn(hint && hintId, error && errorId) || undefined}
      className={cn("min-w-0", className)}
    >
      <legend className="text-sm font-medium text-text">{legend}</legend>
      {hint && (
        <p id={hintId} className="mt-1 text-sm text-muted">
          {hint}
        </p>
      )}
      {error && (
        <p id={errorId} className="mt-1 text-sm text-danger">
          {error}
        </p>
      )}
      <div className="mt-3">{children}</div>
    </fieldset>
  );
}
