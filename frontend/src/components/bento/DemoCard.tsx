import { useTranslations } from "next-intl";
import { DemoLabel } from "@/components/demos/DemoLabel";
import { BentoCard } from "@/components/ui/BentoCard";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { demoSectionId } from "@/lib/demos/live-demos";
import type { Project } from "@/lib/projects/get-projects";

/** Home's way to the live demo, on the page of the project it belongs to (P6-T11). */
export function DemoCard({ project, columns }: { project: Project; columns: 1 | 2 }) {
  const t = useTranslations();

  return (
    <BentoCard as="section" labelledBy="home-demo" columns={columns} className="flex flex-col">
      <DemoLabel />
      <h2 id="home-demo" className="mt-3 text-xl font-bold">
        {t("home.demo.title")}
      </h2>
      <p className="mt-2 text-muted">{t("home.demo.body")}</p>
      <div className="mt-auto pt-6">
        <ButtonLink href={{ pathname: `/projects/${project.slug}`, hash: demoSectionId }}>
          {t("demos.try")}
        </ButtonLink>
      </div>
    </BentoCard>
  );
}
