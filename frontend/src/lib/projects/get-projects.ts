import "server-only";
import { cache } from "react";
import { cacheTags } from "@/lib/api/cache-tags";
import type { components } from "@/lib/api/schema";
import { createCachedServerApi } from "@/lib/api/server";
import type { Locale } from "@/lib/i18n/config";

export type Project = components["schemas"]["PublicProjectDto"];
export type ProjectDetails = components["schemas"]["PublicProjectDetailsDto"];
export type ProjectTech = components["schemas"]["ProjectTechDto"];
export type ProjectCover = components["schemas"]["ProjectCoverDto"];

// Every answer here carries the tag `projects`, the case study too: which project a slug belongs to is known only
// after asking, so its own `project:{id}` could not be named in time. A save in the admin panel drops them all
// (P6-T6); with a portfolio's handful of projects that costs nothing.
const api = () => createCachedServerApi(cacheTags.projects);

/** `GET /api/projects?lang=` — one language's projects in the admin's order. A portfolio fits one page of 100. */
export const getProjects = cache(async (locale: Locale): Promise<Project[]> => {
  const { data, error, response } = await api().GET("/api/projects", {
    params: { query: { lang: locale, pageSize: 100 } },
  });

  if (!data) {
    throw new Error(`GET /api/projects?lang=${locale} failed with status ${response.status}.`, {
      cause: error,
    });
  }

  return data.items;
});

/** `GET /api/projects/{lang}/{slug}`; null when there is no such project in this language. */
export const getProject = cache(
  async (locale: Locale, slug: string): Promise<ProjectDetails | null> => {
    const { data, error, response } = await api().GET("/api/projects/{lang}/{slug}", {
      params: { path: { lang: locale, slug } },
    });

    if (response.status === 404) return null;
    if (!data) {
      throw new Error(
        `GET /api/projects/${locale}/${slug} failed with status ${response.status}.`,
        { cause: error },
      );
    }

    return data;
  },
);
