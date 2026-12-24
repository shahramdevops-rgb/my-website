import { defineConfig, devices } from "@playwright/test";

const port = 3100;
const mockApiPort = 3101;
const baseURL = `http://localhost:${port}`;
// Must match e2e/revalidate.spec.ts.
const revalidateSecret = "e2e-secret-0123456789abcdef0123456789";
// These change the mock's projects, which other pages (Home) read too.
const changesProjects = /projects\.spec\.ts$/;

export default defineConfig({
  testDir: "./e2e",
  globalSetup: "./e2e/global-setup.ts",
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  reporter: process.env.CI ? "github" : "list",
  use: {
    baseURL,
    trace: "retain-on-failure",
  },
  // Tests that only read run in parallel; the ones that change projects follow, one at a time.
  // To run only those: pnpm e2e --project changes-projects --no-deps
  projects: [
    { name: "chromium", use: { ...devices["Desktop Chrome"] }, testIgnore: changesProjects },
    {
      name: "changes-projects",
      use: { ...devices["Desktop Chrome"] },
      testMatch: changesProjects,
      dependencies: ["chromium"],
      workers: 1,
    },
  ],
  webServer: [
    {
      // Fake API with fixed answers (see the file), instead of the .NET API + PostgreSQL.
      command: "node e2e/mock-api.ts",
      url: `http://localhost:${mockApiPort}/api/site`,
      env: {
        MOCK_API_PORT: String(mockApiPort),
        // For the call the API makes after a save.
        APP_URL: baseURL,
        REVALIDATE_SECRET: revalidateSecret,
      },
      reuseExistingServer: !process.env.CI,
    },
    {
      // Tests run against a production build, the same code visitors get (not the dev server).
      // `next start` warns that it "does not work" with output: "standalone"; it still serves the build fine.
      // Production runs .next/standalone/server.js in the Docker image instead (P2-T5).
      // In CI the job's Build step already ran `next build`; locally `pnpm e2e` builds first.
      command: process.env.CI
        ? `next start --port ${port}`
        : `next build && next start --port ${port}`,
      url: baseURL,
      env: {
        API_INTERNAL_URL: `http://localhost:${mockApiPort}`,
        REVALIDATE_SECRET: revalidateSecret,
      },
      reuseExistingServer: !process.env.CI,
      timeout: 180_000,
    },
  ],
});
