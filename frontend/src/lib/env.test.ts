import { describe, expect, it } from "vitest";
import { parseServerEnv } from "./env";

const valid = {
  API_INTERNAL_URL: "http://api:8080",
  REVALIDATE_SECRET: "0123456789abcdef0123456789abcdef",
};

describe("parseServerEnv", () => {
  it("returns the API URL without a trailing slash", () => {
    const env = parseServerEnv({ ...valid, API_INTERNAL_URL: "http://api:8080/" });

    expect(env).toEqual({
      apiInternalUrl: "http://api:8080",
      revalidateSecret: valid.REVALIDATE_SECRET,
    });
  });

  it("reports every missing value at once", () => {
    expect(() => parseServerEnv({})).toThrow(
      /API_INTERNAL_URL is not set\.\n- REVALIDATE_SECRET must have at least 32 characters/,
    );
  });

  it("fails when API_INTERNAL_URL is not an http(s) URL", () => {
    expect(() => parseServerEnv({ ...valid, API_INTERNAL_URL: "api:8080" })).toThrow(
      "API_INTERNAL_URL must be an absolute http(s) URL",
    );
  });

  it("refuses a short secret without repeating it", () => {
    let message = "";
    try {
      parseServerEnv({ ...valid, REVALIDATE_SECRET: "change-me" });
    } catch (error) {
      message = String(error);
    }

    expect(message).toContain("REVALIDATE_SECRET must have at least 32 characters");
    expect(message).not.toContain("change-me");
  });
});
