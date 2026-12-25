import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { connection } from "next/server";
import { hasLocale } from "next-intl";
import { getTranslations, setRequestLocale } from "next-intl/server";
import { Assistant } from "@/components/assistant/Assistant";
import { Card } from "@/components/ui/Card";
import { SectionHeader } from "@/components/ui/SectionHeader";
import { locales } from "@/lib/i18n/config";
import { getSiteInfo } from "@/lib/site/get-site-info";

export async function generateMetadata({
  params,
}: PageProps<"/[locale]/assistant">): Promise<Metadata> {
  const { locale } = await params;
  if (!hasLocale(locales, locale)) notFound();

  await connection();
  const [site, t] = await Promise.all([
    getSiteInfo(),
    getTranslations({ locale, namespace: "assistant" }),
  ]);
  return { title: t("meta.title", { name: site.name[locale] }), description: t("lead") };
}

/** The public assistant on a page of its own (P12-T9). Like its API it doesn't exist while the flag `Ai.Chat` is off. */
export default async function AssistantPage({ params }: PageProps<"/[locale]/assistant">) {
  const { locale } = await params;
  if (!hasLocale(locales, locale)) notFound();
  setRequestLocale(locale);

  await connection();
  const [site, t] = await Promise.all([
    getSiteInfo(),
    getTranslations({ locale, namespace: "assistant" }),
  ]);
  if (!site.features.assistant) notFound();

  return (
    <div className="mx-auto max-w-4xl px-4 py-10 md:py-16">
      <SectionHeader
        as="h1"
        eyebrow={t("eyebrow")}
        title={t("title")}
        description={t("lead")}
        className="mb-10"
      />
      <Card>
        <Assistant />
      </Card>
    </div>
  );
}
