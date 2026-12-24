import { useTranslations } from "next-intl";
import { Badge } from "@/components/ui/Badge";
import { BentoCard } from "@/components/ui/BentoCard";

/**
 * The home page's AI card (P3-T15): a full row of the grid, right under the hero. It shows two systems I built with LLMs
 * and RAG (Shahram's own description), and that this site's own assistant is coming. The assistant keeps its "In progress" badge until it really
 * answers (P12-T9), like every other part that isn't built yet (ADR-018).
 */
export function AiCard() {
  const t = useTranslations("home.ai");

  return (
    <BentoCard as="section" labelledBy="home-ai" columns={4}>
      <p className="text-sm font-medium text-accent">{t("eyebrow")}</p>
      <h2 id="home-ai" className="mt-2 text-2xl font-bold md:text-3xl">
        {t("title")}
      </h2>
      <p className="mt-3 max-w-3xl text-muted">{t("body")}</p>
      {/* role="list": Safari drops list semantics from a list without bullets. */}
      <ul role="list" className="mt-8 grid gap-6 md:grid-cols-3">
        <li className="border-s-2 border-accent ps-4">
          <h3 className="font-bold">{t("llm.title")}</h3>
          <p className="mt-2 text-sm text-muted">{t("llm.body")}</p>
        </li>
        <li className="border-s-2 border-accent ps-4">
          <h3 className="font-bold">{t("rag.title")}</h3>
          <p className="mt-2 text-sm text-muted">{t("rag.body")}</p>
        </li>
        <li className="border-s-2 border-accent ps-4">
          <h3 className="font-bold">{t("assistant.title")}</h3>
          <p className="mt-2 mb-3 text-sm text-muted">{t("assistant.body")}</p>
          <Badge status="inProgress" />
        </li>
      </ul>
    </BentoCard>
  );
}
