import { expect, type Page, test } from "@playwright/test";
import { forwardApiToMock, mockApi, openAsAdmin } from "./admin-session";

// The projects are those of e2e/mock-api.ts: three in English (the third archived), one in Persian that is the
// translation of the second. The mock keeps changes in memory, so every test starts by putting them back.
test.use({ locale: "en-US" });

test.beforeEach(async ({ page, request }) => {
  await request.post(`${mockApi}/e2e/reset-projects`);
  await forwardApiToMock(page);
});

const png = Buffer.from(
  "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==",
  "base64",
);

const english = (page: Page) => page.getByRole("region", { name: "English" });
const titles = (page: Page) =>
  english(page).getByRole("listitem").getByRole("link", { name: /^e2e/ });
const notifications = (page: Page) => page.getByRole("status", { name: "Notifications" });

test("create, edit and delete a project", async ({ page }) => {
  await openAsAdmin(page, "/admin/projects");
  await english(page).getByRole("link", { name: "New project in English" }).click();
  await expect(page.getByRole("heading", { level: 1 })).toHaveText("New project in English");

  // The body starts with the case-study headings, and the slug follows the title.
  await expect(page.getByLabel("Case study")).toHaveValue(
    /^## Problem\s+## Architecture\s+## Key decisions\s+## Results\s+## What went wrong\s+$/,
  );
  await page.getByLabel("Title").fill("Learning C# — a demo");
  await expect(page.getByLabel("Address (slug)")).toHaveValue("learning-csharp-a-demo");
  await page.getByLabel("Summary").fill("A summary.");
  await page.getByLabel("Started on").fill("2025-01-31");
  await page.getByLabel("Live address").fill("https://demo.example.com");
  await page.getByLabel("Live demo").selectOption("gym");
  await page.getByRole("checkbox", { name: "React" }).check();
  await page.getByRole("checkbox", { name: "C#" }).check();
  await page.getByLabel("Image file").setInputFiles({
    name: "cover.png",
    mimeType: "image/png",
    buffer: png,
  });
  await page.getByRole("button", { name: "Upload", exact: true }).click();
  await expect(page.getByRole("img", { name: "Current cover" })).toBeVisible();
  await page.getByRole("button", { name: "Create project" }).click();

  // The new project's own page, with everything that was entered.
  await expect(page).toHaveURL(/\/admin\/projects\/[0-9a-f-]{36}$/);
  await expect(notifications(page)).toContainText("Project created.");
  await expect(page.getByLabel("Title")).toHaveValue("Learning C# — a demo");
  await expect(page.getByLabel("Started on")).toHaveValue("2025-01-31");
  await expect(page.getByLabel("Live demo")).toHaveValue("gym");
  await expect(page.getByRole("checkbox", { name: "React" })).toBeChecked();
  await expect(page.getByRole("checkbox", { name: ".NET" })).not.toBeChecked();
  await expect(page.getByRole("img", { name: "Current cover" })).toBeVisible();

  // An existing address doesn't follow the title any more.
  await page.getByLabel("Title").fill("e2e renamed");
  await expect(page.getByLabel("Address (slug)")).toHaveValue("learning-csharp-a-demo");
  await page.getByRole("button", { name: "Save" }).click();
  await expect(notifications(page)).toContainText("Project saved.");
  await page.reload();
  await expect(page.getByLabel("Title")).toHaveValue("e2e renamed");

  await page.getByRole("link", { name: "All projects" }).click();
  await expect(titles(page)).toHaveCount(4);

  // Escape and "Keep it" keep the project; only the delete button deletes it.
  const deleteButton = page.getByRole("button", { name: "Delete “e2e renamed”" });
  const dialog = page.getByRole("dialog", { name: "Delete “e2e renamed”?" });
  await deleteButton.click();
  await expect(dialog.getByRole("button", { name: "Keep it" })).toBeFocused();
  await page.keyboard.press("Escape");
  await expect(dialog).toBeHidden();
  await expect(deleteButton).toBeFocused();
  await deleteButton.click();
  await dialog.getByRole("button", { name: "Keep it" }).click();
  await expect(titles(page)).toHaveCount(4);
  await deleteButton.click();
  await dialog.getByRole("button", { name: "Delete project" }).click();
  await expect(notifications(page)).toContainText("Project deleted.");
  await expect(titles(page)).toHaveCount(3);
  await page.reload();
  await expect(titles(page)).toHaveCount(3);
});

test("the order changes with the keyboard and is saved", async ({ page }) => {
  await openAsAdmin(page, "/admin/projects");
  await expect(titles(page)).toHaveText(["e2e project 1", "e2e project 2", "e2e project 3"]);

  // Pressed twice without waiting: both moves count, and the button that moved with its row keeps the focus.
  const moveUp = page.getByRole("button", { name: "Move “e2e project 3” up" });
  await moveUp.focus();
  await page.keyboard.press("Enter");
  await page.keyboard.press("Enter");
  await expect(titles(page)).toHaveText(["e2e project 3", "e2e project 1", "e2e project 2"]);
  await expect(moveUp).toBeFocused();
  await expect(moveUp).toHaveAttribute("aria-disabled", "true");
  await expect(english(page).getByRole("status")).toHaveText(
    "“e2e project 3” is now number 1 of 3.",
  );

  await page.reload();
  await expect(titles(page)).toHaveText(["e2e project 3", "e2e project 1", "e2e project 2"]);
});

test("an order based on an old list is refused and the list is read again", async ({ page }) => {
  await openAsAdmin(page, "/admin/projects");
  await expect(titles(page)).toHaveCount(3);
  // Meanwhile, in another tab:
  const status = await page.evaluate(async () => {
    const url = "/api/admin/projects/00000000-0000-7000-8000-000000000002";
    return (await fetch(url, { method: "DELETE" })).status;
  });
  expect(status).toBe(204);

  await page.getByRole("button", { name: "Move “e2e project 1” down" }).click();

  await expect(notifications(page)).toContainText("The list changed in the meantime.");
  await expect(titles(page)).toHaveText(["e2e project 1", "e2e project 3"]);
});

test("the featured star is saved; an archived project has none", async ({ page }) => {
  await openAsAdmin(page, "/admin/projects");
  const star = (n: number) =>
    page.getByRole("button", { name: `Featured on the home page: e2e project ${n}` });
  await expect(star(3)).toBeDisabled();
  await expect(star(1)).toHaveAttribute("aria-pressed", "false");

  await star(1).click();
  await expect(star(1)).toHaveAttribute("aria-pressed", "true");

  // Wait for the answer, not for the optimistic star, before the page is loaded again.
  await page.waitForLoadState("networkidle");
  await page.reload();
  await expect(star(1)).toHaveAttribute("aria-pressed", "true");
});

test("a refused save marks the fields, keeps the text and moves the focus", async ({ page }) => {
  await openAsAdmin(page, "/admin/projects/new?lang=en");
  await page.getByLabel("Title").fill("e2e project 1");
  await page.getByLabel("Case study").fill("## Problem\n\nA long text that must survive.");
  await page.getByLabel("Health check address").fill("http://insecure.example.com");
  await page.getByRole("button", { name: "Create project" }).click();

  await expect(page.getByRole("main").getByRole("alert")).toHaveText(
    "Not saved: check the marked fields.",
  );
  await expect(page.getByLabel("Summary")).toBeFocused();
  await expect(page.getByLabel("Summary")).toHaveAccessibleDescription(/Fill this in\.$/);
  await expect(page.getByLabel("Health check address")).toHaveAccessibleDescription(
    /must start with https:\/\/\.$/,
  );
  await expect(page.getByLabel("Case study")).toHaveValue(/must survive\.$/);

  await page.getByLabel("Summary").fill("A summary.");
  await page.getByLabel("Health check address").fill("");
  await page.getByRole("button", { name: "Create project" }).click();

  await expect(page.getByLabel("Address (slug)")).toBeFocused();
  await expect(page.getByLabel("Address (slug)")).toHaveAccessibleDescription(
    /Another project in this language already uses this\.$/,
  );
});

test("a session that ended loses nothing of the form", async ({ page, context }) => {
  await openAsAdmin(page, "/admin/projects/new?lang=en");
  await page.getByLabel("Title").fill("Typed before the session ended");
  await context.clearCookies();

  await page.getByRole("button", { name: "Create project" }).click();

  await expect(page.getByRole("main").getByRole("alert")).toContainText("Your session has ended.");
  await expect(page.getByLabel("Title")).toHaveValue("Typed before the session ended");
});

test("an image goes into the case study where the cursor was", async ({ page }) => {
  await openAsAdmin(page, "/admin/projects/new?lang=en");
  const text = page.getByLabel("Case study", { exact: true });
  await text.fill("Before\n\nAfter");
  await text.evaluate((field: HTMLTextAreaElement) => field.setSelectionRange(7, 7));
  await page.getByLabel("Image for the text").setInputFiles({
    name: "desk.png",
    mimeType: "image/png",
    buffer: png,
  });
  await page
    .getByRole("group", { name: "Image in the case study" })
    .getByLabel("What the image shows")
    .fill("The lockers");
  await page.getByRole("button", { name: "Upload and insert at the cursor" }).click();

  // On a line of its own, and the next word typed goes behind it.
  await expect(text).toHaveValue("Before\n\n![The lockers](/media/e2e/cover.png)\n\nAfter");
  await expect(text).toBeFocused();
  await page.keyboard.type(" typed");
  await expect(text).toHaveValue(/cover\.png\) typed\n\nAfter$/);
});

test("a file that is no image is refused", async ({ page }) => {
  await openAsAdmin(page, "/admin/projects/new?lang=en");
  await page.getByLabel("Image file").setInputFiles({
    name: "cover.png",
    mimeType: "image/png",
    buffer: Buffer.from("<svg onload=alert(1)>"),
  });
  await page.getByRole("button", { name: "Upload", exact: true }).click();

  await expect(page.getByLabel("Image file")).toHaveAccessibleDescription(
    "This file is not a JPEG, PNG or WebP image.",
  );
});

test("a translation starts from the facts of the original", async ({ page }) => {
  await openAsAdmin(page, "/admin/projects");
  await expect(
    english(page).getByRole("link", { name: "Persian version", exact: true }),
  ).toHaveCount(2);
  await english(page).getByRole("link", { name: "Write the Persian version" }).first().click();

  await expect(page.getByRole("heading", { level: 1 })).toHaveText(
    "Persian version of “e2e project 1”",
  );
  await expect(page.getByLabel("Address (slug)")).toHaveValue("e2e-project-1");
  await expect(page.getByLabel("Live address")).toHaveValue("https://one.example.com");
  await expect(page.getByLabel("Title")).toHaveValue("");
  await expect(page.getByLabel("Title")).toHaveAttribute("dir", "rtl");
  await expect(page.getByLabel("Case study")).toHaveValue(/^## مسئله/);
  await page.getByLabel("Title").fill("نمونه‌کار آزمایشی ۱");
  // The slug came from the original: a Persian title doesn't empty it.
  await expect(page.getByLabel("Address (slug)")).toHaveValue("e2e-project-1");
  await page.getByLabel("Summary").fill("خلاصه");
  await page.getByRole("button", { name: "Create project" }).click();
  await expect(notifications(page)).toContainText("Project created.");

  await page.goto("/admin/projects");
  await expect(
    english(page).getByRole("link", { name: "Persian version", exact: true }),
  ).toHaveCount(3);
});

test("a project that doesn't exist shows the panel's own not-found page", async ({ page }) => {
  await openAsAdmin(page, "/admin/projects/00000000-0000-7000-8000-00000000ffff");

  await expect(page.getByRole("heading", { level: 1 })).toHaveText("Not found");
  await expect(page.getByRole("navigation", { name: "Admin" })).toBeVisible();
});

for (const width of [360, 1440]) {
  test(`Persian and right-to-left, without overflow at ${width}px`, async ({ page, context }) => {
    await page.setViewportSize({ width, height: 800 });
    await openAsAdmin(page, "/admin/projects");
    await context.addCookies([{ name: "lang", value: "fa", url: "http://localhost:3100" }]);

    for (const [path, heading] of [
      ["/admin/projects", "نمونه‌کارها"],
      ["/admin/projects/new?lang=fa", "نمونه‌کار جدید به فارسی"],
      ["/admin/projects/00000000-0000-7000-8000-000000000001", "ویرایش نمونه‌کار"],
    ] as const) {
      await page.goto(path);
      await expect(page.getByRole("heading", { level: 1 })).toHaveText(heading);
      await expect(page.locator("html")).toHaveAttribute("dir", "rtl");
      const overflow = await page.evaluate(
        () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
      );
      expect(overflow, path).toBe(0);
    }
  });
}
