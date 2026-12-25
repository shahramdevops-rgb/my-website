import { render, screen } from "@testing-library/react";
import { NextIntlClientProvider } from "next-intl";
import { describe, expect, it, vi } from "vitest";
import type { ContentIndexStatus } from "@/lib/admin/server";
import messages from "../../../messages/en.json";
import { ContentIndexCard } from "./ContentIndexCard";

vi.mock("next/navigation", () => ({ useRouter: () => ({ refresh: vi.fn() }) }));
vi.mock("@/components/admin/Toaster", () => ({ useToast: () => vi.fn() }));

const index: ContentIndexStatus = {
  isEnabled: true,
  isBusy: false,
  lastRunFailed: false,
  model: "multilingual-e5-small",
  documents: 14,
  chunks: 1103,
  updatedAt: "2026-12-24T10:00:00Z",
};

function renderCard(changes: Partial<ContentIndexStatus>) {
  render(
    <NextIntlClientProvider locale="en" messages={messages}>
      <ContentIndexCard index={{ ...index, ...changes }} locale="en" />
    </NextIntlClientProvider>,
  );
}

const rebuild = () => screen.queryByRole("button", { name: "Re-index all" });

describe("ContentIndexCard", () => {
  it("shows the numbers and offers to re-index", () => {
    renderCard({});

    expect(screen.getByText("1,103")).toBeInTheDocument();
    expect(rebuild()).toBeEnabled();
    expect(screen.getByRole("status")).toBeEmptyDOMElement();
  });

  it("says that nothing needs the index instead of offering a button the API would refuse", () => {
    renderCard({ isEnabled: false, documents: 0, chunks: 0, updatedAt: null });

    expect(rebuild()).not.toBeInTheDocument();
    expect(screen.getByRole("status")).toHaveTextContent("Off");
    expect(screen.getByText("Not yet")).toBeInTheDocument();
  });

  it("waits while the API is indexing", () => {
    renderCard({ isBusy: true, lastRunFailed: true });

    expect(rebuild()).toBeDisabled();
    expect(screen.getByRole("status")).toHaveTextContent("Indexing");
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });

  it("tells when the last run failed", () => {
    renderCard({ lastRunFailed: true });

    expect(screen.getByRole("alert")).toHaveTextContent("The last run failed");
    expect(rebuild()).toBeEnabled();
  });
});
