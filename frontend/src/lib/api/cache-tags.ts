/**
 * Names of the cached API answers (ADR-025: data is cached, HTML is not). Whoever reads something cacheable tags it;
 * the API names the same tags after a change (`CacheTags` in PersonalSite.Application) and /internal/revalidate drops
 * everything that carries one of them.
 */
export const cacheTags = {
  /** Every answer that lists posts or links to one. */
  blog: "blog",
  /** Every answer that lists projects or links to one. */
  projects: "projects",
  post: (id: string) => `post:${id}`,
  project: (id: string) => `project:${id}`,
} as const;

const itemTag = /^(post|project):[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$/;

/** Whether the API may name this tag: one of the above. A tag nothing carries would silently do nothing. */
export function isCacheTag(value: unknown): value is string {
  return (
    typeof value === "string" &&
    (value === cacheTags.blog || value === cacheTags.projects || itemTag.test(value))
  );
}
