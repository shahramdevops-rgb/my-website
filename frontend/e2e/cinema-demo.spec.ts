import { expect, type Page, test } from "@playwright/test";
import { forwardApiToMock, mockApi } from "./admin-session";

// The cinema demo (P6-T11) in a real browser, with the hall of e2e/mock-api.ts. This file alone changes that hall, and
// the tests of one file run one after another.
test.beforeEach(async ({ page, request }) => {
  await request.post(`${mockApi}/api/demos/cinema/reset`);
  await forwardApiToMock(page);
});

const seat = (page: Page, row: number, number: number) =>
  page.locator(`[data-cell="${row}-${number}"]`);

test("Home and the projects list lead to the demo", async ({ page }) => {
  await page.goto("/en");
  await page
    .getByRole("region", { name: "Live demo" })
    .getByRole("link", { name: "Pick a seat" })
    .click();

  await expect(page).toHaveURL("/en/projects/e2e-project-2#demo");
  await expect(
    page.getByRole("heading", { level: 2, name: "Pick a seat, then race for one" }),
  ).toBeInViewport();

  await page.goto("/en/projects");
  await expect(page.getByRole("article").nth(1)).toContainText("Live demo — sandbox data");
  await page.goto("/en/projects/e2e-project-1");
  await expect(page.getByRole("heading", { level: 1 })).toBeVisible();
  await expect(page.locator("#demo")).toHaveCount(0);
});

test("a visitor picks seats, sees the total at once and buys them", async ({ page }) => {
  await page.goto("/en/projects/e2e-project-2");

  await seat(page, 1, 1).click();
  await seat(page, 8, 1).click();
  await expect(page.getByTestId("cinema-total")).toHaveText("230,000 toman");
  await expect(page.getByText(/^Held for you for/)).toBeVisible();

  await seat(page, 8, 1).click();
  await expect(page.getByTestId("cinema-total")).toHaveText("80,000 toman");

  await page.getByRole("button", { name: "Buy", exact: true }).click();
  await expect(page.getByText(/Seats bought: 1, for 80,000 toman/)).toBeVisible();
  await expect(seat(page, 1, 1)).toHaveAttribute("data-state", "bought");
});

test("a seat somebody else just took goes back, with the reason", async ({ page }) => {
  await page.goto("/fa/projects/e2e-project-2");

  await seat(page, 8, 12).click();

  await expect(page.locator("#demo").getByRole("alert")).toContainText("کسی زودتر رسید");
  await expect(seat(page, 8, 12)).toHaveAttribute("data-state", "sold");
});

for (const [locale, start, bought, taken] of [
  ["en", "Simulate a simultaneous purchase", "Bought the seat", "Seat already taken"],
  ["fa", "شبیه‌سازی خرید هم‌زمان", "صندلی را خرید", "صندلی گرفته شده بود"],
] as const) {
  test(`the race has one winner and one clean refusal (${locale})`, async ({ page }) => {
    await page.goto(`/${locale}/projects/e2e-project-2`);

    await page.getByRole("button", { name: start }).click();

    const result = page.getByTestId("cinema-race-result");
    await expect(result.getByText(bought, { exact: true })).toHaveCount(1);
    await expect(result.getByText(taken, { exact: true })).toHaveCount(1);
  });
}

test("the whole demo works from the keyboard", async ({ page }) => {
  await page.goto("/fa/projects/e2e-project-2");
  await seat(page, 1, 1).focus();

  // Right is the next seat in both languages: the hall doesn't mirror.
  await page.keyboard.press("ArrowRight");
  await page.keyboard.press("ArrowDown");
  await expect(seat(page, 2, 2)).toBeFocused();
  await page.keyboard.press("Enter");
  await expect(page.getByTestId("cinema-total")).toHaveText("۸۰٬۰۰۰ تومان");
  await expect(seat(page, 2, 2)).toBeFocused();

  // One Tab stop for the whole hall: the next one is the button that buys.
  await page.keyboard.press("Tab");
  await expect(page.getByRole("button", { name: "خرید", exact: true })).toBeFocused();
  await page.keyboard.press("Enter");
  await expect(seat(page, 2, 2)).toHaveAttribute("data-state", "bought");
});

for (const [reducedMotion, animation] of [
  ["no-preference", "seat-pop"],
  ["reduce", "none"],
] as const) {
  test(`a picked seat pops only without reduced motion (${reducedMotion})`, async ({ page }) => {
    await page.emulateMedia({ reducedMotion });
    await page.goto("/en/projects/e2e-project-2");

    await seat(page, 4, 4).click();

    await expect(seat(page, 4, 4)).toHaveAttribute("data-state", "yours");
    await expect(seat(page, 4, 4).locator("span")).toHaveCSS("animation-name", animation);
    // What happened is in words too, with or without motion.
    await expect(page.locator("#demo").getByText("Row 4, seat 4", { exact: true })).toBeVisible();
  });
}

for (const width of [360, 1440]) {
  test(`at ${width}px seats are big enough to hit, seat 1 is on the left, nothing scrolls sideways`, async ({
    page,
  }) => {
    await page.setViewportSize({ width, height: 800 });
    for (const locale of ["fa", "en"]) {
      await page.goto(`/${locale}/projects/e2e-project-2`);
      const first = await seat(page, 1, 1).boundingBox();
      const last = await seat(page, 1, 12).boundingBox();
      expect(first?.width, locale).toBeGreaterThanOrEqual(24);
      expect(first?.height, locale).toBeGreaterThanOrEqual(24);
      expect(first?.x, locale).toBeLessThan(last?.x ?? 0);

      // The code excerpt has long lines: they scroll in their own box, not the page.
      await page.locator("#demo summary").click();
      expect(
        await page.evaluate(
          () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
        ),
        locale,
      ).toBe(0);
    }
  });
}

test("the hall keeps its size while the seats are on their way", async ({ page }) => {
  let release = () => {};
  const held = new Promise<void>((resolve) => (release = resolve));
  await page.route("**/api/demos/cinema", async (route) => {
    await held;
    await route.fallback();
  });
  await page.goto("/en/projects/e2e-project-2");
  const race = page.getByRole("heading", { name: "Two buyers, one seat" });
  await expect(page.getByText("Loading the hall…")).toBeVisible();
  const before = await race.boundingBox();

  release();
  await expect(seat(page, 1, 1)).toBeVisible();

  expect((await race.boundingBox())?.y).toBeCloseTo(before?.y ?? 0, 0);
});
