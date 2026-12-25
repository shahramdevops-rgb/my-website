import { expect, type Page, test } from "@playwright/test";
import { forwardApiToMock, mockApi, openAsAdmin } from "./admin-session";

// The public project pages (P6-T7), with the projects of e2e/mock-api.ts: three in English, two in Persian that are
// translations of the second and the third.
test.beforeEach(async ({ page, request }) => {
  await request.post(`${mockApi}/e2e/reset-projects`);
  await forwardApiToMock(page);
});

const project1 = `${mockApi}/api/admin/projects/00000000-0000-7000-8000-000000000001`;
const project4 = `${mockApi}/api/admin/projects/00000000-0000-7000-8000-000000000004`;
const asAdmin = { cookie: "__Host-admin=e2e-session" };

async function expectNoSidewaysScroll(page: Page, path: string) {
  const overflow = await page.evaluate(
    () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
  );
  expect(overflow, path).toBe(0);
}

test("the list shows the language's projects in admin order and leads to a case study", async ({
  page,
}) => {
  await page.goto("/en");
  await page
    .getByRole("navigation", { name: "Main" })
    .first()
    .getByRole("link", { name: "Projects" })
    .click();

  await expect(page).toHaveURL("/en/projects");
  const cards = page.getByRole("article");
  await expect(cards.getByRole("heading", { level: 2 })).toHaveText([
    "e2e project 1",
    "e2e project 2",
    "e2e project 3",
  ]);
  await expect(cards.nth(2)).toContainText("Archived");
  // Only the first has a public address.
  await expect(page.getByRole("link", { name: /^Visit site/ })).toHaveCount(1);
  await expect(
    cards.first().getByRole("link", { name: "Visit site e2e project 1" }),
  ).toHaveAttribute("href", "https://one.example.com");

  // The whole card is a target: a click on the summary lands on the title's stretched link. "force" because Playwright
  // otherwise waits for the link to stop covering the text.
  await cards.nth(1).getByText("e2e summary").click({ force: true });
  await expect(page).toHaveURL("/en/projects/e2e-project-2");
  await expect(page.getByRole("heading", { level: 1 })).toHaveText("e2e project 2");
});

test("a watched project shows its last check, one that couldn't be checked shows nothing", async ({
  page,
}) => {
  await page.goto("/en/projects");
  const cards = page.getByRole("article");
  await expect(cards.nth(0)).toContainText("Online");
  await expect(cards.nth(0).getByText("checked 3 minutes ago")).toBeVisible();
  await expect(cards.nth(1)).toContainText("Not responding");
  await expect(cards.nth(2)).not.toContainText("checked");

  await page.goto("/fa/projects/e2e-project-2");
  await expect(page.getByText("آخرین بررسی: ۳ دقیقه پیش")).toBeVisible();
});

test("the case study has the facts, the text and links to its sections", async ({ page }) => {
  await page.goto("/en/projects/e2e-project-1");

  await expect(page).toHaveTitle("e2e project 1 — e2e test name");
  const facts = page.getByRole("complementary", { name: "Facts" });
  await expect(facts).toContainText("March 2024 – Present");
  await expect(facts.getByRole("link", { name: /^Visit site/ })).toHaveAttribute(
    "href",
    "https://one.example.com",
  );
  await facts.getByRole("link", { name: "Problem" }).click();
  await expect(page).toHaveURL(/#problem$/);
  await expect(page.getByRole("heading", { level: 2, name: "Problem" })).toBeInViewport();
  await expect(page.getByRole("list", { name: "System map: e2e project 1" })).toContainText("C#");

  await page.getByRole("link", { name: "All projects" }).click();
  await expect(page).toHaveURL("/en/projects");
});

test("an edit in the admin panel shows on the public page on the next request", async ({
  page,
}) => {
  // Read once before the edit, so the old answer is in the cache.
  await page.goto("/en/projects");
  await expect(page.getByRole("heading", { name: "e2e project 1" })).toBeVisible();

  await openAsAdmin(page, "/admin/projects/00000000-0000-7000-8000-000000000001");
  await page.getByLabel("Title").fill("e2e renamed");
  await page.getByRole("button", { name: "Save" }).click();
  await expect(page.getByRole("status", { name: "Notifications" })).toContainText("Project saved.");

  await page.goto("/en/projects");
  await expect(page.getByRole("heading", { name: "e2e renamed" })).toBeVisible();
  await expect(page.getByRole("heading", { name: "e2e project 1" })).toHaveCount(0);
  await page.goto("/en/projects/e2e-project-1");
  await expect(page.getByRole("heading", { level: 1 })).toHaveText("e2e renamed");
});

test("a project featured in the panel takes the place of Home's in-progress card", async ({
  page,
  request,
}) => {
  await page.goto("/en");
  const region = page.getByRole("region", { name: "Featured projects" });
  await expect(region).toContainText("In progress");

  await request.put(`${project1}/featured`, { data: { isFeatured: true }, headers: asAdmin });

  await page.goto("/en");
  await expect(region.getByRole("article")).toHaveCount(1);
  await expect(region.getByRole("link", { name: "e2e project 1", exact: true })).toHaveAttribute(
    "href",
    "/en/projects/e2e-project-1",
  );
  // The other language has featured nothing.
  await page.goto("/fa");
  await expect(page.getByRole("region", { name: "نمونه‌کارهای ویژه" })).toContainText(
    "در حال ساخت",
  );
});

test("the language switcher leads to the translation, or to the list when there is none", async ({
  page,
  request,
}) => {
  // The translation has an address of its own.
  await request.put(project4, {
    data: { slug: "another-address", title: "نمونه‌کار آزمایشی ۲", summary: "خلاصه" },
    headers: asAdmin,
  });

  await page.goto("/en/projects/e2e-project-2");
  await page.getByRole("link", { name: "فارسی" }).click();
  await expect(page).toHaveURL("/fa/projects/another-address");
  await expect(page.getByRole("heading", { level: 1 })).toHaveText("نمونه‌کار آزمایشی ۲");

  await page.goto("/en/projects/e2e-project-1");
  await page.getByRole("link", { name: "فارسی" }).click();
  await expect(page).toHaveURL("/fa/projects");
});

test("an address no project has is a localized 404", async ({ page }) => {
  const response = await page.goto("/fa/projects/no-such-project");

  expect(response?.status()).toBe(404);
  await expect(page.getByRole("heading", { level: 1 })).toHaveText("صفحه پیدا نشد");
});

for (const width of [360, 1440]) {
  test(`no sideways scroll at ${width}px, with and without a cover`, async ({ page, request }) => {
    await page.setViewportSize({ width, height: 800 });
    await request.put(project4, {
      data: {
        slug: "e2e-project-2",
        title: "نمونه‌کار آزمایشی ۲",
        summary: "خلاصه",
        coverImageId: "00000000-0000-7000-8000-0000000000c0",
        techStack: ["csharp", "dotnet", "react", "redis", "python"],
      },
      headers: asAdmin,
    });

    for (const path of [
      "/en/projects",
      "/en/projects/e2e-project-1",
      "/fa/projects",
      "/fa/projects/e2e-project-2",
    ]) {
      await page.goto(path);
      await expect(page.getByRole("heading", { level: 1 })).toBeVisible();
      await expectNoSidewaysScroll(page, path);
    }
    await expect(page.getByRole("img", { name: "e2e cover" })).toBeVisible();
  });
}
