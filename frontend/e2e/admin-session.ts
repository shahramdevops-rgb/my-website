import { expect, type Page } from "@playwright/test";

// Must match e2e/mock-api.ts.
export const admin = { email: "admin@e2e.test", password: "e2e correct passphrase" };
// Must match playwright.config.ts.
export const mockApi = "http://localhost:3101";

/**
 * In production Caddy sends the browser's `/api/*` and `/media/*` requests to the API; `next start` has no such
 * routes. Here they are forwarded to the mock API instead — with their cookies, and its Set-Cookie answers reach the
 * browser, so the session cookie behaves as it does behind Caddy.
 */
export async function forwardApiToMock(page: Page): Promise<void> {
  await page.route(/^http:\/\/localhost:\d+\/(api|media)\//, async (route) => {
    const url = new URL(route.request().url());
    const response = await route.fetch({ url: `${mockApi}${url.pathname}${url.search}` });
    await route.fulfill({ response });
  });
}

/** Fills in the login form of the page that is open (in English). */
export async function signIn(
  page: Page,
  email = admin.email,
  password = admin.password,
): Promise<void> {
  await page.getByLabel("Email").fill(email);
  await page.getByLabel("Password").fill(password);
  await page.getByRole("button", { name: "Sign in" }).click();
}

/** Opens a panel page as the signed-in admin: the login page is on the way, as for a real visit. */
export async function openAsAdmin(page: Page, path: string): Promise<void> {
  await page.goto(path);
  await signIn(page);
  await expect(page).toHaveURL(new RegExp(`${path.replace(/[?.]/g, "\\$&")}$`));
}
