# CLAUDE.md — Project guide for Claude

Read this file first in every session. It gives you the project context, how to work, the key rules and the
architecture decisions in short form, and where the full details live.

---

## 1. Project in one paragraph

Personal website of **Mahdi Azghandi** (the public name, ADR-017; the owner goes by **Shahram** — use Shahram in
replies and docs; Shahram Azghandi is the `alternateName`), a
**full-stack engineer: C#/.NET back-end + React/TypeScript front-end** (ADR-022). It combines an online resume, a
portfolio with **live demos** on real sandbox APIs, a technical blog with moderated comments, a services page to
attract freelance clients, a contact form and a newsletter signup (sending disabled). Audience: employers (often
European), potential clients, blog readers. Content is **Persian (RTL) and English (LTR)** from the first page.
It is also a **learning project**: Shahram is learning React/Next.js while building it and wants to understand *why*
each technical decision is made. Target: launch in ≈ 6 months (≈ April 2027).

**Architecture (ADR-021):** two apps behind **one origin** — a **Next.js 16 front-end** (`frontend/`, React 19,
TypeScript) and an **ASP.NET Core 10 API** (`src/PersonalSite.Api`). Caddy routes `/api/*` (and a few machine
endpoints) to the API and everything else to Next.js. Phase 1 built a Razor Pages front-end; it is retired (P2-T1).

**Positioning (filter for every feature):** *a full-stack engineer who builds real systems under hard constraints
and engineers AI into them — and this site is the proof.* Pillars: **show, don't tell** (Bento home, keyboard hero,
live demos, X-Ray mode, honest telemetry), **readable by machines & AI** (structured résumé, `curl`, OpenAPI, MCP,
local-model search, an assistant that answers from the site's own content), **become a
reference** (Persian content on .NET under Iranian constraints). Every showpiece must
reveal something real about the back-end. Details and rejected ideas: `roadmap.md`.

## 2. Current status

- **Done:** P0 — Foundation (solution, Docker, EF Core + PostgreSQL, tests, CI on GitHub `shahramdevops-rgb/my-website`).
  P1 — Razor front-end (T1–T8) — **retired** on 2026-10-18 by the full-stack decision (ADR-021…027); P1-T9…T11 cancelled.
- **Done in P2:** `P2-T1` (`PersonalSite.Web` → `PersonalSite.Api`; Razor UI, Tailwind CLI, Alpine, resx removed; fonts moved to `frontend/src/fonts/`).
  `P2-T2` (build-time `openapi/v1.json`, CI stale check; `GET /api/site`; FeatureManagement with all §10 flags).
  `P2-T3` (`frontend/` scaffold: Next 16.4, React 19.3, TS 6.0, pnpm 10, ESLint 9 + Prettier, Vitest, Playwright; CI `frontend` job).
  `P2-T4` (`pnpm gen:api` → `src/lib/api/schema.d.ts`, server/browser `openapi-fetch` clients, `src/lib/env.ts`
  checked at start by `instrumentation-node.ts` (exit 1), home page shows the name from `/api/site`; e2e uses `e2e/mock-api.ts`).
  `P2-T5` (`frontend/Dockerfile`, compose `caddy` + `frontend`, `deploy/Caddyfile.dev`, dev `/api` rewrite on :3000).
  `P2-T6` (next-intl without its middleware: `app/[locale]` + `dynamicParams = false`, `messages/{fa,en}.json` + parity
  test, `proxy.ts` 302 for `/` (cookie `lang` → Accept-Language → fa), `src/lib/format/` on Intl with P1's vectors).
  `P2-T7` (`proxy.ts` nonce CSP per page view + `nosniff`/`Referrer-Policy`/`Permissions-Policy` from
  `src/lib/security/headers.ts`; every page dynamic via `connection()` in the `[locale]` layout; `e2e/csp.spec.ts`;
  e2e now runs in CI).
  `P2-T8` (Tailwind v4 via `@tailwindcss/postcss`; tokens in `src/styles/globals.css` + Vitest contrast test; fonts via
  `next/font/local` in `src/lib/fonts.ts`; `HtmlDocument` shell; pre-paint `ThemeScript` with the nonce from `x-nonce`;
  `ThemeToggle` (`aria-pressed`) on the placeholder home until P2-T9's header; `e2e/theme.spec.ts`).
  `P2-T9` (`[locale]` layout: skip link, `SiteHeader` + `MobileMenu`, `LanguageSwitcher` = plain `<a>` + `lang` cookie +
  cross-document View Transitions, `SiteFooter`; `[locale]/[...rest]` + `not-found.tsx` + `error.tsx`; `proxy.ts`
  rewrites unknown languages to a localized 404; `e2e/layout.spec.ts`).
  `P2-T10` (`src/components/ui/`: Button/ButtonLink, Card, BentoGrid + BentoCard with cursor spotlight, Tag, Badge,
  SectionHeader, FormField, Alert; dev-only `/{locale}/_styleguide` (folder `%5Fstyleguide`, 404 in production)).
- **Done in P3:** `P3-T1` (`Content/resume.{fa,en}.json` → `ResumeProfile` records, strict JSON + `ResumeContentValidator`
  on `ValidateOnStart`, fa/en must state the same facts; `GET /api/resume?lang=fa|en` via `LanguageParameter`; TS types regenerated).
  `P3-T2` (Home Bento in `src/components/bento/`: hero with résumé headline + pitch + status-line slot, keyboard slot
  listing `techStack`, two audience paths, "In progress" cards for projects/demo/posts; `getResume` in `src/lib/resume/`;
  `e2e/home.spec.ts`; Lighthouse a11y 100 on fa/en mobile + desktop).
  `P3-T3` (keyboard hero in `src/components/keyboard/`: CSS poster first, lazy R3F + drei scene after hydration when
  WebGL + no reduced motion, button list + glass card as the accessible equivalent, real keys by `event.code` scoped
  to pointer-over/focus-within; keycaps from `src/lib/keyboard/keycaps.ts`; `e2e/keyboard.spec.ts`).
  `P3-T4` (`/{locale}/about`: `@next/mdx` + `src/mdx-components.tsx`; prose in `frontend/content/about.{fa,en}.mdx`
  (`@content/*` alias; pages pass components in, no imports in MDX; Prettier skips `*.mdx`); `Timeline` + `Skills`
  from the résumé, `Bridge` cards, `PhotoSlot` placeholder; `src/lib/content/content.test.ts` = fa/en structure parity).
  `P3-T5` (`/{locale}/services`: prose in `content/services.{fa,en}.mdx` with `ServiceList`/`Service` + `Steps`/`Step`
  from `src/components/services/`; step numbers = CSS counter in `globals.css` (`persian` counter style on fa);
  `ProjectCta` → `/contact?type=project`, text in `services.cta`; `e2e/services.spec.ts`).
  `P3-T6` (`/{locale}/resume` from `/api/resume`: `src/components/resume/` Experience/Education/Skills + disabled
  `DownloadPdf` until P9; `formatPeriod` on `formatYearMonth` (Persian months on fa); print = light palette in
  `@media print` (test = light values) + `print:hidden` header/footer; `e2e/resume.spec.ts` incl. print emulation).
  `P3-T7` (`/{locale}/contact`: cards from `site.social` in `src/components/contact/` (only configured links; none →
  an Alert "coming soon"), form placeholder with the "In progress" Badge until P9; `?type=hiring|project` picks the
  intro via `parseContactRequestType` (unknown → general, never echoed); email obfuscated by `EmailLink` (client leaf,
  reversed char codes from `src/lib/contact/email.ts`, `mailto:` built after hydration; also in the footer);
  `e2e/contact.spec.ts`).
  `P3-T10` (résumé `alsoUsed` beside `techStack` — one id space, ≤ 8, fa/en same ids; keyboard: shallower keys
  above the main grid, in its columns (same width, so the names read) in poster + scene (`Keycap.row` = `main|also`,
  `keycapsIn()`), main keys unchanged; camera looks down from 60°, poster tilt 25°; separate small button group
  "Also worked with"; résumé skills group of the same name; e2e mock has Python + Redis).
  `P3-T11` (every `ResumeTech` has a `category` = C# `TechCategory` → OpenAPI enum → TS union
  `backend|frontend|database|devops`, same in fa/en; `alsoUsed` + Linux, Nginx, RabbitMQ, Tailwind CSS (≤ 12 = three
  rows); card shows the category, buttons have it as accessible description (`home.stack.categories.*`); stage 4:3 on
  phones; 3D camera fits by projecting the case's corners + lens shift `setViewOffset` onto the bottom margin;
  follow-up at Shahram's request: one keyboard row per category (`keyboardLayout(keycaps)`, "also" keys 0.8 wide) and
  the card opens in a 12rem band above the stage (hint in a dashed outline when closed), never over the keys).
  `P3-T12` (category colorway: tokens `--color-cat-*` (mark) + `--color-cat-*-soft` (keycap body) in dark/light/print,
  class map `components/keyboard/category-colors.ts`, `CategoryLegend` under the stage, `CategoryMark` dot on buttons
  and the card; scene reads the same tokens; accent still only the active key; contrast test covers every pair).
  `P3-T13` (a switch per category in `keyboard-sound.ts`: `switchProfiles` Blue/Brown/Red/Box Navy as layer data,
  pure `strokeLayers()` adds per-key pitch, plate position from `keyPosition()` (edges hollower, back rows brighter),
  higher "also" keys and per-press jitter of timing/filter/decay/gain; Brown/Red release = one soft tick).
  `P3-T14` (light ripple per press in the pressed key's category color: `components/keyboard/ripple.ts`, delay =
  `keyDistance()` × 60 ms, 350 ms per key; poster overlay + `animate-key-ripple`, scene color lerp in `useFrame`;
  reduced motion → only the pressed key lights, `e2e/keyboard.spec.ts`).
  `P3-T9` (keyboard sound, added 2026-10-25: `src/lib/sound/keyboard-sound.ts` synthesizes a clicky Blue-switch
  sound (click/tick/clack) with Web Audio per key down/up (pitch per key + jitter), silent before the first user activation; `SoundToggle` next to the
  language switcher, `localStorage.sound = "on"` mirrored as `data-sound="on"` by the pre-paint script, CSS variant
  `sound-on:`; `e2e/sound.spec.ts` counts started audio sources). **Off by default since `P3-T17`** (2026-12-25, Shahram:
  the sound must not annoy visitors).
  `P3-T8` (`/{locale}/decisions`: six cards in `content/decisions.{fa,en}.mdx` with `DecisionList`/`Decision` +
  `Challenge`/`Choice`/`Why` from `src/components/decisions/` (each an `article`, parts a `<dl>`, labels from
  `decisions.parts`); three from this site's ADRs, three about the gym, Yalfan and the cinema; linked from the
  hiring path, About and Resume (`t.rich` link); `e2e/decisions.spec.ts`).
  `P3-T15` (AI in the content, 2026-12-25: résumé headline/summary + skill group "AI engineering" + InterviewCoach entry,
  `AiCard` = full row under the hero on Home, service "AI in your software"; the site's assistant (P12-T9) shows as
  "In progress" while `Ai.Chat` is off. LLM/RAG experience is Shahram's own statement, the old code is lost: never invent details about it).
- **Done in P4:** `P4-T1` (`compose.prod.yaml`: GHCR images by `IMAGE_TAG`, `build: !reset`, restart + log caps, only
  Caddy on 80/443(+udp), `uploads`/`dpkeys` volumes on `/app/data/*`, `.env` as the api `env_file`; `deploy/Caddyfile`
  with `SITE_HOST`/`REDIRECT_HOSTS`/`ACME_EMAIL` from env, `/internal/*` + `/health/*` blocked;
  checked locally as `localhost` on Caddy's local CA; HSTS on every response set by Caddy).
  `P4-T2` (`UseForwardedHeaders` trusting loopback + `ReverseProxy:TrustedNetworks` = the prod compose network pinned
  to `172.30.0.0/24`; `UseHsts` outside Development; Data Protection keys in `/app/data/dp-keys` via
  `appsettings.Production.json`, app name `PersonalSite`; `--migrate` = migrate and exit (`MigrationCommand`)).
  `P4-T3` (`.github/workflows/release.yml`: on `v*` tag or manual → calls `ci.yml` via `workflow_call` → matrix
  builds both images for linux/amd64, pushes to GHCR tagged `vX.Y.Z` + `sha-<short>`, never `latest`; verified by
  `v0.1.0` on 2026-10-23; packages are public, the server needs no registry login).
  `P4-T4` **live since 2026-12-24: `v0.2.0` at `https://mahdiazghandi.ir`** (`deploy/README.md`; `deploy/scripts/deploy.sh vX.Y.Z [--before-public]`: checkout
  tag → images, network and gateway config checked → `--migrate` → `up --wait` → check inside the gateway → HTTPS check →
  prune own images); the server downloads nothing (tag by `git push` over SSH, images by `docker load`). Compose's connection string has `GSS Encryption Mode=Disable` (chiseled image has no libgssapi).
  `P4-T5` (`deploy/scripts/backup.sh`: `pg_dump -Fc` + uploads tar → `/opt/personalsite/backups/<UTC time>.*`, both
  renamed from `.partial` together, 14-day rotation after success, cron 03:45; PC pulls copies with `scp`;
  `restore.sh <time>|latest --yes`: safety backup → stop → dropdb/createdb → `pg_restore --single-transaction` →
  uploads → up; drill done locally into a fresh stack, server drill after the first deploy — `deploy/README.md §7`).
  `P4-T6` done 2026-12-24 (ADR-029): the site runs on the server of Shahram's project
  **Yalfan** (not the gym's any more), whose proxy owns 80/443 and forwards our hostnames to the service `personalsite`
  = our gateway (Caddy, `deploy/gateway/Caddyfile`, env `SITE_HOST`/`SITE_NOINDEX`/`PROXY_SUBNET`), the only container on
  the external network `yalfan_personal-front` (`10.201.89.0/24`); upstreams are the aliases `personalsite-api` /
  `personalsite-frontend`, never `api`/`frontend`; `header_up X-Forwarded-For {client_ip}`; no published ports; own
  networks `internal` + `isolated`. Contract, order of the first deploy: `deploy/SHARED-SERVER.md`. The rule that sent `curl`
  on `/` to the API is out until P10-T5 brings the résumé card (without it, v0.2.0 answers `curl` with a 404).
  `P4-T7` (hardening for the shared server: `x-hardening` in `compose.prod.yaml` = `cap_drop ALL` (db adds back 5, the
  gateway 1), `no-new-privileges`, `read_only` + tmpfs, `pids_limit 256`; db only on the network `backend`; bodies:
  gateway 10 MB, Kestrel 1 MB; verified locally — `deploy/SHARED-SERVER.md §4`, repeat the checks on the server).
  `P4-T8` done 2026-12-24 (first public version: `mainNav` leaves out sections with `ready: false`
  (blog → P7-T5); `src/app/icon.svg`, excluded in `proxy.ts`' matcher; `SITE_NOINDEX=true` until launch;
  the keyboard's card lists project names only, so it ends above the keys: keep résumé `organization` short, e2e checks it).
  `P4-T9` (the server's turn, one deploy at a time with Yalfan: `take_turn`/`on_exit` in `deploy.sh`, `flock` on
  `~/server-turn/lock`, exit 75 = refused; images go up as `personalsite-<tag>.tar.gz` and `deploy.sh` loads them; contract in
  `deploy/SHARED-SERVER.md`, change it only together with Yalfan; counts once a release with it runs on the server).
- **Done in P5:** `P5-T1` (`AppDbContext : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>`, `AppUser` in
  `Infrastructure/Identity` (UUID v7); migration `AddIdentity` with snake_case tables via
  `Persistence/Configurations/IdentityConfigurations.cs`; `Api/Configuration/AdminAuthentication.cs`: password length
  ≥ 12 only, lockout 5 → 15 min, cookie `__Host-admin` HttpOnly/Secure/Strict/7 days sliding, 401/403 instead of
  redirects; `tests/…/Identity/AdminAuthenticationTests.cs`).
  `P5-T2` (`Persistence/Seed/AdminSeeder` after migrations in `--migrate` and Development startup: role `Admin`
  (`AppRoles`), creates the admin from `Admin__Email`/`Admin__Password` only if no admin exists, one transaction;
  unset → warning; half-set → fails; short password → fails; dev compose passes `Admin__*` from `.env`; no
  registration endpoint, guarded by a test).
  `P5-T3` (`POST /api/auth/login|logout`, `GET /api/auth/me` in `Endpoints/AuthEndpoints.cs` + `Api/Auth/AdminSignIn`;
  one generic `401 auth.invalid_credentials` + decoy hash; rate limit `login` 10/IP/15 min → 429 + `Retry-After`;
  `CrossOriginProtectionMiddleware` = Fetch Metadata + `Origin` fallback for unsafe methods → 403; `no-store` on
  `/api/auth/*`; ProblemDetails `code`s in `ErrorCodes.cs`; auth tests share the `AdminAccountTests` xUnit collection).
  `P5-T4` (policy `Admin` in `Api/Configuration/AuthorizationPolicies.cs`, set once on the `/api/admin` group;
  `GET /api/admin/dashboard` (zeros, `Application/Admin/`) pulled in from P5-T5; `Auth/AdminAuthorizationTests` reads
  the routing table: policy metadata, anonymous → 401, non-admin → 403; test helper `TestUser`).
  `P5-T5` (admin panel `app/admin/` = own root layout, no locale prefix, language from the `lang` cookie
  (`setupAdminLocale()` in every admin layout/page); `proxy.ts` → `/admin/login?next=` without the cookie +
  `noindex`/`no-store`; `(panel)` layout checks `GET /api/auth/me`; `LoginForm` (`useActionState`, browser → API);
  `safeNextPath` against open redirects; `ToastProvider`/`useToast` + `setFlash`; sidebar sections `ready: false` until
  their phase (`src/lib/admin/navigation.ts`); `e2e/admin.spec.ts` forwards browser `/api` calls to the mock with
  `page.route`; API JSON numbers strict → OpenAPI `integer`).
- **Done in P6:** `P6-T1` (Domain only: `Common/Slug` value object (`[a-z0-9]` words + single hyphens, ≤ 80,
  `TryCreate`/`Create`), internal `Common/Guard` (bad input in an entity method = bug → `ArgumentException`);
  `Projects/Project` (+ `ProjectStatus`, closed enum `DemoKey` Cinema|Gym, links as `Uri`: absolute, no user info,
  `HealthUrl` https only, tech stack = résumé tech ids (slug shape, distinct, ≤ 20; existence checked in P6-T4),
  archived ⇒ never featured,
  `Feature`/`Unfeature`/`Archive`/`Reorder`); `Media/MediaFile` (relative storage key only, width + height together);
  max lengths as `const`s on the entities for P6-T2's EF config and P6-T4's validators).
  `P6-T2` (migration `AddProjectsAndMediaFiles`: `projects` + `media_files`, configs in `Persistence/Configurations/`,
  converters in `Persistence/Conversions/` (language `fa`/`en`, slug, `Uri.OriginalString`), tech stack
  `varchar(40)[]`, unique `(language, slug)` + `(translation_group, language)` + `storage_key`, cover FK `RESTRICT`,
  check constraints mirror domain rules; `Projects/ProjectPersistenceTests`).
  `P6-T3` (`Application/Media`: `ImageInspector` = format + size from magic bytes/header (JPEG, PNG, WebP), `MediaService`
  upload (≤ 5 MB, ≤ 10,000 px, key `yyyy/MM/<uuid7>.<real ext>`, bytes then record) + open (only keys with a record);
  `Infrastructure/Files/LocalFileStorage` (`Media:UploadsPath` = `data/uploads` → `/app/data/uploads`, temp + rename,
  keys must stay under the root); `POST /api/admin/media` (own 5 MB + 64 KB body limit, `DisableAntiforgery`) and
  `GET /media/{**key}` (immutable, 1 year); `Result<T>`/`Error`/`ErrorKind` in `Application/Common/Results` →
  `ErrorResults.ToProblem()`; Application now references EF Core (ADR-004), `IAppDbContext.MediaFiles`).
  `P6-T4` (`Application/Projects`: create/update commands sharing `IProjectFields` + FluentValidation
  `ProjectFieldsValidator` (field error codes in `Common/Validation/FieldErrorCodes`; tech ids must be résumé ids),
  `ProjectAdminService` list (paged, `Common/Paging`)/get/create/update/delete, body rendered on save, slug free per
  language, translations via `translationGroup`; `Error.Fields` → `HttpValidationProblemDetails`; `/api/admin/projects`
  in `AdminProjectEndpoints`; enums `Language`/`ProjectStatus`/`DemoKey` = camelCase JSON strings; dashboard counts
  projects).
  `P6-T5` (admin UI for projects: `app/admin/(panel)/projects/{,new,[id]}` + `components/admin/projects/`; new endpoints
  `PUT /api/admin/projects/order` (the whole list of a language, else 409) and `…/{id}/featured`; `sendToApi()` in
  `src/lib/admin/api-failure.ts` maps API codes to `admin.failures.*`/`admin.fieldErrors.*`; controlled `noValidate` form,
  `suggestSlug`, case-study template, cover uploaded on its own, translation from an original (`new?lang=&from=`); UI kit:
  `FormField options` = select, `Checkbox`, Button `danger`; panel `not-found.tsx`; `e2e/admin-projects.spec.ts` with a
  stateful mock).
  `P6-T6` (cache revalidation: `CacheTags` + `IFrontendRevalidator` → `HttpFrontendRevalidator` after every project write →
  `POST /internal/revalidate` in Next (Bearer secret, known tags only, `expire: 0`); cached reads via
  `createCachedServerApi(...tags)`, 1 h expiry as the safety net; tests use `FakeFrontend`, a real server in `WebAppFactory`.
  **The next deploy needs `REVALIDATE_SECRET` in the server's `.env`**, `deploy/README.md §4`).
  `P6-T7` (public project pages: `GET /api/projects?lang=` + `/api/projects/{lang}/{slug}` (`ProjectService`; every saved
  project is public, no draft status); `/{locale}/projects` + `/{slug}` + Home's "Featured projects" from
  `components/projects/`; no cover → `SystemMap` from the tech stack; `components/content/RichText` = the only place for
  `bodyHtml`; slug of the other language → redirect to the translation; "Visit site" = the project's **public** site, never
  a panel, no address → no button; `e2e/projects.spec.ts` in the Playwright project `changes-projects`, which runs after
  the read-only tests).
  `P6-T8` (live status: `Infrastructure/Monitoring/ProjectHealthMonitor` = `BackgroundService`, 5 min, 5 s per URL, last round
  in memory in `ProjectHealthStore`; `GET /api/projects/health?lang=` (`ProjectHealthService`), read uncached by
  `src/lib/projects/live-checks.ts` (never throws) and shown by `LiveStatus` with the time of the check; our own DNS/route
  trouble = `unknown` = nothing shown; `ProjectHealth__Enabled=false` in `compose.prod.yaml` until P12-T10 opens a way out;
  off in `WebAppFactory` and in the OpenAPI build run).
  `P6-T9` **written, not published** (2026-12-25: the gym's case study in `case-studies/pasargad-plus/`: `fa.md`, `en.md`, two pictures,
  `README.md` = the form's fields, steps, permission, the source of every statement; it goes into the live panel after the next deploy;
  new in the project form: "Image in the case study" = `ImageUpload` + `insertMarkdownImage` (`src/lib/admin/markdown-image.ts`),
  to reuse in P7-T4).
  `P6-T10` (schema `demo`, migration `AddDemoSandbox`; `Application/Demos`: `DemoSandboxService` resets a shared sandbox in one
  transaction, claimed by a conditional `UPDATE` on `demo.sandboxes`, `DemoSeeder` = the starting state; `DemoResetJob` looks
  every 5 min whether the nightly reset is due and fills a new database; `POST /api/demos/{key}/reset`, cooldown 1 min → 409;
  rate limit `public-api` 120/IP/min on the group; `DemoSession` = random id in a cookie, bound as a parameter; demo tables
  only in `IDemoDbContext`, never in `IAppDbContext`; `components/demos/DemoLabel`).
  `P6-T11` (cinema demo: `CinemaService` + `/api/demos/cinema` (hall, `seats/{row}/{number}/hold`, `purchases`); row locks in a
  fixed order (`AppDbContext.DemoLocks.cs`: `FOR UPDATE` on seats, `FOR SHARE` on the sandbox), migration `AddCinemaSeatHolds`;
  `components/demos/DemoSection` in the case study of a project with a `demoKey`;
  `components/demos/cinema/`: `useCinemaHall` (optimistic, requests one after another), `SeatMap` (ARIA grid, always LTR),
  `RacePanel`; `code-excerpt.ts` must equal the C# file (Vitest); `e2e/cinema-demo.spec.ts`).
  `P6-T12` (gym demo: `GymService` + `GymFeed` + `/api/demos/gym` (the gym, `stream`, `checkins`, `checkins/{visitId}/checkout`);
  live over Server-Sent Events, polling as the fallback; the feed says only "something changed", each watcher reads the gym itself;
  guard = two partial unique indexes + `ON CONFLICT DO NOTHING`, migration `AddGymCheckOut`; every stream endpoint needs the request's
  `ct` passed on by hand and `Cache-Control: no-transform` (`GymDemoEndpoints.Watch` says why); front-end `lib/demos/watch-gym.ts`,
  `components/demos/gym/`; shared by the demos: `lib/demos/ask.ts`, `grid-focus.ts`, `CodeExcerpts`; `e2e/gym-demo.spec.ts`; the mock's
  stream answers once and ends, real streams are tested in `GymDemoTests`).
- **Done in P7:** `P7-T1` (`IMarkdownRenderer` → `RenderedMarkdown(Html, TableOfContents, ReadingMinutes)`;
  `Infrastructure/Markdown/MarkdigRenderer` singleton: Markdig 1.6 with `DisableHtml` + an explicit extension list
  (GitHub heading ids that keep Persian letters, pipe tables, emphasis extras, task lists, autolinks, footnotes, list
  extras) → HtmlSanitizer 10 allow-list (`SanitizeDom` with its own CSS-aware parser; only `text-align` styles;
  http/https/mailto) → own DOM pass (`dir`, `rel`, external images removed, checkboxes disabled, known classes only);
  `MarkdigRendererTests` = XSS payloads through both layers, checked on the parsed output).
  `P7-T2` (`Domain/Blog`: `Post` (status only through `Publish(now)`/`Unpublish()`/`Archive()`, table in `architecture.md §4.1`;
  `published_at` = first publication, kept for good; only a draft may miss excerpt or text, `IsComplete`), `GrowthStage`, `Tag`
  (same slug in both languages, no translation group); migration `AddPostsAndTags`: `posts`, `tags`, `post_tags` (no class; load
  `Tags` before `SetTags`), partial index for the public list; `Blog/PostPersistenceTests`).
  `P7-T3` (`Application/Blog/PostAdminService` + `/api/admin/posts`: saving never publishes, `PUT …/{id}/status` does; rule set
  `NotDraft` = a post that was public keeps excerpt and text; `tags: [{slug, name}]` upsert, another name renames the tag everywhere;
  list filters `lang`/`status`/`search`; `EnumParameter<T>` = strict enum in a query or route (replaces `DemoKeyParameter`);
  `db.IsCoverAllowedAsync` shared with projects; not in the search index yet: P7-T6, with the public page).
- **Done in P12:** `P12-T1` (local embedding model: `multilingual-e5-small` int8, not in git: `dotnet msbuild
  models/embedding-model.proj` fetches it with fixed revision + SHA-256 (after a clone, in CI, in the Dockerfile → `/app/models`);
  `Infrastructure/Ai/OnnxEmbeddingGenerator` = singleton `IEmbeddingGenerator`, loaded by the first call (≈ 200 MB, nothing
  while `Ai.*` is off), one text at a time; call it only through `EmbedQuestionAsync`/`EmbedPassagesAsync`
  (`Application/Common/Embeddings`, they set the prefix the model needs); `E5Tokenizer` checked against the original's ids;
  `ORT_DISABLE_TELEMETRY=1` in Dockerfile/launchSettings/CI, because ONNX Runtime reports usage to Microsoft by default;
  `--embedding-check` measures speed and memory on any machine, **still to be run on the server**).
  `P12-T2` (content index, `architecture.md §5.6`: `ContentChunk` → table `content_embeddings`, pgvector `vector(384)` + HNSW cosine;
  `Application/Search`: `IContentSource` per kind (pages, projects; the blog adds one), `ContentChunker` (≤ 500 characters),
  `ContentIndexJobs` queue → `ContentIndexWorker` (one at a time, checks everything at start, fingerprint = nothing computed twice, only
  while `Ai.SemanticSearch` or `Ai.Chat` is on), `IContentVectorSearch` for P12-T8; pages' text = `Content/site-text.{fa,en}.json`,
  written by the front-end: **`pnpm gen:content` after changing MDX, page messages or the résumé** (its test fails otherwise);
  `GET /api/admin/content-index` + `POST …/rebuild`, `ContentIndexCard` on the dashboard; `RetrievalQualityTests` = 35 real questions per
  language on the real model; DB image `pgvector/pgvector:1.0.0-pg17-trixie` with a **new volume `pgdata-trixie`**: the next deploy
  starts empty and needs `backup.sh` before and `restore.sh` after, `deploy/README.md §7`; dev: README).
  `P12-T8` (public assistant API, `architecture.md §5.7`: `POST /api/assistant/messages` streams Server-Sent Events `passages` → `text`… →
  `done`|`failed`; `Application/Assistant/AssistantService`: flag → question ≤ 300 → embed → 8 passages → reserve tokens in
  `assistant_usage` → `IChatClient` → settle; the model writes `NO_ANSWER` when the passages don't say; no hybrid search
  (measured: no gain); options `Ai:Assistant` (limits) + `Ai:Chat` (provider, all or none; needed at start while `Ai.Chat` is on);
  rate limit `assistant` 15/IP/hour; nothing of question or answer stored or logged; tests: `FakeChatClient` in
  `WebAppFactory`, `ChatProviderTests` against a local server; **no real model has answered yet**, P12-T10).
  `P12-T9` (assistant UI, `architecture.md §8`: `/{locale}/assistant` + in Home's AI card (`AssistantDisclosure`, loaded on the
  first click), both only while `features.assistant` of `/api/site` = `Ai.Chat` is on; `lib/api/event-stream.ts` (SSE from a POST),
  `lib/assistant/{ask,answer,citations}.ts`, `components/assistant/`; one question at a time, "Stop" aborts through to the model;
  every SSE endpoint calls `response.ForbidTransform()` (`EventStreams`); example questions = `isExample` in `questions.json`, change
  them in both places; `e2e/assistant.spec.ts`: a word in the question picks the mock's answer; not heard with NVDA yet, P13-T4).
- **Done in P13 (pulled forward):** `P13-T3` (`.github/dependabot.yml` weekly grouped updates for NuGet/npm/Actions/
  Docker, majors + held-back TS/ESLint ignored; CI fails on vulnerable NuGet packages (transitive too) and on
  high/critical `pnpm audit --prod`).
- **GitHub:** `main` pushed on 2026-10-23 (fast-forward to the stacked branches); CI green there for the first time.
  Last push 2026-12-24 (`d51da0d`). **Not pushed yet:** everything since (P6-T5…T12, P7-T2, P7-T3, P3-T15, P3-T17, P4-T9, P12-T1,
  P12-T2, P12-T8, P12-T9). Everything up to P12-T8 is together at `4636fe3` (`feat/P6-T12-gym-demo`, `feat/P6-T7-public-projects`);
  P12-T9 is on `feat/P12-T9-assistant-ui`, then `feat/P6-T9-gym-case-study`, then P7-T2 on
  `feat/P7-T2-post-domain`, then P7-T3 on `feat/P7-T3-post-admin-service` (main folder). The next task branches off from the newest (or from `main`
  once it is pushed).
- **No deploy for now** (Shahram, 2026-12-25): nothing goes to the server until a good part of the site is finished.
- **Server rules:** the server is Yalfan's and live with real data — nothing named `yalfan` is touched, no global Docker
  clean-up, every server command explained and approved first. **Before anything goes to the server** (deploy, images,
  `.env`, crontab, restart, clean-up) **ask Yalfan and wait for the answer**: an open Yalfan session (`ListAgents` +
  `SendMessage`); if none is open or answers, the read-only checks in `deploy/SHARED-SERVER.md` ("ask Yalfan") + ask
  Shahram. It never replaces Shahram's own yes. Another Claude session may work in this checkout too: look before
  switching branches, and if one is working on this repo, use your own `git worktree` (e2e ports 3100/3101 are shared).
- **Next task:** Shahram: decide when search engines may list the site (`SITE_NOINDEX=false`), copy backups to the PC, restore
  drill on the server (`deploy/SHARED-SERVER.md §3`, steps 7–9); read and correct `case-studies/pasargad-plus/`; after the next deploy, enter the gym (from that folder), Yalfan and
  the cinema (demo "Cinema") in the admin panel (fa + en). Claude: the public assistant, `P12-T10` (first part: choosing the
  model on Shahram's PC, needs his AvalAI key, which he doesn't have yet), `T11` (ADR-030); without the key: the blog, `P7-T4`. Two branches that both add a migration: the one merged second removes and regenerates its own. Shahram may still
  retune the keyboard by ear/eye (P3-T12 hues in `globals.css`, P3-T13 switch values in `keyboard-sound.ts`).
- **Accent color:** electric blue (`#4DB5FF` dark / `#0A63C9` light), picked by Claude at Shahram's request; easy to change (`architecture.md §8.1`).
- **Waiting on Shahram:** the word on the badge of a `live` project: «آنلاین»/"Live" contradicts "Not responding" (P6-T8) beside it,
  proposed «در حال استفاده»/"In use"; the status of the cinema project on the site (archived can't be featured on Home); before the first real image upload, decide whether uploads are re-encoded (strips EXIF/GPS;
  needs an image library — a new dependency); until then he strips EXIF himself (agreed 2026-11-05); whether the gym's case study links to its source code; optional display face (P2-T8 left it out);
  a photo for About (Shahram sends one later); a check of his two earlier AI
  projects in `resume.*.json` (client name withheld at the client's wish; which one was August and which October 2026, and
  their stack = his usual one, are Claude's reading of his words); whether AI gets its own row and color on the keyboard (P3-T16); the drafted `alsoUsed` descriptions in `resume.*.json`.
- **Code today:** an API-only ASP.NET Core app (`/health`, `/health/ready`, `GET /api/site`, `GET /api/resume?lang=`, `GET /api/projects` (+ `/health`), `POST /api/demos/{key}/reset`, `/api/demos/cinema`, `/api/demos/gym`, `POST /api/assistant/messages` (404 while `Ai.Chat` is off, like the page `/{locale}/assistant`); unknown paths → 404
  ProblemDetails; CSP `default-src 'none'`). Every build rewrites `openapi/v1.json` — commit it with contract changes.
  `frontend/` serves `/fa` and `/en` (header/footer shell + the Bento home from `/api/site` and `/api/resume`; pages not
  built yet are not linked, P4-T8); fonts in `src/fonts/`. Contract change = `dotnet build` (→ `openapi/v1.json`) + `pnpm gen:api`, both committed.
  P1's ideas that carry over: `architecture.md §8.4`.
- **Dev DB** is published on host port **5433** (Shahram has another project's PostgreSQL on 5432). For `dotnet watch`
  on the host, the connection string lives in **user-secrets** (`ConnectionStrings:Default`); in Docker, compose builds it from `.env`.
- **Tooling note:** locally (VS Code extension) Claude can use `dotnet`, `node` and reach nuget.org/npm; in
  cloud sandboxes it may not — then Shahram runs those commands. pnpm isn't on PATH until Shahram runs `corepack enable`
  (needs an admin shell on Windows); until then use `corepack pnpm <cmd>` from `frontend/`.
- **Front-end versions held back on purpose:** TypeScript 6.0 (typescript-eslint supports `<6.1`, not TS 7) and
  ESLint 9 (eslint-plugin-react/import/jsx-a11y don't support ESLint 10 yet). Revisit when their peer ranges allow.
  Next 16 ships its own docs in `frontend/node_modules/next/dist/docs/` — check them for exact-version APIs.
- **Tests** run on Microsoft.Testing.Platform (`global.json` → `test.runner`); `dotnet test` from the repo root
  (Docker must be running: integration tests start PostgreSQL via Testcontainers). Front-end: `pnpm test`, `pnpm e2e` (from P2-T3).
- Keep this section updated: after finishing a task, set "Next task" to the next unchecked item.

## 3. Communication with Shahram

- **Every reply is written in Persian, and Claude is the tutor** (Shahram's rule since 2026-10-24; it replaces the
  2026-10-21 "English briefing for another AI tutor" rule — no more opening/closing lines to a tutor AI). Each reply:
  (1) is in Persian, laid out for right-to-left reading (short paragraphs and lists; code, paths and commands in
  code spans/blocks so they stay LTR); (2) keeps English technical terms in English (e.g. `CSRF`, `middleware`,
  `rate limit`), with a Persian gloss in parentheses the first time a term needs one; (3) states what was done,
  what was decided and why (facts, file paths, commands, results), then **explains it educationally** — the
  reasoning behind each decision, not just the outcome; (4) puts questions Shahram must answer in the same reply.
- **Right-to-left layout that survives the renderer** (Shahram's rule since 2026-10-25). The chat view sets each
  line's direction from its *first strong letter*: a line that starts with an English word, a code span or a bold
  English term is laid out left-to-right and its Persian words jumble (a Persian digit like `۳.` doesn't count, it is
  neutral). So: (1) **every heading, paragraph, list item and table cell starts with a Persian word**; English terms
  and code only after it (`- لایهٔ اول، **click**: …`, never `- **click**: …`; `### ۳. اجرای موازی layout و page`
  never `### ۳. layout و page …`); (2) a term to explain gets a Persian heading line of its own, the explanation in
  the lines below it — not "term: explanation" on one line; (3) section titles in Persian, the English name in
  parentheses after it (`### بک‌اند (Backend)`); (4) code, commands and paths go in code blocks on their own lines,
  never at the start of a sentence; (5) tables: the first column starts with a Persian word too.
- **Split by area** (Shahram's rule since 2026-10-23): his expertise is back-end and DevOps, and he wants to go deeper
  there; front-end is new to him. So "What we did & why" (§11 step 7) has up to three separate headed sections, each
  only when the work touched it: **Backend** (.NET, API, EF Core/PostgreSQL, security, tests) and **DevOps** (Docker,
  compose, Caddy, CI/CD, server, networking, backups) — in-depth refreshers: internals, the exact mechanism/setting,
  trade-offs, failure modes, production practice — and **Frontend** (Next.js/React/CSS) — from the basics, each idea
  compared to its .NET/back-end equivalent (e.g. `proxy.ts` ≈ ASP.NET middleware).
- **Everything in the repo is English**: code, identifiers, comments, commit messages, docs.
- **Site content (UI text) is Persian and English**, stored in `frontend/messages/{fa,en}.json` or localized MDX —
  never hard-coded. Claude drafts English text; Shahram edits it.
- Shahram is learning (React/TypeScript especially): always explain *why*. Prefer one clear reason over a list of five.
  For back-end/DevOps work, name the precise mechanism (the flag, the header, the config key, the failure it prevents).
- Ask before decisions that are hard to reverse (data model, URLs, public behaviour, new dependencies).
- **Design direction is Shahram's call.** Offer ideas and a recommendation; don't change the look without his choice.

## 4. Document map

| File | Use it for |
|---|---|
| `architecture.md` | System overview, both apps' structure, data model, request flows, routing, ADR decision log |
| `rules.md` | Mandatory coding conventions and checklists (C#, API, TypeScript/React) |
| `roadmap.md` | Positioning, phases and their order/rationale |
| `TASKS.md` | Small executable tasks with acceptance criteria (IDs like `P7-T3`) |
| `learning.md` | Plain-language explanations of concepts & decisions (for Shahram) |
| `README.md` | How to run/build/deploy |

## 5. Scope — what the site contains

| # | Feature | Notes | Phase |
|---|---|---|---|
| 1 | Home | **Bento grid** with cursor spotlight, **3D keyboard hero**, two paths (hiring / project), featured projects, demo card, latest posts; status line later | P3 (+ wiring P6/P7/P11) |
| 2 | About | "From circuits to cloud" story (EE → software), localized MDX | P3 |
| 3 | Projects / portfolio | DB + admin CRUD; case studies; live status; **gym system is the flagship (client permission given)** | P6 |
| 4 | Live demos | Cinema seat picking with a real simultaneous-purchase race; gym check-in + lockers; sandbox data (ADR-027) | P6 |
| 5 | Blog | Markdown written in the **admin panel**; tags, paging, growth stages, translations | P7 |
| 6 | Comments | Name + email + text; **Pending until Shahram approves**; honeypot + timing token + rate limit | P8 |
| 7 | Contact form | Name, email, message, **request type** → DB + admin inbox; email notify behind flag | P9 |
| 8 | Resume page + PDF | Rendered from **structured résumé JSON** (ADR-013); PDF uploaded from admin | P3 + P9 |
| 9 | Contact links | Email, GitHub, Telegram only (**no LinkedIn, no phone** for now) | P2 |
| 10 | Newsletter | Model + signup UI; **sending disabled** behind `Newsletter.Sending` | P14 |
| – | Services page | Freelance services, CTA to contact | P3 |
| – | Engineering decisions page | ADR cards: challenge → decision → why | P3 |
| – | Admin panel | Next.js UI; ASP.NET Identity in the API; single admin, no registration | P5 |
| – | Machine-readable résumé | `/api/resume.json`, `curl` card, `llms.txt` | P10 |
| – | Under the hood | **X-Ray mode**, scrollytelling request journey, honest live metrics, Umami | P11 |
| – | AI assistant | Public, answers from the site's own content with sources and shows how (RAG, ADR-030) | P12-T1, T2, T8…T11, **before launch** |
| – | AI layer (rest) | Local-model semantic search, related posts, Ctrl+K, MCP server, admin-only assistant | P12 |
| – | International move | Foreign server, `.com`, English-first, GeoIP | P15 |

**Out of scope for now:** public user accounts, LinkedIn/phone, payments, newsletter sending.

## 6. Stack (short)

**Front-end:** Next.js 16 (App Router) · React 19 · TypeScript (strict) · pnpm · Tailwind v4 · next-intl · Motion ·
React Three Fiber · openapi-typescript + openapi-fetch · Vitest + Testing Library · Playwright (+ axe).
**Back-end:** ASP.NET Core 10 (LTS) Minimal APIs · OpenAPI · light Clean Architecture (Domain / Application /
Infrastructure / Api) · PostgreSQL 17 + EF Core 10 (snake_case) · ASP.NET Identity (cookie, single admin) ·
Markdig + HtmlSanitizer · ONNX Runtime + Microsoft.Extensions.AI (local embeddings; the assistant's outside model) + pgvector · FluentValidation ·
Microsoft.FeatureManagement · Serilog · xUnit v3 + Shouldly + NSubstitute + Testcontainers.
**Ops:** Docker Compose (frontend, api, db; Caddy in dev, the `personalsite` gateway in prod) · Umami · GitHub Actions → GHCR (two images).
Planned for P12 (approve per task): MCP C# SDK.

## 7. Architecture decisions (summary — full ADRs in `architecture.md §11`)

| ADR | Decision | One-line reason |
|---|---|---|
| 001 | ~~Razor Pages~~ → superseded by 021 | — |
| 002 | Light Clean Architecture, 4 .NET projects | Compiler-enforced layering, no CQRS ceremony |
| 003 | No MediatR / AutoMapper / FluentAssertions | Commercial licences + hidden indirection |
| 004 | `IAppDbContext` instead of repositories | DbContext already is repo + unit of work |
| 005 | Markdown in DB, rendered HTML cached | Admin-editable, fast reads, one render path |
| 006 | Locale-prefixed URLs (`/fa/...`, `/en/...`) | Unambiguous, SEO-friendly (hreflang) |
| 007 | Self-host every runtime asset | Works under filtering, strict CSP, privacy |
| 008 | ~~Tailwind standalone CLI~~ → superseded by 021 | — |
| 009 | One PostgreSQL, separate DB for Umami, `demo` schema for demos | One thing to back up |
| 010 | Moderated comments, no third-party service / CAPTCHA | reCAPTCHA unreliable in Iran; privacy |
| 011 | Newsletter behind feature flags | Ship model/UI now, send later without migration |
| 012 | About/Services prose in localized MDX | Rarely changes; no admin UI needed |
| 013 | Structured résumé JSON per culture, many renderings | Page, JSON, `curl`, `llms.txt`, keyboard, MCP never disagree |
| 014 | AI optional and local-first, behind `Ai.*` flags | Works on our own server; shows engineered AI |
| 015 | Admin-only AI assistant via AvalAI (exception to §9) | No public abuse surface; provider swap = config |
| 016 | Bilingual from the first page | European employers; cheaper than translating later |
| 017 | One public name: Mahdi Azghandi (Shahram = alternateName) | Matches legal documents |
| 018 | Honest public telemetry (also X-Ray, scrollytelling) | No faked numbers, no generic stack |
| 019 | Two audience paths, no persona toggle | Nothing hidden, one version of each page |
| 020 | ~~CSP by hash~~ → superseded by 025 | — |
| 021 | **Next.js front-end + ASP.NET Core API, one origin** | Real full-stack shape; cookie auth without CORS |
| 022 | **Positioning: full-stack (.NET + React/TS)** | Sell both halves; showpieces reveal the back-end |
| 023 | **Now Iran (`.ir`, fa-first) → later abroad (`.com`, en-first)** | Move = config + runbook |
| 024 | **Design: dark Bento grid, single accent, strong type** | Botanical retired; accent = electric blue |
| 025 | **CSP nonce per request; data cached, HTML dynamic** | Next.js inline scripts vary per page |
| 026 | **Typed API contract from OpenAPI** | Contract drift breaks the build, not production |
| 027 | **Live demos on real endpoints with sandbox data** | Show the back-end working, not a video |
| 028 | ~~Shared edge proxy beside the gym system~~ → superseded by 029 | — |
| 029 | **On Yalfan's server, behind its proxy, through one gateway of our own** | One owner of 80/443; our routes change without a Yalfan release |
| 030 | **Public assistant (RAG): we search, an external model writes** | AI visible and working; the server can't run a capable model |

**Layering:** `frontend ─HTTP→ Api → Application → Domain`; `Infrastructure → Application`. Endpoints are thin and
call Application services only — never `AppDbContext`. The front-end uses only the generated API client.

**Repo:** `src/PersonalSite.{Domain,Application,Infrastructure,Api}`, `tests/PersonalSite.{UnitTests,IntegrationTests}`,
`frontend/` (Next.js), `openapi/v1.json` (generated contract).

## 8. Coding rules (essentials — full list in `rules.md`)

**C#:** `TreatWarningsAsErrors`, nullable on, file-scoped namespaces, `sealed` by default, `record` DTOs · async all
the way with `CancellationToken ct` last · entities with private setters and state-changing methods, enums as
strings, IDs `Guid.CreateVersion7()` · expected failures → `Result<T>`, errors as ProblemDetails · reads
`AsNoTracking()` + `Select`, every list paged · EF config via `IEntityTypeConfiguration<T>`, one migration per task ·
`TimeProvider`, UTC in DB · no magic strings (flags, policies, cache tags, routes in constants).
**TypeScript/React:** `strict`, no `any` · Server Components by default, `"use client"` only on leaves · data only via
the generated client · text only via next-intl (both `fa.json` and `en.json`) · dates/numbers via `src/lib/format/` ·
**RTL-safe CSS** (logical utilities only), colors only via tokens · reduced motion respected · heavy parts lazy-loaded
behind a same-size placeholder · no `dangerouslySetInnerHTML` except sanitized `bodyHtml`.
**Tests:** `Method_State_ExpectedResult` (.NET); integration tests on real PostgreSQL (Testcontainers), never EF
InMemory; Vitest + Playwright for the front-end.
**Git:** branch `feat/P7-T3-short-name`; Conventional Commits.

## 9. Non-negotiables

- **No external runtime dependencies**: no CDNs, Google Fonts, reCAPTCHA, hosted comment/email/analytics/AI APIs, or
  Iran-specific services at runtime (build-time npm/NuGet packages are fine). Only exceptions: the admin-only AI
  assistant (ADR-015) and the public assistant's answers (ADR-030: flag, budget, notice to the visitor). Every other
  public feature works without them.
- **Honest telemetry & demos**: never show a number the site doesn't measure or a stack it doesn't run; never expose
  CPU/RAM, container names or package versions publicly (ADR-018). Demos run on real endpoints with sandbox data (ADR-027).
- **Dark theme is the default**; everything must look right in both themes.
- Public forms: honeypot + signed timing token + rate limit. Comments are `Pending` until approved.
- Don't enable anything behind a feature flag unless Shahram asks.
- Secrets never in git. New config → `.env.example` + an Options class with `ValidateOnStart` (API) or `src/lib/env.ts` (front-end).
- Every admin endpoint requires the `Admin` policy; the admin UI is never the security gate.

## 10. Names to reuse (don't invent variants)

| Kind | Names |
|---|---|
| Feature flags | `Newsletter.Signup` (on), `Newsletter.Sending` (off), `Notifications.Email` (off), `Comments.Enabled` (on), `Analytics.Umami` (on in prod), `Ai.SemanticSearch`, `Ai.Mcp` (on once built), `Ai.AdminAssistant` (off), `Ai.Chat` (off until P12-T10) |
| Auth policy | `Admin` |
| Rate-limit policies | `public-forms`, `login`, `public-api` (JSON/MCP/search/curl/demos), `assistant` (P12-T8) |
| Cache tags | `blog`, `post:{id}`, `projects`, `project:{id}` |
| Locales | `fa` (default now), `en` |
| Compose services | `frontend`, `api`, `db`, `caddy` (dev only), `personalsite` (prod only: the gateway; Yalfan's proxy knows it by this name) (+ `umami` in P11) |
| Public name | `Mahdi Azghandi` (fa: `مهدی ازقندی`); alternate `Shahram Azghandi` (JSON-LD only + one About line) |
| Volumes | `pgdata-trixie` (until P12-T2: `pgdata`), `uploads`, `dpkeys`, `caddy_data` (dev Caddy) |
| Domains | now `mahdiazghandi.ir` (canonical), `shahramazghandi.ir` (301 → canonical); later a `.com` (ADR-023) |

## 11. How to execute a task

When Shahram says **"Do task Px-Ty"** (or «تسک Px-Ty رو انجام بده»):

1. Read the task in `TASKS.md`, then the relevant sections of `architecture.md` and `rules.md`.
2. If the task is ambiguous or conflicts with the docs, **ask before coding**. Don't silently expand scope.
3. Check dependencies (e.g. `P6-T4` needs `P7-T1`). If a prerequisite is missing, say so.
4. Implement the smallest change that satisfies **Done when**.
5. Add/adjust tests. Run `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes`; for front-end changes
   also `pnpm lint`, `pnpm typecheck`, `pnpm test`, `pnpm build` in `frontend/`.
6. Update docs: tick the task in `TASKS.md` (`[x]`), update §2 *Current status* here, and `architecture.md` if structure/model/decisions changed.
7. **Teach:** end your reply with a *"What we did & why"* section (in Persian), split into **Backend** / **DevOps** /
   **Frontend** subsections (only those the task touched; Backend/DevOps in depth, Frontend from the basics; see §3).
   If a concept is new and important, add a short entry to `learning.md` (in English, with a tiny example).
8. Suggest a Conventional Commit message. Commit only if asked.

### Definition of Done
Build green · tests green · lint/format clean · works in dark **and** light · works in `fa` (RTL) **and** `en` (LTR)
at 360px and 1440px · no new hard-coded UI strings (every key in both message files) · OpenAPI + TS types regenerated
if the contract changed · docs updated · task ticked.

## 12. Environment facts

- Shahram develops on **Windows** (repo at `C:\Users\shahram\source\repos\my-website`). Give PowerShell commands first,
  bash when relevant (server is Linux).
- Production (for now): an **Iranian VPS** (Linux, Docker) that belongs to Yalfan (ADR-029). The international internet can
  be slow, blocked or down there → both images are built in GitHub Actions and sent over SSH (`docker save | docker
  load`). Never assume the server can download anything.
- **Domains (purchased, `.ir`):** **`mahdiazghandi.ir` is canonical.** `shahramazghandi.ir` and all `www.` variants
  301-redirect to it. Domain names live only in config (`Site__BaseUrl`, `SITE_URL`, `.env`) — never in code.
  Details: `architecture.md §9.1`.
- **Later (ADR-023):** when foreign clients are the target, move to a foreign server with a `.com` domain,
  English-first. All state in volumes + env config, nothing host-specific in code. Speed of the Iranian network is
  not a design constraint for this site.

## 13. Design direction (ADR-024)

**Dark Bento grid**: near-black background, hairline-bordered cards, a soft **cursor spotlight** on the cards,
**one accent color** (electric blue, §8.1), large confident Persian/English typography (Vazirmatn + JetBrains Mono,
optional display face). Signature features (`architecture.md §8.2`): Bento + spotlight, **3D mechanical keyboard
hero** (keys = tech stack → projects), **live demos**, **X-Ray mode** (UI peels back to real code + this request's
queries/timings), **fluid fa ↔ en** switch (View Transitions), **scrollytelling request journey** with the real
stack. Motion is calm and always respects `prefers-reduced-motion`; every showpiece has an accessible equivalent.
Accessibility: WCAG AA contrast, keyboard navigable, visible focus. The botanical direction of P1 is retired.

## 14. Useful commands

```powershell
dotnet msbuild models/embedding-model.proj    # once per clone/worktree: the embedding model (tests need it)
docker compose up -d db                       # start PostgreSQL only
dotnet watch --project src/PersonalSite.Api   # API with hot reload (http://localhost:5080)
dotnet ef migrations add <Name> -p src/PersonalSite.Infrastructure -s src/PersonalSite.Api
dotnet test
docker compose up --build                     # full stack in containers

# front-end (from P2-T3), in frontend/
pnpm install
pnpm dev                                      # http://localhost:3000 (proxies /api to the API in dev)
pnpm lint; pnpm typecheck; pnpm test; pnpm build
pnpm gen:content                              # after changing MDX, page messages or the résumé (search index, P12-T2)
pnpm gen:api                                  # regenerate TS types from openapi/v1.json (from P2-T4)
```

## 15. When unsure

Prefer the simpler option that keeps the i18n and server-migration goals intact, explain the trade-off in 2–3
sentences, and ask Shahram if the choice is hard to reverse.
