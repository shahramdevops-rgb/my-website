import { cn } from "@/lib/ui/cn";

/**
 * Text written in the admin panel, as the API's sanitized HTML. The only place the site inserts HTML as markup
 * (rules.md §9), and `html` may only be a `bodyHtml` of the API: it was rendered from Markdown and passed the
 * allow-list sanitizer when it was saved (P7-T1). The look is `.rich-text` in globals.css.
 */
export function RichText({ html, className }: { html: string; className?: string }) {
  return <div className={cn("rich-text", className)} dangerouslySetInnerHTML={{ __html: html }} />;
}
