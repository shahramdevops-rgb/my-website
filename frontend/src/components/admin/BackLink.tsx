import Link from "next/link";
import type { ReactNode } from "react";

/** From a page of one item back to its list. The arrow points to the line's start, so it turns around in RTL. */
export function BackLink({ href, children }: { href: string; children: ReactNode }) {
  return (
    <Link
      href={href}
      className="mb-4 inline-flex items-center gap-1.5 text-sm text-muted hover:text-text"
    >
      <svg
        viewBox="0 0 24 24"
        aria-hidden="true"
        className="size-4 rtl:-scale-x-100"
        fill="none"
        stroke="currentColor"
        strokeWidth="2"
        strokeLinecap="round"
        strokeLinejoin="round"
      >
        <path d="M19 12H5M11 6l-6 6 6 6" />
      </svg>
      {children}
    </Link>
  );
}
