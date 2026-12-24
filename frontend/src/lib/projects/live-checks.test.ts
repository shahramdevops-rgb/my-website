import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { getLiveChecks } from "./live-checks";

vi.mock("server-only", () => ({}));
vi.mock("next/headers", () => ({ cookies: vi.fn() }));
vi.mock("@/lib/env", () => ({ serverEnv: () => ({ apiInternalUrl: "http://api.test" }) }));

const checkedAt = "2026-12-25T10:00:00+00:00";

function answer(body: unknown, status = 200) {
  const fetchMock = vi.fn(async (request: Request) => {
    expect(request.url).toBe("http://api.test/api/projects/health?lang=en");
    return Response.json(body, { status });
  });
  vi.stubGlobal("fetch", fetchMock);
}

describe("getLiveChecks", () => {
  beforeEach(() => vi.spyOn(console, "error").mockImplementation(() => {}));
  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });

  it("keeps what was really checked and leaves out the unknown", async () => {
    answer([
      { slug: "up", state: "up", checkedAt },
      { slug: "down", state: "down", checkedAt },
      { slug: "never-checked", state: "unknown", checkedAt: null },
      { slug: "cannot-check", state: "unknown", checkedAt },
    ]);

    const checks = await getLiveChecks("en");

    expect([...checks.keys()]).toEqual(["up", "down"]);
    expect(checks.get("down")).toMatchObject({ state: "down", checkedAt });
  });

  it("is empty when the API answers with an error", async () => {
    answer({ title: "boom", status: 500 }, 500);

    expect(await getLiveChecks("en")).toEqual(new Map());
  });

  it("is empty when the API can't be reached", async () => {
    vi.stubGlobal("fetch", vi.fn().mockRejectedValue(new TypeError("fetch failed")));

    expect(await getLiveChecks("en")).toEqual(new Map());
  });
});
