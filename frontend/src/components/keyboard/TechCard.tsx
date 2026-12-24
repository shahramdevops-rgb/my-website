import type { Keycap } from "@/lib/keyboard/keycaps";
import { CategoryMark } from "./CategoryLegend";

type TechCardProps = {
  keycap: Keycap;
  /** The keycap's category, localized ("Back-end"). */
  categoryLabel: string;
  usedInLabel: string;
  noProjectsLabel: string;
};

/**
 * The glass card a keycap opens: what the technology is and where the résumé used it (P6 links real projects).
 * Translucent with a blur, so the keyboard stays visible behind it; the surface is opaque enough that text keeps
 * the contrast of text on `surface` (contrast.test.ts).
 */
export function TechCard({ keycap, categoryLabel, usedInLabel, noProjectsLabel }: TechCardProps) {
  return (
    <div className="rounded-xl border border-border bg-surface/90 px-4 py-3 shadow-lg backdrop-blur-md">
      <div className="flex flex-wrap items-baseline justify-between gap-x-3">
        {/* <bdi>: "C#" keeps its order on a Persian page, while the heading still aligns with the page. */}
        <h3 className="text-lg font-bold">
          <bdi>{keycap.name}</bdi>
        </h3>
        <p className="flex items-center gap-1.5 text-xs font-medium text-muted">
          <CategoryMark category={keycap.category} />
          {categoryLabel}
        </p>
      </div>
      <p className="mt-1 text-sm">{keycap.description}</p>
      {keycap.usedIn.length > 0 ? (
        <>
          <p className="mt-2 text-xs font-medium text-muted">{usedInLabel}</p>
          {/* Side by side, names only: a line per project would push the card onto the keys (the roles are on /resume). */}
          <ul className="mt-0.5 flex flex-wrap gap-x-4 text-sm font-medium">
            {keycap.usedIn.map((organization, index) => (
              // The résumé may list the same organization twice (two roles); the position tells them apart.
              <li key={`${organization}-${index}`}>{organization}</li>
            ))}
          </ul>
        </>
      ) : (
        <p className="mt-2 text-sm text-muted">{noProjectsLabel}</p>
      )}
    </div>
  );
}
