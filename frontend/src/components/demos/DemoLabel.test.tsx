import { render, screen } from "@testing-library/react";
import { NextIntlClientProvider } from "next-intl";
import { describe, expect, it } from "vitest";
import en from "../../../messages/en.json";
import fa from "../../../messages/fa.json";
import { DemoLabel } from "./DemoLabel";

describe("DemoLabel", () => {
  it.each([
    ["en", en, "Live demo — sandbox data"],
    ["fa", fa, "دموی زنده — داده‌های آزمایشی"],
  ] as const)("says in words that the data is not real (%s)", (locale, messages, text) => {
    render(
      <NextIntlClientProvider locale={locale} messages={messages}>
        <DemoLabel />
      </NextIntlClientProvider>,
    );

    expect(screen.getByText(text)).toBeInTheDocument();
  });
});
