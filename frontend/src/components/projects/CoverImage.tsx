import type { ProjectCover } from "@/lib/projects/get-projects";
import { cn } from "@/lib/ui/cn";

type CoverImageProps = {
  cover: ProjectCover;
  /** The page's first picture: loaded at once. All others wait until they come near the screen. */
  first?: boolean;
  className?: string;
};

/**
 * A project's cover. A plain <img>, not next/image: the file is on the API behind Caddy (/media/…), which the image
 * optimizer inside the front-end container can't fetch by that path. width/height reserve the space, so the page
 * doesn't jump when it arrives. A box of another shape keeps the picture's top: covers are mostly screenshots, whose
 * heading is there. No alt text written yet = decoration next to the title.
 */
export function CoverImage({ cover, first = false, className }: CoverImageProps) {
  return (
    // eslint-disable-next-line @next/next/no-img-element
    <img
      src={cover.url}
      width={cover.width}
      height={cover.height}
      alt={cover.altText ?? ""}
      loading={first ? "eager" : "lazy"}
      fetchPriority={first ? "high" : undefined}
      className={cn("w-full bg-surface-2 object-cover object-top", className)}
    />
  );
}
