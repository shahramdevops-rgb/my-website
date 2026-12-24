// The main navigation (architecture.md §6), in display order. `key` names the label in messages (`nav.<key>`);
// `href` has no language, the locale-aware Link adds it. A section whose page doesn't exist yet has `ready: false`
// and is left out of the menu, so the public site has no link to a 404 (P4-T8). Its task flips it.
const sections = [
  { key: "home", href: "/", ready: true },
  { key: "about", href: "/about", ready: true },
  { key: "projects", href: "/projects", ready: false }, // P6-T7
  { key: "blog", href: "/blog", ready: false }, // P7-T5
  { key: "services", href: "/services", ready: true },
  { key: "resume", href: "/resume", ready: true },
  { key: "contact", href: "/contact", ready: true },
] as const;

/** The sections the menu links to. */
export const mainNav = sections.filter((section) => section.ready);

export type NavItem = { href: string; label: string };

/**
 * Whether `href` is the section of the page at `pathname` (both without the language), for aria-current.
 * Home matches only itself; any other item also matches its sub-pages (/blog/my-post is in "Blog").
 */
export function isCurrentSection(pathname: string, href: string): boolean {
  if (href === "/") return pathname === "/";
  return pathname === href || pathname.startsWith(`${href}/`);
}
