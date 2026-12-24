"use client";

import { useTranslations } from "next-intl";
import { type ReactNode, useId } from "react";
import { Checkbox } from "@/components/ui/Checkbox";
import { projectLimits, type TechCategory, type TechOption } from "@/lib/admin/projects";
import { FieldGroup } from "./FieldGroup";

const categories: readonly TechCategory[] = ["backend", "frontend", "database", "devops"];

type TechStackFieldProps = {
  options: TechOption[];
  value: string[];
  error?: string;
  onChange: (value: string[]) => void;
};

/**
 * The project's technologies as checkboxes, grouped like the home page's keyboard. Checking one adds it at the end,
 * so the order of an existing project stays. An id the résumé doesn't list any more is still shown: the API refuses
 * to save it, and what isn't visible can't be unchecked.
 */
export function TechStackField({ options, value, error, onChange }: TechStackFieldProps) {
  const t = useTranslations("admin.projects.form");
  const tCategories = useTranslations("home.stack.categories");
  const unknown = value.filter((id) => !options.some((option) => option.id === id));

  const checkbox = ({ id, name }: Pick<TechOption, "id" | "name">) => (
    <Checkbox
      key={id}
      name="techStack"
      value={id}
      label={name}
      checked={value.includes(id)}
      onChange={(event) =>
        onChange(event.target.checked ? [...value, id] : value.filter((other) => other !== id))
      }
    />
  );

  return (
    <FieldGroup
      legend={t("tech")}
      hint={t("techHint", { max: projectLimits.techStack })}
      error={error}
    >
      <div className="grid gap-6 sm:grid-cols-2 lg:grid-cols-4">
        {categories.map((category) => (
          <TechGroup key={category} title={tCategories(category)}>
            {options.filter((option) => option.category === category).map(checkbox)}
          </TechGroup>
        ))}
        {unknown.length > 0 && (
          <TechGroup title={t("techUnknown")}>
            {unknown.map((id) => checkbox({ id, name: id }))}
          </TechGroup>
        )}
      </div>
    </FieldGroup>
  );
}

function TechGroup({ title, children }: { title: string; children: ReactNode }) {
  const id = useId();

  return (
    <div role="group" aria-labelledby={id} className="flex flex-col gap-2">
      <p id={id} className="text-sm text-muted">
        {title}
      </p>
      {children}
    </div>
  );
}
