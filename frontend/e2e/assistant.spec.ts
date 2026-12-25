import { expect, type Page, test } from "@playwright/test";
import { forwardApiToMock } from "./admin-session";

// The assistant (P12-T9) in a real browser, with the answers of e2e/mock-api.ts: a word in the question decides which.
test.beforeEach(({ page }) => forwardApiToMock(page));

async function ask(page: Page, question: string) {
  await page.getByRole("textbox").fill(question);
  await page.keyboard.press("Enter");
}

const noSidewaysScroll = (page: Page) =>
  page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

test("Home loads the assistant only when somebody opens it, and it answers there", async ({
  page,
}) => {
  await page.goto("/en");
  await page.waitForLoadState("networkidle");
  const card = page.getByRole("region", { name: "AI as a part of the system" });
  const loadedLater: string[] = [];
  page.on("request", (request) => {
    if (request.resourceType() === "script") loadedLater.push(request.url());
  });
  await expect(card.getByRole("textbox")).toHaveCount(0);

  await card.getByRole("button", { name: "Ask the assistant" }).click();
  await expect(card.getByText("You are asking an AI")).toBeVisible();
  expect(loadedLater.length).toBeGreaterThan(0);

  await card.getByRole("button", { name: "Which AI projects have you done?" }).click();
  const answer = card.getByRole("region", { name: "Which AI projects have you done?" });
  await expect(answer).toContainText("Studied electronics");
  await answer.getByRole("link", { name: "Source 2: Resume" }).click();
  await expect(page).toHaveURL("/en/resume");
});

test("the page answers in Persian, with its sources and how it came about", async ({ page }) => {
  await page.goto("/fa/assistant");
  await expect(page.getByRole("heading", { level: 1 })).toHaveText("درباره کارهایم بپرسید");

  await ask(page, "کجا درس خوانده‌ای؟");

  const answer = page.getByRole("region", { name: "کجا درس خوانده‌ای؟" });
  await expect(answer).toBeFocused();
  await expect(answer.getByRole("list", { name: "منبع‌ها" }).getByRole("listitem")).toHaveText([
    "۲رزومه · تحصیلات",
    "۱درباره من",
  ]);
  await expect(page.getByTestId("assistant-announcement")).toHaveText(
    "برق خوانده است. سیستم می‌سازد.",
  );

  await answer.getByText("این جواب چطور به دست آمد؟").click();
  await expect(answer.getByText("۲٬۳۱۰ میلی‌ثانیه")).toBeVisible();
  await expect(answer.getByText("شباهت ۰٫۸۵۰ · در جواب به کار رفته")).toBeVisible();
});

test("the keyboard alone is enough: ask, stop, ask again", async ({ page }) => {
  let release = () => {};
  const held = new Promise<void>((resolve) => (release = resolve));
  await page.route("**/api/assistant/messages", async (route) => {
    await held;
    await route.fallback();
  });
  await page.goto("/en/assistant");
  await page.getByRole("textbox").focus();
  await page.keyboard.type("Where did you study?");
  await page.keyboard.press("Enter");
  await expect(page.getByText("Searching the text of this site…").first()).toBeVisible();

  // Not just any: a prefetch of Next that is no longer needed fails too.
  const stopped = page.waitForEvent("requestfailed", (request) =>
    request.url().endsWith("/api/assistant/messages"),
  );
  await page.keyboard.press("Tab");
  await expect(page.getByRole("button", { name: "Stop" })).toBeFocused();
  await page.keyboard.press("Enter");
  await stopped;
  const answer = page.getByRole("region", { name: "Where did you study?" });
  await expect(answer).toContainText("Stopped.");
  await expect(answer).toBeFocused();

  release();
  await ask(page, "And now?");
  await expect(page.getByRole("region", { name: "And now?" })).toContainText("Studied electronics");
});

test.describe("when there is no answer", () => {
  for (const [question, words] of [
    ["How is the weather?", "This site says nothing about that."],
    ["Is the budget spent?", "today's are used up"],
    ["Will you break off?", "The answer broke off here."],
  ] as const) {
    test(`"${question}": the page says why, and which pages may help`, async ({ page }) => {
      await page.goto("/en/assistant");
      await ask(page, question);

      const answer = page.getByRole("region", { name: question });
      await expect(answer).toContainText(words);
      await expect(
        answer.getByRole("list", { name: "These pages may help" }).getByRole("link"),
      ).toHaveText(["About", "Resume", "Services"]);
    });
  }

  test("too many questions: the page says so", async ({ page }) => {
    await page.goto("/en/assistant");
    await ask(page, "One too many?");

    await expect(page.getByRole("region", { name: "One too many?" })).toContainText(
      "Many questions came from your connection",
    );
  });
});

for (const width of [360, 1440]) {
  test(`at ${width}px nothing scrolls sideways, open and answered`, async ({ page }) => {
    await page.setViewportSize({ width, height: 800 });
    for (const locale of ["fa", "en"]) {
      await page.goto(`/${locale}/assistant`);
      await ask(page, `${"LongWordWithoutAnySpace".repeat(8)}?`);
      await page.locator("main details summary").click();
      expect(await noSidewaysScroll(page), `${locale}, page`).toBe(0);

      await page.goto(`/${locale}`);
      await page.locator("[aria-labelledby=home-ai] button").click();
      await expect(page.getByRole("textbox")).toBeVisible();
      expect(await noSidewaysScroll(page), `${locale}, home`).toBe(0);
    }
  });
}
