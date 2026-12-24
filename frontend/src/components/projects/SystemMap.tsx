import { useTranslations } from "next-intl";
import { Fragment } from "react";
import { categoryColors } from "@/components/keyboard/category-colors";
import { CategoryMark } from "@/components/keyboard/CategoryLegend";
import type { TechCategory } from "@/lib/keyboard/keycaps";
import type { ProjectTech } from "@/lib/projects/get-projects";
import { cn } from "@/lib/ui/cn";

// The way of a request: what the visitor sees, the API, the data. DevOps carries all of them, so it lies underneath.
const requestPath: readonly TechCategory[] = ["frontend", "backend", "database"];

// Whole class names (Tailwind scans the source).
const columns = ["", "@sm:grid-cols-1", "@sm:grid-cols-2", "@sm:grid-cols-3"] as const;

/**
 * What a project is made of, drawn from its tech stack and the résumé's categories in the keyboard's colors: the
 * picture of a project that has no cover, and the first thing on its case study. It can't show a part the project
 * doesn't have (ADR-018). In a narrow card (container query, not screen width) the parts stand below each other.
 */
export function SystemMap({ tech, title }: { tech: ProjectTech[]; title: string }) {
  const t = useTranslations();
  const names = (category: TechCategory) =>
    tech.filter((item) => item.category === category).map((item) => item.name);
  const path = requestPath.filter((category) => names(category).length > 0);
  const parts = names("devops").length > 0 ? [...path, "devops" as const] : path;
  if (parts.length === 0) return null;

  return (
    <div className="@container">
      <ul
        role="list"
        aria-label={t("projects.systemMap", { title })}
        className={cn("grid gap-x-4 gap-y-2.5", columns[path.length])}
      >
        {parts.map((category, index) => (
          <li
            key={category}
            className={cn(
              "relative rounded-xl px-3 py-2",
              categoryColors[category].body,
              category === "devops" && "col-span-full",
              // The line from the part before: down on a narrow card, along the row on a wide one.
              category !== "devops" &&
                index > 0 &&
                "before:absolute before:start-5 before:-top-2.5 before:h-2.5 before:w-px before:bg-muted @sm:before:-start-4 @sm:before:top-1/2 @sm:before:h-px @sm:before:w-4",
            )}
          >
            <span className="flex items-center gap-1.5 text-xs text-muted">
              <CategoryMark category={category} className="size-2" />
              {t(`home.stack.categories.${category}`)}
            </span>
            <p className="text-sm leading-6 text-text">
              {/* One left-to-right run: on a Persian page "C# · .NET" would otherwise show as "NET. · #C". */}
              <bdi dir="ltr">
                {names(category).map((name, position, all) => (
                  <Fragment key={name}>
                    {/* A line break only between names, after the dot. */}
                    {position > 0 && " "}
                    <span className="whitespace-nowrap">
                      {name}
                      {position < all.length - 1 && " ·"}
                    </span>
                  </Fragment>
                ))}
              </bdi>
            </p>
          </li>
        ))}
      </ul>
    </div>
  );
}
