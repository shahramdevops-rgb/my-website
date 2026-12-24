import { createHash, timingSafeEqual } from "node:crypto";
import { revalidateTag } from "next/cache";
import { isCacheTag } from "@/lib/api/cache-tags";
import { serverEnv } from "@/lib/env";

/**
 * `POST /internal/revalidate` `{ "tags": ["projects", …] }`: the API calls it after a change is saved, over the
 * internal network (Caddy answers /internal/* with 404 for everyone else). The secret is the second lock: another
 * container on that network, or a mistake in the proxy's rules, still can't empty the cache at will.
 */
export async function POST(request: Request): Promise<Response> {
  // Before the body is read: a stranger's request costs nothing.
  if (!isAuthorized(request.headers.get("authorization")))
    return new Response(null, { status: 401 });

  const tags = await readTags(request);
  // An unknown tag is a mistake in the API; it logs the 400. Accepting it would hide a page that never updates.
  if (!tags) return new Response(null, { status: 400 });

  // expire: 0 = the next visitor waits for the fresh answer. The usual "max" would still give them the old one and
  // fetch in the background: fine for a busy page, confusing for the admin who looks at the site after saving.
  for (const tag of tags) revalidateTag(tag, { expire: 0 });
  return new Response(null, { status: 204 });
}

function isAuthorized(header: string | null): boolean {
  // timingSafeEqual takes the same time wherever the first difference is, so the secret can't be guessed letter by
  // letter. It needs equal lengths, which the hashes have.
  const digest = (text: string) => createHash("sha256").update(text).digest();
  return timingSafeEqual(digest(header ?? ""), digest(`Bearer ${serverEnv().revalidateSecret}`));
}

async function readTags(request: Request): Promise<string[] | null> {
  let body: unknown;
  try {
    body = await request.json();
  } catch {
    return null;
  }
  const tags = typeof body === "object" && body !== null && "tags" in body ? body.tags : null;
  return Array.isArray(tags) && tags.length > 0 && tags.every(isCacheTag) ? tags : null;
}
