import "server-only";
import { cache } from "react";
import type { components } from "@/lib/api/schema";
import { createServerApi } from "@/lib/api/server";
import type { Locale } from "@/lib/i18n/config";

type ProjectHealth = components["schemas"]["ProjectHealthDto"];

/** What the API's monitor last saw at a project's health URL (P6-T8). */
export type LiveCheck = {
  state: Exclude<ProjectHealth["state"], "unknown">;
  checkedAt: string;
  /** When this page asked: "3 minutes ago" is counted from here, the same for every card. */
  readAt: Date;
};

const timeoutMs = 2000;

/**
 * `GET /api/projects/health?lang=` by slug. Read on every request, unlike the projects themselves: those stay cached
 * until someone edits them, and an hour-old "online" would be a claim nobody checked.
 *
 * Never fails: the live status is an extra, so without an answer the page simply doesn't show one. The same goes for
 * `unknown`, the API's word for "we couldn't check".
 */
export const getLiveChecks = cache(
  async (locale: Locale): Promise<ReadonlyMap<string, LiveCheck>> => {
    const checks = new Map<string, LiveCheck>();
    try {
      const { data = [] } = await createServerApi().GET("/api/projects/health", {
        params: { query: { lang: locale } },
        signal: AbortSignal.timeout(timeoutMs),
      });
      const readAt = new Date();
      for (const { slug, state, checkedAt } of data) {
        if (state !== "unknown" && checkedAt) checks.set(slug, { state, checkedAt, readAt });
      }
    } catch (error) {
      console.error("GET /api/projects/health failed; the page shows no live status.", error);
    }
    return checks;
  },
);
