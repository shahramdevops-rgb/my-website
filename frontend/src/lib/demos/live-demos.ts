import type { components } from "@/lib/api/schema";

export type DemoKey = components["schemas"]["DemoKey"];

// The admin can already pick "gym" for a project; its page says nothing about a demo until there is one (P6-T12).
const built = ["cinema"] as const satisfies readonly DemoKey[];
export type LiveDemoKey = (typeof built)[number];

/** Whether a project's demo exists on this site. */
export function isLiveDemo(key: DemoKey | null): key is LiveDemoKey {
  return built.some((demo) => demo === key);
}

/** The id of the demo's section on a project page, for links to it. */
export const demoSectionId = "demo";
