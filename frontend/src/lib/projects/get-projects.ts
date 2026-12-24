import "server-only";
import { cache } from "react";
import { cacheTags } from "@/lib/api/cache-tags";
import type { components } from "@/lib/api/schema";
import { createCachedServerApi } from "@/lib/api/server";
import type { Locale } from "@/lib/i18n/config";
import { getLiveChecks, type LiveCheck } from "./live-checks";

/** Undefined when the project isn't watched or couldn't be checked: then the page says nothing about it. */
type WithLiveCheck = { liveCheck?: LiveCheck };

export type Project = components["schemas"]["PublicProjectDto"] & WithLiveCheck;
export type ProjectDetails = components["schemas"]["PublicProjectDetailsDto"] & WithLiveCheck;
export type ProjectTech = components["schemas"]["ProjectTechDto"];
export type ProjectCover = components["schemas"]["ProjectCoverDto"];

// Every answer here, except the live checks, carries the tag `projects`, the case study too: which project a slug belongs to is known only
// after asking, so its own `project:{id}` could not be named in time. A save in the admin panel drops them all
// (P6-T6); with a portfolio's handful of projects that costs nothing.
const api = () => createCachedServerApi(cacheTags.projects);

/** `GET /api/projects?lang=` — one language's projects in the admin's order. A portfolio fits one page of 100. */
export const getProjects = cache(async (locale: Locale): Promise<Project[]> => {
  const [{ data, error, response }, liveChecks] = await Promise.all([
    api().GET("/api/projects", { params: { query: { lang: locale, pageSize: 100 } } }),
    getLiveChecks(locale),
  ]);

  if (!data) {
    throw new Error(`GET /api/projects?lang=${locale} failed with status ${response.status}.`, {
      cause: error,
    });
  }

  return data.items.map((project) => ({ ...project, liveCheck: liveChecks.get(project.slug) }));
});

/** `GET /api/projects/{lang}/{slug}`; null when there is no such project in this language. */
export const getProject = cache(
  async (locale: Locale, slug: string): Promise<ProjectDetails | null> => {
    const [{ data, error, response }, liveChecks] = await Promise.all([
      api().GET("/api/projects/{lang}/{slug}", { params: { path: { lang: locale, slug } } }),
      getLiveChecks(locale),
    ]);

    if (response.status === 404) return null;
    if (!data) {
      throw new Error(
        `GET /api/projects/${locale}/${slug} failed with status ${response.status}.`,
        { cause: error },
      );
    }

    return { ...data, liveCheck: liveChecks.get(slug) };
  },
);
