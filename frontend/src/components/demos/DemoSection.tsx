import dynamic from "next/dynamic";
import { useTranslations } from "next-intl";
import type { ComponentType } from "react";
import { demoSectionId, type DemoKey } from "@/lib/demos/live-demos";
import { DemoLabel } from "./DemoLabel";

// Each demo is a chunk of its own: a project without one never downloads it.
const demos: Record<DemoKey, ComponentType> = {
  cinema: dynamic(() => import("./cinema/CinemaDemo").then((module) => module.CinemaDemo)),
  gym: dynamic(() => import("./gym/GymDemo").then((module) => module.GymDemo)),
};

/** The live demo in a project's case study, always under its "sandbox data" label (ADR-027). */
export function DemoSection({ demo }: { demo: DemoKey }) {
  const t = useTranslations("demos");
  const Demo = demos[demo];

  return (
    <section
      id={demoSectionId}
      aria-labelledby="demo-title"
      // The link from Home must not put the heading under the sticky header.
      className="scroll-mt-24 rounded-2xl border border-border bg-surface p-2 sm:p-6"
    >
      <div className="mb-8 px-2 pt-2 sm:p-0">
        <DemoLabel />
        <h2 id="demo-title" className="mt-3 text-2xl font-bold text-text">
          {t(`${demo}.title`)}
        </h2>
        <p className="mt-2 max-w-2xl text-muted">{t(`${demo}.intro`)}</p>
      </div>
      <Demo />
    </section>
  );
}
