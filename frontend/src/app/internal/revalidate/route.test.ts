// @vitest-environment node
import { revalidateTag } from "next/cache";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { POST } from "./route";

const secret = "unit-test-secret-0123456789abcdef0123";

vi.mock("next/cache", () => ({ revalidateTag: vi.fn() }));

beforeEach(() => {
  vi.mocked(revalidateTag).mockClear();
  vi.stubEnv("API_INTERNAL_URL", "http://api:8080");
  vi.stubEnv("REVALIDATE_SECRET", secret);
});

function call(body: string, authorization?: string) {
  return POST(
    new Request("http://frontend:3000/internal/revalidate", {
      method: "POST",
      body,
      headers: authorization ? { authorization } : {},
    }),
  );
}

describe("POST /internal/revalidate", () => {
  it("drops every named tag at once", async () => {
    const project = "project:0192f0c1-0000-7000-8000-00000000abcd";
    const response = await call(
      JSON.stringify({ tags: ["projects", project] }),
      `Bearer ${secret}`,
    );

    expect(response.status).toBe(204);
    expect(vi.mocked(revalidateTag).mock.calls).toEqual([
      ["projects", { expire: 0 }],
      [project, { expire: 0 }],
    ]);
  });

  it.each([undefined, "Bearer ", "Bearer wrong", secret, `Bearer ${secret}x`])(
    "refuses %j without touching the cache",
    async (authorization) => {
      const response = await call(JSON.stringify({ tags: ["projects"] }), authorization);

      expect(response.status).toBe(401);
      expect(revalidateTag).not.toHaveBeenCalled();
    },
  );

  it.each([
    "",
    "not json",
    "null",
    "{}",
    '{"tags":[]}',
    '{"tags":"projects"}',
    '{"tags":["projects","typo"]}',
  ])("answers 400 to %j and drops nothing", async (body) => {
    const response = await call(body, `Bearer ${secret}`);

    expect(response.status).toBe(400);
    expect(revalidateTag).not.toHaveBeenCalled();
  });
});
