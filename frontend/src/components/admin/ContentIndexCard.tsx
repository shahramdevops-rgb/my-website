"use client";

import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { useEffect, useId, useState } from "react";
import { useToast } from "@/components/admin/Toaster";
import { Alert } from "@/components/ui/Alert";
import { Button } from "@/components/ui/Button";
import { Card } from "@/components/ui/Card";
import { sendToApi } from "@/lib/admin/api-failure";
import type { ContentIndexStatus } from "@/lib/admin/server";
import { browserApi } from "@/lib/api/browser";
import { formatDateTime } from "@/lib/format/date";
import { formatNumber } from "@/lib/format/number";
import type { Locale } from "@/lib/i18n/config";

/** How often the numbers are read again while the API is indexing. */
const pollMilliseconds = 2000;

/**
 * The content index (P12-T2) on the dashboard: its size, when it last changed, and "re-index all". It keeps itself up
 * to date, so the button is for the rare case that something went wrong.
 */
export function ContentIndexCard({ index, locale }: { index: ContentIndexStatus; locale: Locale }) {
  const t = useTranslations("admin.contentIndex");
  const tFailures = useTranslations("admin.failures");
  const router = useRouter();
  const toast = useToast();
  const headingId = useId();
  const [isSending, setIsSending] = useState(false);

  // The work goes on in the API after it has answered; until it is done, ask the server for fresh props.
  useEffect(() => {
    if (!index.isBusy) return;
    const timer = setInterval(() => router.refresh(), pollMilliseconds);
    return () => clearInterval(timer);
  }, [index.isBusy, router]);

  async function rebuild() {
    setIsSending(true);
    const outcome = await sendToApi(() => browserApi.POST("/api/admin/content-index/rebuild"));
    if (outcome.ok) toast(t("started"));
    else toast(tFailures(outcome.failure.kind), "danger");
    router.refresh();
    setIsSending(false);
  }

  const facts = [
    { label: t("documents"), value: formatNumber(index.documents, locale) },
    { label: t("chunks"), value: formatNumber(index.chunks, locale) },
    {
      label: t("updatedAt"),
      value: index.updatedAt ? formatDateTime(index.updatedAt, locale) : t("never"),
    },
  ];

  return (
    <Card as="section" labelledBy={headingId} className="mt-8">
      <h2 id={headingId} className="text-lg font-bold text-text">
        {t("title")}
      </h2>
      <p className="mt-1 max-w-prose text-sm text-muted">{t("description")}</p>

      <dl className="mt-6 grid gap-4 sm:grid-cols-3">
        {facts.map(({ label, value }) => (
          <div key={label}>
            <dt className="text-sm text-muted">{label}</dt>
            <dd className="mt-1 font-medium text-text">{value}</dd>
          </div>
        ))}
      </dl>

      {index.isEnabled && index.lastRunFailed && !index.isBusy && (
        <Alert variant="danger" className="mt-6">
          {t("failed")}
        </Alert>
      )}

      <div className="mt-6 flex flex-wrap items-center gap-4">
        {index.isEnabled && (
          <Button variant="ghost" onClick={rebuild} disabled={isSending || index.isBusy}>
            {t("rebuild")}
          </Button>
        )}
        {/* Always there, so a screen reader announces the change of its text. */}
        <p role="status" className="text-sm text-muted">
          {!index.isEnabled ? t("off") : index.isBusy ? t("busy") : ""}
        </p>
      </div>
    </Card>
  );
}
