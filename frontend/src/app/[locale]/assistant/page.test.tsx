import { beforeEach, describe, expect, it, vi } from "vitest";
import AssistantPage, { generateMetadata } from "./page";

const site = vi.hoisted(() => ({ name: { fa: "ن", en: "N" }, features: { assistant: true } }));

vi.mock("next/server", () => ({ connection: async () => {} }));
vi.mock("next/navigation", async (original) => ({
  ...(await original<object>()),
  notFound: () => {
    throw new Error("404");
  },
}));
vi.mock("next-intl/server", () => ({
  setRequestLocale: () => {},
  getTranslations: async () => (key: string) => key,
}));
vi.mock("@/lib/site/get-site-info", () => ({ getSiteInfo: async () => site }));

const props = { params: Promise.resolve({ locale: "en" }), searchParams: Promise.resolve({}) };

beforeEach(() => void (site.features.assistant = true));

describe("AssistantPage", () => {
  it("is there while the assistant is on", async () => {
    await expect(AssistantPage(props)).resolves.toBeTruthy();
    await expect(generateMetadata(props)).resolves.toMatchObject({ title: "meta.title" });
  });

  it("answers 404 while it is off", async () => {
    site.features.assistant = false;

    await expect(AssistantPage(props)).rejects.toThrow("404");
  });
});
