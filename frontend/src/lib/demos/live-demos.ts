import type { components } from "@/lib/api/schema";

// The contract's enum has null in it, because a project may have no demo.
export type DemoKey = NonNullable<components["schemas"]["DemoKey"]>;

/** The id of the demo's section on a project page, for links to it. */
export const demoSectionId = "demo";
