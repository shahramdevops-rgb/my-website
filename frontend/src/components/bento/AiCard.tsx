import { useTranslations } from "next-intl";
import { AssistantDisclosure } from "@/components/assistant/AssistantDisclosure";
import { Badge } from "@/components/ui/Badge";
import { BentoCard } from "@/components/ui/BentoCard";

const listClassName = "mt-8 grid gap-6 md:grid-cols-3";
const itemClassName = "border-s-2 border-accent ps-4";

/**
 * The home page's AI card (P3-T15): a full row of the grid, right under the hero. It shows two systems I built with LLMs
 * and RAG (Shahram's own description), and this site's own assistant (P12-T9). While that one is switched off (`Ai.Chat`)
 * it has the "In progress" badge, like every other part that doesn't work yet (ADR-018).
 */
export function AiCard({ hasAssistant }: { hasAssistant: boolean }) {
  const t = useTranslations("home.ai");

  const systems = (["llm", "rag"] as const).map((system) => (
    <li key={system} className={itemClassName}>
      <h3 className="font-bold">{t(`${system}.title`)}</h3>
      <p className="mt-2 text-sm text-muted">{t(`${system}.body`)}</p>
    </li>
  ));
  const assistant = (
    <>
      <h3 className="font-bold">{t("assistant.title")}</h3>
      <p className="mt-2 text-sm text-muted">{t("assistant.body")}</p>
    </>
  );

  return (
    <BentoCard as="section" labelledBy="home-ai" columns={4}>
      <p className="text-sm font-medium text-accent">{t("eyebrow")}</p>
      <h2 id="home-ai" className="mt-2 text-2xl font-bold md:text-3xl">
        {t("title")}
      </h2>
      <p className="mt-3 max-w-3xl text-muted">{t("body")}</p>
      {hasAssistant ? (
        <AssistantDisclosure
          intro={assistant}
          listClassName={listClassName}
          itemClassName={itemClassName}
        >
          {systems}
        </AssistantDisclosure>
      ) : (
        // role="list": Safari drops list semantics from a list without bullets.
        <ul role="list" className={listClassName}>
          {systems}
          <li className={itemClassName}>
            {assistant}
            <div className="mt-3">
              <Badge status="inProgress" />
            </div>
          </li>
        </ul>
      )}
    </BentoCard>
  );
}
