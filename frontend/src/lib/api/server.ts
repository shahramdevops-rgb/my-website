import "server-only";
import { cookies } from "next/headers";
import createClient, { type Client } from "openapi-fetch";
import { serverEnv } from "@/lib/env";
import type { paths } from "./schema";

export type ApiClient = Client<paths>;

/**
 * API client for Server Components and route handlers. It calls the API directly over the internal network
 * (`API_INTERNAL_URL`), so server-side requests never leave the machine or pass through Caddy.
 */
export function createServerApi(headers?: Record<string, string>): ApiClient {
  return createClient<paths>({ baseUrl: serverEnv().apiInternalUrl, headers });
}

/**
 * How long a cached answer lives when nobody drops it. Normally the API does, right after a change; this is the
 * safety net for a call that got lost (the front-end was restarting, the network hiccuped): old content for an hour
 * at most, not until the next deploy.
 */
const cachedSeconds = 60 * 60;

/**
 * Same, but its answers stay in Next's data cache until one of `tags` is revalidated (src/lib/api/cache-tags.ts,
 * /internal/revalidate). For public data only: every visitor gets the same cached answer.
 */
export function createCachedServerApi(...tags: [string, ...string[]]): ApiClient {
  return createClient<paths>({
    baseUrl: serverEnv().apiInternalUrl,
    // Passing `next` to GET() instead would do nothing, silently: openapi-fetch puts its options into a Request
    // object, which drops every field it doesn't know. Next reads it from fetch's second argument.
    fetch: (request) => fetch(request, { next: { tags, revalidate: cachedSeconds } }),
  });
}

/**
 * Same as createServerApi, but forwards the visitor's cookies, so the API sees the logged-in admin (used from P5).
 * Reading cookies makes the page render per visitor: use it only where the response depends on who asks.
 */
export async function createServerApiWithCookies(): Promise<ApiClient> {
  const cookieHeader = (await cookies()).toString();
  return createServerApi(cookieHeader ? { cookie: cookieHeader } : undefined);
}
