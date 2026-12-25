import { expect, type Page, test } from "@playwright/test";
import { forwardApiToMock, mockApi } from "./admin-session";

// The gym demo (P6-T12) in a real browser, with the gym of e2e/mock-api.ts: members 2, 5 and 7 are inside, in the lockers
// 4, 11 and 12. This file alone changes it, and the tests of one file run one after another.
test.beforeEach(async ({ page, request }) => {
  await request.post(`${mockApi}/api/demos/gym/reset`);
  await forwardApiToMock(page);
});

const path = "projects/e2e-project-3";
/** Five lockers in a row. */
const locker = (page: Page, number: number) =>
  page.locator(`[data-cell="${Math.ceil(number / 5)}-${((number - 1) % 5) + 1}"]`);

test("Home leads to the demo", async ({ page }) => {
  await page.goto("/en");
  await page
    .getByRole("region", { name: "Live demo" })
    .getByRole("link", { name: "Run the front desk" })
    .click();

  await expect(page).toHaveURL(`/en/${path}#demo`);
  await expect(
    page.getByRole("heading", { level: 2, name: "Run a gym's front desk" }),
  ).toBeInViewport();
});

test("two pages see each other's check-ins, whatever their language", async ({ page, context }) => {
  const other = await context.newPage();
  await forwardApiToMock(other);
  await page.goto(`/en/${path}`);
  await other.goto(`/fa/${path}`);
  await expect(locker(other, 1)).toHaveAccessibleName("کمد ۱: آزاد");

  await page.getByRole("combobox", { name: "Member at the desk" }).selectOption("Member 3");
  await locker(page, 1).click();

  await expect(locker(other, 1)).toHaveAccessibleName("کمد ۱: عضو 3");
  await expect(other.getByTestId("gym-summary")).toHaveText("کمد آزاد: ۱۱ · اعضای داخل: ۴");
  await expect(other.getByTestId("gym-chart-column")).toHaveCount(4);
  await expect(
    other.getByRole("list", { name: "ورودها و خروج‌ها" }).getByRole("listitem").first(),
  ).toContainText("عضو 3 وارد شد");

  await locker(other, 1).click();

  await expect(locker(page, 1)).toHaveAccessibleName("Locker 1: Free");
  await expect(page.getByTestId("gym-chart-readout")).toHaveText(
    "Member 3 left · Locker 1 · 3 inside",
  );
});

test("without a live connection the page says so and still sees what others do", async ({
  page,
  request,
}) => {
  // What the API answers when too many are watching.
  await page.route("**/api/demos/gym/stream", (route) => route.fulfill({ status: 204 }));
  await page.goto(`/en/${path}`);
  await expect(page.getByTestId("gym-connection")).toHaveText(/^No live connection/);

  await request.post(`${mockApi}/api/demos/gym/checkins`, {
    data: { memberNumber: 9, lockerNumber: 8 },
  });

  await expect(locker(page, 8)).toHaveAccessibleName("Locker 8: Member 9", { timeout: 10_000 });
});

test("a locker somebody else just took shows its new owner, with the reason", async ({ page }) => {
  await page.goto(`/fa/${path}`);

  await locker(page, 15).click();

  await expect(page.locator("#demo").getByRole("alert")).toContainText("این کمد گرفته شده است");
  await expect(locker(page, 15)).toHaveAccessibleName("کمد ۱۵: عضو 20");
});

test("the whole demo works from the keyboard", async ({ page }) => {
  await page.goto(`/fa/${path}`);
  await expect(locker(page, 1)).toBeVisible();
  await page.getByRole("combobox", { name: "عضوی که جلوی پیشخوان است" }).focus();

  // One Tab stop for all lockers; right is the next number in both languages.
  await page.keyboard.press("Tab");
  await expect(locker(page, 1)).toBeFocused();
  await page.keyboard.press("ArrowRight");
  await page.keyboard.press("ArrowDown");
  await expect(locker(page, 7)).toBeFocused();
  await page.keyboard.press("Enter");
  await expect(locker(page, 7)).toHaveAccessibleName("کمد ۷: عضو 1");
  await expect(locker(page, 7)).toBeFocused();

  await page.keyboard.press("Tab");
  await expect(page.getByRole("button", { name: "برگرداندن باشگاه به حالت اول" })).toBeFocused();
  await page.keyboard.press("Enter");
  await expect(locker(page, 7)).toHaveAccessibleName("کمد ۷: آزاد");
});

for (const width of [360, 1440]) {
  test(`at ${width}px lockers are easy to hit, locker 1 is on the left, nothing scrolls sideways`, async ({
    page,
  }) => {
    await page.setViewportSize({ width, height: 800 });
    for (const locale of ["fa", "en"]) {
      await page.goto(`/${locale}/${path}`);
      const first = await locker(page, 1).boundingBox();
      const last = await locker(page, 5).boundingBox();
      expect(first?.width, locale).toBeGreaterThanOrEqual(44);
      expect(first?.height, locale).toBeGreaterThanOrEqual(44);
      expect(first?.x, locale).toBeLessThan(last?.x ?? 0);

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

test("the demo keeps its size while the gym is on its way", async ({ page }) => {
  let release = () => {};
  const held = new Promise<void>((resolve) => (release = resolve));
  await page.route("**/api/demos/gym/stream", async (route) => {
    await held;
    await route.fallback();
  });
  await page.goto(`/en/${path}`);
  const last = page.getByRole("heading", { name: "Why nobody has to press refresh" });
  await expect(page.getByText("Opening the gym…")).toBeVisible();
  const before = await last.boundingBox();

  release();
  await expect(locker(page, 1)).toBeVisible();

  expect((await last.boundingBox())?.y).toBeCloseTo(before?.y ?? 0, 0);
});
