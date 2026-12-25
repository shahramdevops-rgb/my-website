import { useTranslations } from "next-intl";
import { DemoLabel } from "@/components/demos/DemoLabel";
import { BentoCard } from "@/components/ui/BentoCard";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { type DemoKey, demoSectionId } from "@/lib/demos/live-demos";
import type { Project } from "@/lib/projects/get-projects";
import { cn } from "@/lib/ui/cn";

/** A live demo and the address of the project page it is on. */
type DemoPlace = { key: DemoKey; slug: string };

/** The demos the projects have, each once: two projects may share a demo, and the first one then stands for it. */
export function demosOf(projects: readonly Project[]): DemoPlace[] {
  const places = new Map<DemoKey, DemoPlace>();
  for (const { demoKey: key, slug } of projects)
    if (key && !places.has(key)) places.set(key, { key, slug });
  return [...places.values()];
}

/** Home's way to the live demos, each on the page of the project it belongs to. */
export function DemoCard({ demos, columns }: { demos: readonly DemoPlace[]; columns: 1 | 2 }) {
  const t = useTranslations();

  return (
    <BentoCard as="section" labelledBy="home-demo" columns={columns} className="flex flex-col">
      <DemoLabel />
      <h2 id="home-demo" className="mt-3 text-xl font-bold">
        {t("home.demo.title")}
      </h2>
      <ul
        role="list"
        className={cn("mt-2 flex grow flex-col gap-6", columns === 2 && "sm:flex-row")}
      >
        {demos.map(({ key, slug }) => (
          <li key={key} className="flex flex-1 flex-col items-start gap-4">
            <p className="text-muted">{t(`demos.${key}.teaser`)}</p>
            <ButtonLink
              href={{ pathname: `/projects/${slug}`, hash: demoSectionId }}
              className="mt-auto"
            >
              {t(`demos.${key}.try`)}
            </ButtonLink>
          </li>
        ))}
      </ul>
    </BentoCard>
  );
}
