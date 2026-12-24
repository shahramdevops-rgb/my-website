import type { Metadata } from "next";
import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { buttonClassName } from "@/components/ui/button-styles";
import { SectionHeader } from "@/components/ui/SectionHeader";
import { adminLocale, setupAdminLocale } from "@/lib/admin/server";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations({ locale: await adminLocale(), namespace: "admin.notFound" });
  return { title: t("title") };
}

/** Inside the panel's frame, when a page calls notFound(): a project that was deleted, or a wrong id. */
export default async function PanelNotFound() {
  await setupAdminLocale();
  const t = await getTranslations("admin.notFound");

  return (
    <div className="max-w-xl">
      <SectionHeader as="h1" title={t("title")} description={t("description")} />
      <Link href="/admin" className={buttonClassName("ghost", "mt-6")}>
        {t("back")}
      </Link>
    </div>
  );
}
