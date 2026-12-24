import { expect, test } from "@playwright/test";

// Must match playwright.config.ts.
const headers = { authorization: "Bearer e2e-secret-0123456789abcdef0123456789" };
const url = "/internal/revalidate";

// The hook answers in the production build. That an edit really shows on a public page is tested with the first page
// whose data is cached (P6-T7).
test("the revalidation hook takes known tags from the API only", async ({ request }) => {
  const data = { tags: ["projects"] };

  expect((await request.post(url, { data })).status()).toBe(401);
  expect((await request.post(url, { data, headers })).status()).toBe(204);
  expect((await request.post(url, { data: { tags: ["typo"] }, headers })).status()).toBe(400);
  expect((await request.get(url, { headers })).status()).toBe(405);
});
