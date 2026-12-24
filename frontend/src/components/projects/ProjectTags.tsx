import { useTranslations } from "next-intl";
import { Tag } from "@/components/ui/Tag";
import type { ProjectTech } from "@/lib/projects/get-projects";

/** The project's technologies as tags, in the admin's order. */
export function ProjectTags({ tech }: { tech: ProjectTech[] }) {
  const t = useTranslations("projects");
  if (tech.length === 0) return null;

  return (
    <ul role="list" aria-label={t("tech")} className="flex flex-wrap gap-2">
      {tech.map((item) => (
        <li key={item.id} className="flex">
          <Tag>{item.name}</Tag>
        </li>
      ))}
    </ul>
  );
}
