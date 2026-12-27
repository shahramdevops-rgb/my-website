# Tasks

> Each task is small, independent and ends in a working, committed state.
> To run one, tell Claude: **"Do task P1-T3"**. Claude reads `CLAUDE.md` → the task → relevant sections of `architecture.md`/`rules.md`, implements it, and ticks the box.
> Format: **Scope** (what to build) · **Done when** (acceptance criteria) · **Learn** (concept to note in `learning.md`, if new).
> Status: `[ ]` todo · `[~]` in progress · `[x]` done · `[-]` cancelled

---

## Phase 0 — Foundation & tooling

- [x] **P0-T1 Repository hygiene**
  Scope: `git init`, `.gitignore` (VisualStudio + `wwwroot/css/app.css` + `.env`), `.editorconfig`, `.dockerignore`, `global.json` (.NET 10 SDK, `rollForward: latestFeature`), `Directory.Build.props` (Nullable, ImplicitUsings, TreatWarningsAsErrors, AnalysisLevel latest), `Directory.Packages.props` (CPM enabled, empty).
  Done when: files exist; first commit made.
  Learn: Central Package Management, `global.json`.

- [x] **P0-T2 Solution & projects**
  Scope: `PersonalSite.slnx`; `src/` Domain, Application, Infrastructure (classlib), Web (Razor Pages, `--no-https` template then clean up); `tests/` UnitTests, IntegrationTests (xUnit v3). Project references per architecture §3.1. Remove template boilerplate.
  Done when: `dotnet build` and `dotnet test` pass; reference graph matches the dependency rule.
  Learn: dependency rule / Clean Architecture.

- [x] **P0-T3 Web host basics**
  Scope: `Program.cs` structure (`AddApplication`, `AddInfrastructure`, `AddWeb` extension methods), Serilog (console; JSON in Production), `/health` endpoint, `LowercaseUrls`, ProblemDetails, exception handler page, strongly-typed options pattern example with `ValidateOnStart`.
  Done when: `dotnet run` → `/health` returns `Healthy`; logs are structured.
  Learn: middleware pipeline order, Options pattern.

- [x] **P0-T4 Docker for development**
  Scope: multi-stage `Dockerfile` (sdk → `aspnet:10.0-noble-chiseled-extra`, non-root, port 8080), `compose.yaml` (web, db `postgres:17-alpine` with healthcheck & `pgdata` volume), `compose.override.yaml` (dev ports, env), `.env.example`.
  Done when: `docker compose up --build` serves `/health`; DB healthy; data survives `docker compose down`/`up`.
  Learn: images vs containers, volumes, multi-stage builds, why ICU matters.

- [x] **P0-T5 EF Core & PostgreSQL**
  Scope: packages (Npgsql EF provider, NamingConventions, Design), `AppDbContext` implementing `IAppDbContext`, `AuditInterceptor`, snake_case, connection string from config, `InitialCreate` migration, auto-migrate **only in Development**, `/health/ready` with DB check.
  Done when: tables created in the container DB; readiness check reports DB status.
  Learn: DbContext lifetime, migrations, why auto-migrate is dev-only.

- [x] **P0-T6 Test infrastructure**
  Scope: Shouldly, NSubstitute; `PostgresFixture` using Testcontainers; `WebAppFactory : WebApplicationFactory<Program>` wired to the container DB; one smoke test (`GET /health` → 200). Remove the temporary `--ignore-exit-code 8` from `PersonalSite.IntegrationTests.csproj`.
  Done when: `dotnet test` spins up Postgres and passes (Docker required).
  Learn: unit vs integration tests, why not EF InMemory.

- [x] **P0-T7 CI pipeline**
  Scope: `.github/workflows/ci.yml` — restore, build, `dotnet format --verify-no-changes`, test (on push & PR).
  Done when: CI green on GitHub.

## Phase 1 — Razor front-end (retired)

> Done in Razor Pages, then retired by ADR-021 (2026-10-18): the front-end is now Next.js (Phase 2). P2-T1 removes
> this code; what carries over is in `architecture.md §8.4`. Kept here as history.

- [x] **P1-T1 Tailwind v4 pipeline + design tokens**
  Scope: download Tailwind standalone CLI (script `tools/get-tailwind.ps1` + `.sh`, version pinned), `Styles/app.css` with `@theme` tokens from architecture §8.1, `data-theme` dark/light variants, MSBuild target to compile on build, watch script for dev; Docker build stage runs the CLI with `--minify`.
  Done when: utilities like `bg-surface text-primary` work; both themes' contrast pairs verified ≥ 4.5:1 (list results in PR).
  Learn: utility-first CSS, CSS variables, Tailwind v4 `@theme`.

- [x] **P1-T2 Fonts & base typography**
  Scope: self-host Vazirmatn (variable woff2) and JetBrains Mono in `wwwroot/fonts`, `@font-face` with `font-display: swap`, preload main font, base type scale, Persian-friendly line-height, `code`/`pre` always `dir="ltr"`.
  Done when: no network requests leave the site's origin for fonts.

- [x] **P1-T3 Culture routing & localization plumbing**
  Scope: `SupportedCultures` option (`["fa"]`), `CultureRouteConstraint`, page route convention adding `{culture}` prefix to public pages, `RequestLocalization` with route provider, `ILanguageResolver` (cookie → Accept-Language → default) and `/` redirect, `SharedResource` + `SharedResource.fa.resx`, `AddViewLocalization`, `<html lang dir>` from current culture.
  Done when: `/` → 302 `/fa`; `/en/...` → 404 for now; integration tests cover both.
  Learn: request culture providers, resx, why every language gets a prefix.

- [x] **P1-T4 Persian formatting helpers**
  Scope: `<persian-date>` tag helper / `DateDisplay` (UTC → Tehran time → culture calendar, relative "۳ روز پیش" option), number formatting via culture, reading-time formatting helper.
  Done when: unit tests show a known UTC date renders as the correct Persian date in `fa` culture.
  Learn: calendars in .NET, time zones, ICU.

- [x] **P1-T5 Base layout, header, footer**
  Scope: `_Layout` (skip-link, landmarks, `@RenderSection("Head")`), `_Header` (logo/name, nav: خانه، درباره من، نمونه‌کارها، بلاگ، خدمات، رزومه، تماس; mobile menu with Alpine), `_Footer` (Email, GitHub, Telegram icons + links from config `SiteOptions.Social`, copyright with Persian year).
  Done when: layout works 360px → 1440px, keyboard navigable, all strings from resx.

> P1-T7 was done before P1-T6: the theme toggle needs Alpine.

- [x] **P1-T6 Theme toggle (dark default)** — requires P1-T7
  Scope: inline head script sets `data-theme` before paint (localStorage → default **dark**), allowed by its CSP hash (ADR-020), Alpine store `theme` + `_ThemeToggle` button (sun/moon-leaf icon, `aria-pressed`), smooth color transition (motion-safe).
  Done when: no flash of wrong theme on reload; preference persists; works with JS disabled (stays dark); runs under the CSP (no `unsafe-inline`).
  Learn: FOUC, why the script must be inline & tiny.

- [x] **P1-T7 Alpine.js (CSP build) setup**
  Scope: vendor `@alpinejs/csp` into `wwwroot/lib/alpine-3.x.y/`, `wwwroot/js/app.js` bootstraps components from `wwwroot/js/components/`, `defer` loading (ES module). Baseline CSP header (`SecurityHeadersMiddleware`; hardened in P12-T1).
  Done when: mobile menu runs under a CSP without `unsafe-eval` (theme toggle: P1-T6).

- [x] **P1-T8 Botanical motif library**
  Scope: Razor partials in `Shared/Motifs/`: `_LeafDivider`, `_VineCorner`, `_Sprig`, `_BloomCluster`, `_HeroBotanical` (larger line-art composition). `currentColor`-based, `aria-hidden`, subtle motion-safe sway animation for hero leaves. Original art only (hand-authored SVG paths).
  Done when: motifs recolor with theme; zero layout shift.

- [-] **P1-T9 UI component partials + style guide page** — cancelled, replaced by P2-T10.
- [-] **P1-T10 Error pages** — cancelled, replaced by P2-T9.
- [-] **P1-T11 English culture & language switcher** — cancelled, replaced by P2-T6 and P2-T9.

## Phase 2 — Full-stack foundation

> ADR-021: a Next.js front-end (`frontend/`) and an ASP.NET Core API (`src/PersonalSite.Api`) behind one origin.
> Front-end tasks: verify the current stable versions at the start of the task and pin them exactly.
> From here on every public page ships in **`fa` and `en`** (strings in both `messages/*.json`).

- [x] **P2-T1 API project: rename and retire the Razor UI**
  Scope: rename `PersonalSite.Web` → `PersonalSite.Api` (folder, csproj, namespaces, `.slnx`, Dockerfile, compose service `web` → `api`, CI, test references; keep the user-secrets id). Remove the P1 front-end: `Pages/`, `Styles/`, `wwwroot/` (move `wwwroot/fonts/*` with their licences to `frontend/src/fonts/`), `Localization/` (culture routing, `LanguageResolver`), `Resources/` + `SharedResource`, `Formatting/`, tag helpers, `InlineScripts`, Alpine, the Tailwind MSBuild target and `tools/*tailwind*`, the language-redirect endpoint. Delete the tests that cover removed code; keep the Persian date test vectors in a note for P2-T6 and the contrast test for P2-T8. `SecurityHeadersMiddleware` becomes the API variant (`default-src 'none'; frame-ancestors 'none'`). `.env.example` and README updated.
  Done when: build, tests and format are green; `/health` and `/health/ready` work; no `.cshtml`, `wwwroot` or Tailwind reference is left in `src/` (grep in PR).
  Learn: what an API-only ASP.NET Core app needs (and doesn't).

- [x] **P2-T2 OpenAPI document + `GET /api/site`**
  Scope: `Microsoft.AspNetCore.OpenApi`; build-time generation (`Microsoft.Extensions.ApiDescription.Server`) to `openapi/v1.json` (committed); all endpoints under `MapGroup("/api")` in per-feature `Endpoints/*` classes; ProblemDetails responses documented; first endpoint `GET /api/site` (`SiteInfoService`: site name per language, social links from `Site:Social`, public feature flags). Integration test: the endpoint returns the configured values; CI step fails when the committed document differs from the generated one.
  Done when: `openapi/v1.json` describes `/api/site`; CI catches a stale document.
  Learn: OpenAPI, code-first contracts.

- [x] **P2-T3 Next.js app scaffold**
  Scope: `frontend/` — Next.js 16 App Router, React 19, TypeScript (`strict`, `noUncheckedIndexedAccess`), `src/` dir, pnpm 10 (`packageManager` field, Corepack), Node 24 LTS (`.nvmrc`, `engines`), `output: 'standalone'`; ESLint (Next config) + Prettier; Vitest + Testing Library (one component test); Playwright (one smoke test); scripts `dev`, `build`, `start`, `lint`, `typecheck`, `test`, `e2e`, `format`; `.gitignore`/`.dockerignore`. CI: a `frontend` job (frozen-lockfile install → lint → typecheck → test → build) next to the .NET job.
  Done when: `pnpm dev` serves a page; both CI jobs green.
  Learn: App Router basics; server vs client components.

- [x] **P2-T4 Typed API client**
  Scope: `openapi-typescript` → `src/lib/api/schema.d.ts` (`pnpm gen:api` from `../openapi/v1.json`), `openapi-fetch` client factory (server: `API_INTERNAL_URL`; browser: same-origin `/api`), forwarding of the incoming cookie for server calls (helper, used from P5), env validation in `src/lib/env.ts` (fails startup on missing values); the placeholder home page shows the site name from `/api/site`. CI fails when generated types are stale.
  Done when: renaming a field of the `/api/site` DTO breaks `pnpm typecheck` (shown in the PR).
  Learn: one contract, two languages.

- [x] **P2-T5 One origin: Docker + Caddy for development**
  Scope: `frontend/Dockerfile` (multi-stage, standalone output, non-root, healthcheck); compose services `frontend`, `api`, `db`, `caddy` (dev Caddyfile routing per architecture §1/§6: `/api/*`, `/media/*`, `/health*`, `/llms.txt`, `/mcp` → api, `/internal/*` → 404, rest → frontend); dev ports: Caddy `127.0.0.1:8080`, db `127.0.0.1:5433`. Host workflow: Next `rewrites` send `/api/*` to `http://localhost:5080` in development only. README "Getting started" rewritten for both workflows.
  Done when: `docker compose up --build` → `http://localhost:8080/` is Next.js and `http://localhost:8080/api/site` is the API; host workflow works on `:3000`.
  Learn: reverse proxy routing, why one origin removes CORS.

- [x] **P2-T6 i18n (fa + en) & formatting**
  Scope: next-intl with `app/[locale]` (`fa`, `en`; other values → 404), `messages/fa.json` + `messages/en.json` (English dot-notation keys), key-parity test, `<html lang dir>` per locale, `/` redirect in `proxy.ts` (cookie `lang` → `Accept-Language` → `fa`), `src/lib/format/`: dates (`fa`: Persian calendar, `Asia/Tehran`, Persian digits from `Intl`; `en`: Gregorian, Latin digits), relative time ("۳ روز پیش" / "3 days ago"), numbers, reading time — with tests that reuse P1's vectors (`tests/PersonalSite.UnitTests/Formatting/*Tests.cs` at commit `fe205aa`).
  Done when: `/` → 302 `/fa` (or `/en` for an English browser); `/de` → 404; a key missing in one file fails a test; formatter tests green.
  Learn: `Intl` APIs, locale routing in Next.js.

- [x] **P2-T7 Security headers & CSP with nonce** (ADR-025)
  Scope: `proxy.ts` creates a nonce per request and sets `Content-Security-Policy` (`default-src 'self'; script-src 'self' 'nonce-…' 'strict-dynamic'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self'; connect-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'`; dev additions for HMR only in development), plus `X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy`. Playwright test visits every route and fails on any CSP violation in the console.
  Done when: no `unsafe-eval`, no `unsafe-inline` for scripts; zero CSP violations in e2e.
  Learn: nonces vs hashes, `strict-dynamic`.

- [x] **P2-T8 Design tokens, fonts & theme** (ADR-024)
  Scope: Tailwind v4 (`@tailwindcss/postcss`), `styles/globals.css` with the token values of architecture §8.1 (electric-blue accent) for dark (default) and light, default palette removed (`--color-*: initial`), contrast test in Vitest (port of P1's `ColorContrastTests`, `tests/PersonalSite.UnitTests/Design/` at commit `fe205aa`: text ≥ 4.5:1, focus/non-text ≥ 3:1); fonts via `next/font/local` (Vazirmatn variable, JetBrains Mono; optional display face picked by Shahram, OFL only, licence file kept); type scale with Persian line-heights; `code, pre` always LTR; theme: pre-paint script with the nonce (saved choice before first paint), toggle button (`aria-pressed`), color fade only when motion is allowed.
  Done when: no theme flash on reload; contrast test green in both themes; no font request leaves the origin.
  Learn: CSS variables as a theme API, FOUC.

- [x] **P2-T9 Layout shell & language switcher**
  Scope: per-locale layout: skip link, header (name, nav: Home, About, Projects, Blog, Services, Resume, Contact; theme toggle; language switcher), accessible mobile menu (Esc, focus return), footer (social links from `/api/site`, copyright with the year in the locale's calendar); language switcher goes to the same page in the other locale with the `lang` cookie set and a **View Transition** that slides shared elements to their mirrored places (plain navigation where unsupported); `not-found.tsx` and `error.tsx` (request id only in development); close the P2-T6 gap: `/de` (unknown language) answers 404 with an **empty body** today — `notFound()` comes from the `[locale]` root layout itself, which no `not-found.tsx` catches (`global-not-found` didn't help in Next 16.4; a `proxy.ts` rewrite of unknown first segments to an unmatched path works).
  Done when: keyboard navigable; 360 px and 1440 px in both locales and themes; unknown URL → 404 page with status 404.
  Learn: logical properties for RTL/LTR, View Transitions.

- [x] **P2-T10 UI kit & style guide**
  Scope: `Button` (primary/ghost/link), `Card`, **`BentoGrid` + `BentoCard` with cursor spotlight** (one pointer listener writes `--x/--y`; radial glow on border/surface; disabled on touch and reduced motion), `Tag`, `Badge` (Live/InProgress/Archived), `SectionHeader`, `FormField` (label, input/textarea, error), `Alert`; component tests; `/[locale]/_styleguide` dev-only page (404 in production) showing everything.
  Done when: the style guide renders every component in both themes and both directions; spotlight off with reduced motion (test).

## Phase 3 — Static pages, Bento home & keyboard hero (bilingual)

> Shahram provides the facts; Claude drafts the English text for Shahram to edit. Prose lives in `frontend/content/*.{locale}.mdx`.

- [x] **P3-T1 Structured résumé in the API**
  Scope: `ResumeProfile` record (experience, education, skills with categories, tech stack, links) loaded from `Content/resume.fa.json` + `resume.en.json` (ADR-013), validated at startup; `GET /api/resume?lang=` for the pages; regenerated OpenAPI + TS types.
  Done when: an invalid or incomplete file fails startup (test); endpoint test for both languages.
  Learn: single source of truth, many renderings.

- [x] **P3-T2 Home — Bento grid**
  Scope: hero card (name, a **concrete** value proposition), **two audience paths** ("Hiring?" → Resume / Decisions, "Have a project?" → Services / Contact `?type=project`), slot for the keyboard hero (P3-T3), cards with placeholders wired later: featured projects (P6), live demo (P6), latest posts (P7), status line (P11); grid reflows from 1 column (360 px) to the full Bento layout.
  Done when: responsive, both themes, both languages, Lighthouse a11y ≥ 90.

- [x] **P3-T3 Keyboard hero (3D)**
  Scope: React Three Fiber + drei mechanical keyboard; keycaps show the tech stack from the résumé (C#, .NET, React, TypeScript, PostgreSQL, Docker, AI …); hover or pressing the matching real key depresses the keycap and opens a glass card (what it is, projects that used it); soft RGB lighting; loaded with `next/dynamic` after hydration and only on Home; a static poster of the same size renders first and stays for reduced-motion users and when WebGL is unavailable; an accessible equivalent (list of buttons with the same cards) for keyboard and screen-reader users.
  Done when: poster appears with the first paint (no layout shift); real key presses work; the accessible list exposes every card.
  Learn: 3D on the web, progressive enhancement, lazy loading.

- [x] **P3-T4 About — "From circuits to cloud"**
  Scope: `about.{fa,en}.mdx`, photo slot, skills grid from the résumé, timeline: BSc Electrical Engineering (University of Guilan) → MSc Electrical Engineering (Shahid Beheshti University) → software engineering, with 2–3 concrete bridges (control systems & feedback → observability; state machines → domain invariants); one line "also known as Shahram" (ADR-017).
  Done when: complete in both languages with real text or clearly marked placeholders.

- [x] **P3-T5 Services page**
  Scope: services as cards (full-stack web apps, .NET APIs, React front-ends, performance/DB optimization, code review/consulting), "how I work" steps, CTA to `/{locale}/contact?type=project`; prose in MDX.
  Done when: renders in both languages.

- [x] **P3-T6 Resume page**
  Scope: renders `/api/resume`, print-friendly basics, download button placeholder (disabled until P9).
  Done when: clean in both languages and prints legibly.

- [x] **P3-T7 Contact page (links only)**
  Scope: email (obfuscated `mailto`), GitHub, Telegram cards from `/api/site`; placeholder for the form (P9).
  Done when: links correct; both languages.

- [x] **P3-T8 Engineering decisions page**
  Scope: `/{locale}/decisions` with 5–6 cards **Challenge → Decision → Why** across projects (this site's front-end/API split, gym system, cinema reservation, microservices platform — e.g. modular monolith for an MVP, no generic repository over EF Core, PostgreSQL + MongoDB split); MDX per locale; linked from the hiring path, About and Resume.
  Done when: both languages and themes; readable without interaction.

- [x] **P3-T11 Keyboard: four more technologies + categories** (planned 2026-10-25 with Shahram). When he says "do
  it", build all four tasks in order P3-T11 → P3-T12 → P3-T13 → P3-T14 (each needs the one before) **without asking
  questions**: every decision below is final, open details (exact hues, sound values, wording) are Claude's call —
  Shahram adjusts afterwards. One branch + commit per task, full checks, screenshots for the report.
  Scope:
  - Résumé: every `ResumeTech` gets a required `category`: `backend` | `frontend` | `database` | `devops` (C# enum
    as string → OpenAPI enum → TS union). Validator: same category per id in fa and en.
  - Assignment: backend = C#, .NET, EF Core, Python, Django · frontend = React, TypeScript, Next.js, Tailwind CSS ·
    database = PostgreSQL, MySQL, MongoDB, Redis · devops = Docker, Linux, Nginx, RabbitMQ, Git & GitHub.
  - `alsoUsed` gains Linux, Nginx, RabbitMQ, Tailwind CSS (Shahram's picks) → 10 keys = 3 rows (4 + 4 + 2):
    `MaxAlsoUsed` 8 → 12, and re-check the framing (camera aim, poster box) so all rows fit at 360/1024/1440.
    Draft descriptions for Shahram to edit; skills group "Also worked with" updated.
  - TechCard and the button list show the category name (messages `home.stack.categories.*`).
  Done when: data validated in both languages, keyboard fits with 3 small rows, e2e mock has categories.
  Status: done 2026-10-25. `TechCategory` enum (string values via `JsonStringEnumMemberName`); the buttons get the
  category as their accessible description, the card shows it above the name. Framing: the stage is 4:3 on phones
  (16:10 from `sm`), and the 3D camera now fits by projecting the case's corners, then a lens shift
  (`setViewOffset`) puts the keyboard on the bottom margin. Skills "Also worked with" gained RabbitMQ and Nginx
  (Tailwind CSS and Linux were already in Front-end/Delivery). The four descriptions are drafts for Shahram.
  Follow-up (Shahram, after P3-T14): the glass card covered the keys → from sm it opens in a band above the stage;
  related technologies apart → one keyboard row per category (main keys, then "also" keys 0.8 wide).

- [x] **P3-T12 Keyboard: category colors (a soft keycap colorway)**
  Scope: like a real GMK-style keycap set — each category tints the keycap body (soft, mixed into the surface color),
  legends stay the text color; the electric-blue accent stays reserved for the active key (ADR-024's single accent
  still owns interaction). Tokens in `globals.css`, dark + light values, e.g. backend violet, frontend teal,
  database amber, devops coral (hues picked by eye with the contrast test; Shahram may adjust later). Same colors in poster, 3D
  scene (keycap material), button list (colored dot) and TechCard. Color is never the only signal: a small legend
  under the keyboard ("■ Back-end ■ Front-end ■ Database ■ DevOps") and the category name on the card.
  Done when: contrast test covers every legend/body pair in both themes; screenshots of both themes in the report.
  Status: done 2026-10-25. Tokens `--color-cat-{backend,frontend,database,devops}` (mark: dots, legend, ripple) and
  `…-soft` (keycap body = mark mixed into `surface`, 16 % dark / 12 % light); dark violet `#a78bfa`, teal `#2dd4bf`,
  amber `#fbbf24`, coral `#ff8a65`; light `#7c3aed`, `#0f766e`, `#b45309`, `#be123c` (rose: coral read too close to the amber). Class map in
  `components/keyboard/category-colors.ts`; `CategoryLegend` + `CategoryMark`. Contrast test: text/muted/accent on
  every body (4.5:1), every mark on bg/surface/surface-2/its body (3:1).

- [x] **P3-T13 Keyboard: a different switch per category**
  Scope: replace the single Blue sound with per-category switch profiles (data in `keyboard-sound.ts`, still
  synthesized, no files): backend = Blue (clicky, the current sound), frontend = Brown (tactile bump, no click,
  softer), database = Red (linear, deep "thock", no click), devops = Box Navy (heavy, loud, lower click bar).
  On top, per key: position on the plate (edge keys hollower, centre keys more solid; rows a little brighter toward
  the back), shorter "also" keys a little higher, and per-press jitter (timing, filter, decay — not only pitch).
  Release: Blue/Navy click again, Brown/Red only a soft tick.
  Done when: unit tests show different layer sets per category and position; values easy to retune by ear later.
  Status: done 2026-10-25. `switchProfiles` (data, one entry per category, `down`/`up` layer lists) + pure
  `strokeLayers(stroke, key, random)`; per-key knobs `edgeRing`, `backBrightness`, `smallKeyPitch`, `jitter` at the
  top of `keyboard-sound.ts`. `keyPosition()` in `keycaps.ts` gives x (-1…1) and y (back 0 … front 1). Tuned in code,
  not yet by ear — Shahram listens and adjusts.

- [x] **P3-T14 Keyboard: light ripple from the pressed key**
  Scope: each key press sends a wave of light outward across the keycaps in the pressed key's category color, delay
  by distance, fading in ~600 ms (like a real RGB keyboard's reactive ripple). 3D scene: per-keycap emissive pulse in
  `useFrame`; poster: CSS animation with a per-key delay. Reduced motion: no wave, only the pressed key lights.
  Done when: works in poster and scene, both themes; e2e checks reduced motion shows no wave.
  Status: done 2026-10-25. `components/keyboard/ripple.ts` (timing + `rippleLevel` curve) and `keyDistance()`.
  Poster: an overlay per key with `animate-key-ripple` (keyframes in `globals.css`) and a per-key `animation-delay`;
  reduced motion hides every overlay but the pressed key's. Scene: the keycap's color is lerped toward the category
  color instead of an emissive glow (added light clips to white on the light theme's pale keycaps).

- [x] **P3-T10 "Also worked with" row on the keyboard** (added 2026-10-25 at Shahram's request)
  Scope: résumé `alsoUsed` list next to `techStack` (validator: one id space, ≤ 8, same ids in fa/en); keyboard: a
  smaller, muted top row in poster and 3D scene, the main keys keep their size; a separate small button group; the
  résumé's skills get an "Also worked with" group; job tags resolve ids from both lists.
  Done when: both languages and themes, poster and scene, 360/1440; e2e.
  Status: done 2026-10-25 with Python, Django, MySQL, MongoDB, Redis, Git & GitHub (Shahram's list). Descriptions
  are drafts for Shahram to edit; which jobs used them goes into `experience[].tech` with the real résumé facts.

- [x] **P3-T9 Keyboard sound + mute switch** (added 2026-10-25 at Shahram's request)
  Scope: a mechanical-keyboard sound when a keycap goes down/up (pointer moves onto it, real key, list button),
  synthesized with Web Audio (no audio files); a mute switch in the header next to the language switcher, remembered
  in localStorage and restored before the first paint (`data-sound="off"`).
  Done when: sound only after the visitor's first interaction (browser rule), muting silences it and survives a
  reload, header fits at 360px in both languages; e2e.
  Status: done 2026-10-25 (`src/lib/sound/`, `SoundToggle`, `e2e/sound.spec.ts`). The character of the sound is a
  handful of constants in `keyboard-sound.ts` — Shahram tunes them by ear.

- [x] **P3-T15 AI on the résumé, Home and Services** (added 2026-12-25 at Shahram's request; ADR-030)
  Scope: résumé (fa + en): headline and summary name AI (LLM, RAG), a skill group "AI engineering", the personal project
  InterviewCoach (local Whisper, checked JSON from an LLM); Home: a full-row AI card under the hero (`AiCard`), with this
  site's own assistant marked "In progress"; Services: "AI in your software".
  Done when: both languages and themes, 360/1440; e2e; nothing says the site already has AI features.
  Status: done 2026-12-25. LLM, RAG, embeddings and vector search are Shahram's own statement (he built such projects; their
  code is lost). InterviewCoach's facts come from its repository. Shahram described two of those projects on 2026-12-25 (sales
  analysis with an LLM; a support platform with RAG and function calling): they are on Home, About and the résumé. The client is private and
  doesn't want to be named. Shahram gave "about 2 and 4 months ago" and "the usual tools": 2026-10 (support), 2026-08
  (sales), stack = his usual one. He corrects them if needed.

- [ ] **P3-T16 AI on the keyboard** (proposed 2026-12-25; the look is Shahram's call, so ask first)
  Scope: a fifth `TechCategory` `ai` with its own row, keycap color and switch sound; keys such as LLM and RAG.
  `alsoUsed` has room for 2 more technologies (10 of 12).
  Done when: contrast test covers the new color; poster and scene fit five rows at 360/1440; both themes; e2e.

- [x] **P3-T17 Keyboard sound off by default** (added 2026-12-25 at Shahram's request)
  Scope: the site makes no sound unless the visitor presses the sound switch in the header; the choice is remembered.
  Done when: e2e: clicks, hovers and keys are silent on a first visit; switched on, the sound survives a reload.
  Status: done 2026-12-25 (`data-sound="on"`, CSS variant `sound-on:`). An old saved "off" stays silent.

## Phase 4 — First deployment (walking skeleton)

- [x] **P4-T1 Production compose & Caddy**
  Scope: `compose.prod.yaml` (images from GHCR, restart policies, no DB/app ports exposed, volumes `pgdata`/`uploads`/`dpkeys`/`caddy_data`), `deploy/Caddyfile` (routing as in dev, `/internal/*` blocked, `curl` User-Agent on `/` → API, `mahdiazghandi.ir` with Let's Encrypt, `shahramazghandi.ir` + `www.` → 301 canonical per architecture §9.1, hostnames from env), compression.
  Done when: `docker compose -f compose.yaml -f compose.prod.yaml config` validates; runs locally.

- [x] **P4-T2 API production settings**
  Scope: `ForwardedHeaders` (trust the Caddy network only), HSTS, Data Protection keys in `/app/data/dp-keys` with app name, `appsettings.Production.json`, migrations only via `--migrate`.
  Done when: restarting `api` doesn't invalidate cookies (verify after P5); migrations run only when asked.
  Learn: reverse proxy headers, Data Protection.

- [x] **P4-T3 Release workflow**
  Scope: `.github/workflows/release.yml` — on tag `v*` or manual: build **both** images (`api`, `frontend`), tag version + `sha`, push to GHCR.
  Done when: both images appear in GHCR.
  Status: verified 2026-10-23 — tag `v0.1.0` → CI + both image jobs green; `personalsite-{api,frontend}:v0.1.0` in GHCR (public).
  Learn: why build outside Iran; image tagging.

- [x] **P4-T4 Server setup & deploy script**
  Scope: `deploy/README.md` (Ubuntu LTS, Docker, firewall 22/80/443, deploy user, SSH keys, registry login), `deploy/scripts/deploy.sh` (pull → migrate → up -d → health check → prune), `docker save | ssh docker load` fallback.
  Done when: Shahram deploys with one command and the site loads over HTTPS.
  Status: guide + script written; `deploy.sh` linted (shellcheck) and run end to end locally (`--offline`, `localhost`
  on Caddy's local CA: migrate, healthy, HTTPS check, prune, rollback hint, failure paths).
  Reworked twice since, last on 2026-12-24 for Yalfan's server (P4-T6): no downloads on the server, no global clean-up,
  checks from inside the gateway; first deployable release is `v0.2.0`.
  Done 2026-12-24: `v0.2.0` runs on the server and loads over HTTPS. The script's own HTTPS check was skipped
  (`--before-public`) and first runs with the next release; the same checks were made by hand from outside.

- [x] **P4-T5 Backups**
  Scope: `backup.sh` (`pg_dump -Fc` + tar of `uploads`, 14-day rotation), cron, `restore.sh`, off-server copy step.
  Done when: a restore into a fresh DB has been performed once and documented.
  Status: drill done locally on 2026-10-23 (every volume deleted, fresh deploy, restore — `deploy/README.md §7`);
  repeat it on the server after the first deploy and add the row there.

- [x] **P4-T6 Shared server: gateway behind Yalfan's proxy** (ADR-029; replaces the edge proxy on the gym's server, ADR-028)
  Scope: the site runs on the server of Shahram's project Yalfan, whose proxy owns 80/443. Service `personalsite`
  (Caddy, `deploy/gateway/Caddyfile`) = the only container on the shared network `yalfan_personal-front`; no published
  ports; `internal` + `isolated` networks; `deploy.sh` for that server; `SITE_NOINDEX`; docs. The other half is
  ADR 0078 in Yalfan's repository.
  Done when: on the server, both projects answer over HTTPS, with real client IPs in this site's login rate limit.
  Status: repository side done 2026-12-24, tested locally end to end with a stand-in proxy and a second container
  named `api` (routes, 301, blocked paths, HSTS, noindex on/off, 2 MB upload, two visitors with separate login limits,
  forged `X-Forwarded-For`, refused deploys, backup + restore). On the server the same day: four certificates, 301s, noindex; 10 wrong logins from
  one address → 429 there and still 401 elsewhere. Open: `deploy/SHARED-SERVER.md §3`, steps 7–9.
  Learn: DNS on several docker networks, forwarded headers behind two proxies, internal vs isolated networks.

- [x] **P4-T7 Container hardening for the shared server**
  Scope: another project's production data shares the server (ADR-029), so a compromise of this site must stay inside its
  containers: `cap_drop ALL` (+ the db entrypoint's five), `no-new-privileges`, read-only root filesystems + tmpfs,
  `pids_limit`, db on an internal network, request-body limits in the gateway (10 MB) and Kestrel (1 MB).
  Done when: the prod stack runs locally with all of it, and writes, capabilities, frontend → db and db → internet
  are shown to fail; backups still work.
  Status: done 2026-10-25 (added at Shahram's request before the first deploy); checks in `deploy/SHARED-SERVER.md §4`,
  to be repeated on the server after the first deploy.
  Learn: Linux capabilities, read-only containers, internal networks, what a shared kernel means.

- [x] **P4-T8 First public version** (added 2026-12-24: publish the finished part now, add the rest release by release)
  Scope: nothing public that isn't finished: menu without sections that don't exist yet (`ready` in
  `src/lib/site/navigation.ts`; P6-T7 and P7-T5 flip theirs), a tab icon (`src/app/icon.svg`), hidden from search
  engines until launch (`SITE_NOINDEX`), security updates of the dependencies. Shahram: real content instead of every
  `[placeholder]` and `2000-01` date, contact links.
  Done when: no link on the public site answers 404, no `[placeholder]` is visible, the contact page has a way to reach him.
  Status: code and content done 2026-12-24 (`e2e/layout.spec.ts` checks every menu link, `e2e/keyboard.spec.ts` that the
  card stays above the keys with three projects). Public since the same day with the contact links, still `noindex`.

- [x] **P4-T9 One deploy at a time on the shared server** (added 2026-12-25, agreed with Yalfan's session, Shahram's yes)
  Scope: `deploy.sh` takes the server's turn (`flock` on `~/server-turn/lock`, log of both projects, exit code 75 when
  refused) and loads the uploaded images inside it; Yalfan's deploy does the same with the same files.
  Done when: tested against Yalfan's real `server-turn.sh`: refused both ways, killed, signal, lost connection, failed
  migration. Counts on the server only once a release with it runs there (`deploy/SHARED-SERVER.md`).

- [ ] **P4-T10 Enamad: proof of domain ownership** (added 2026-12-27 at Shahram's request: the seal without a payment gateway)
  Scope: the gateway (and `Caddyfile.dev`) answers `/15875207.txt` with an empty `text/plain` file, status 200.
  Done when: `https://mahdiazghandi.ir/15875207.txt` answers 200 with an empty body and Enamad accepts the step.
  Status: written and checked locally 2026-12-27, not on the server yet.

## Phase 5 — Admin panel & authentication

- [x] **P5-T1 Identity setup**
  Scope: `AppUser : IdentityUser<Guid>`, `AppDbContext : IdentityDbContext<…>`, password & lockout options (5 attempts, 15 min), cookie (`HttpOnly`, `Secure`, `SameSite=Strict`, 7-day sliding; API returns 401/403 instead of redirects), migration.
  Done when: Identity tables created.

- [x] **P5-T2 Admin seeding & no registration**
  Scope: `AdminSeeder` from `Admin__Email`/`Admin__Password`, creates user + `Admin` role once; no registration endpoint exists.
  Done when: fresh DB + env → admin can log in; without env vars a warning, no crash.

- [x] **P5-T3 Auth endpoints & CSRF defence**
  Scope: `POST /api/auth/login` (rate limit `login`, generic error), `POST /api/auth/logout`, `GET /api/auth/me`; unsafe methods require a same-origin `Origin` header; no open redirect (return URLs handled by the front-end, local paths only).
  Done when: integration tests: wrong password → 401; 5× → locked; cross-origin POST rejected.
  Status: done 2026-10-25. CSRF check = Fetch Metadata (`Sec-Fetch-Site`) with an `Origin` fallback; requests with
  neither header (server-side calls) pass, see `architecture.md §5.5`. `login` = 10 per IP per 15 min.
  Learn: cookie auth on one origin, CSRF, open redirects.

- [x] **P5-T4 Authorization convention**
  Scope: `/api/admin` group with `RequireAuthorization("Admin")`; a test enumerates every admin endpoint from the endpoint data source and asserts 401 for anonymous calls.
  Done when: the test covers all admin endpoints automatically.
  Status: done 2026-10-25 (`Auth/AdminAuthorizationTests`: policy metadata, anonymous → 401, signed-in non-admin
  → 403). `GET /api/admin/dashboard` (zeros) was pulled in from P5-T5 so the convention has a real endpoint to check.

- [x] **P5-T5 Admin shell in Next.js**
  Scope: `/admin/login` page, `proxy.ts` redirect to login without the auth cookie (UX only), admin layout (sidebar: داشبورد، پست‌ها، نمونه‌کارها، کامنت‌ها، پیام‌ها، رزومه، مشترکین), toast/flash messages, dashboard counts (`GET /api/admin/dashboard` — built in P5-T4, zeros until features exist), `noindex`, `Cache-Control: no-store`.
  Done when: login → dashboard → logout works in the browser; e2e test.
  Status: done 2026-10-25 (`architecture.md §8.5`, `e2e/admin.spec.ts`). Also: the API's JSON numbers are strict
  (`NumberHandling.Strict`), so the contract types counts as `integer`, not `integer | string`.

## Phase 6 — Projects, case studies & live demos

- [x] **P6-T1 Domain: Project & MediaFile**
  Scope: entities per architecture §4 (nullable `HealthUrl` https only, nullable `DemoKey`), `ProjectStatus`, `Slug` value object, domain methods (`Feature()`, `Archive()`, `Reorder()`), unit tests.
  Done when: tests pass.
  Status: done 2026-10-25. `DemoKey` is a closed enum (`Cinema`, `Gym`), links are `Uri` (absolute, no user info;
  health https only), an archived project is never featured; bad input throws (`Common/Guard.cs`) because
  Application validates first. Max lengths are `const`s on the entities for the EF config and validators to reuse.
  `TechStack` holds **résumé tech ids** (`dotnet`, `ef-core`), not display names (Shahram, 2026-10-25): names come
  from the résumé and a keyboard key can list its projects.

- [x] **P6-T2 Persistence for projects & media**
  Scope: EF configurations (indexes, `text[]` tech stack, unique `(language, slug)`), migration.
  Done when: migration applied; SQL reviewed.
  Status: done 2026-11-05. Migration `AddProjectsAndMediaFiles`; tables `projects` + `media_files` (DbSets on
  `AppDbContext`; `IAppDbContext` gets them in P6-T4, which first uses them). Converters in
  `Persistence/Conversions/`: `Language` → `fa`/`en`, `Slug` → its value (re-checked on read), `Uri` →
  `OriginalString`. Tech stack = `character varying(40)[]` (array with the domain's element length). Indexes: unique
  `(language, slug)`, unique `(translation_group, language)`, `(language, sort_order)`, unique `storage_key`.
  Cover FK `ON DELETE RESTRICT`. Check constraints repeat domain rules (period, `sort_order >= 0`, archived ⇒ not
  featured, size > 0, width + height together). `Projects/ProjectPersistenceTests` (8 tests on PostgreSQL).

- [x] **P6-T3 File storage & image upload**
  Scope: `IFileStorage` + `LocalFileStorage`, upload validator (jpg/png/webp, magic bytes, ≤ 5 MB), dimensions, `MediaFile`, `GET /media/{key}` with long cache headers.
  Done when: tests reject a renamed `.exe`; a valid image is stored and served.
  Learn: never trust extensions or content-type.
  Status: done 2026-11-05. `Application/Media/ImageInspector` (magic bytes + size from the header: PNG IHDR, JPEG SOF
  after skipping segments, WebP VP8/VP8L/VP8X) → `MediaService.UploadAsync` (≤ 5 MB, ≤ 10,000 px a side, key
  `yyyy/MM/<uuid7>.<real ext>`, bytes first then record, file removed if the record fails) and `OpenAsync` (only
  keys with a record). `Infrastructure/Files/LocalFileStorage` (`Media:UploadsPath`, default `data/uploads` =
  `/app/data/uploads` in the image; temp file + rename; keys resolved and checked to stay under the root).
  `POST /api/admin/media` (multipart `file` + `altText`; own body limit 5 MB + 64 KB via `RequestSizeLimitAttribute`;
  `DisableAntiforgery` — CSRF covered by P5-T3) → 201 `MediaFileDto`; `GET /media/{**key}` (outside `/api` and the
  OpenAPI doc; `public, max-age=31536000, immutable`). `Result<T>`/`Error` (+ `ErrorKind` → status in
  `Api/Infrastructure/ErrorResults`) pulled forward from P6-T4. Not done: re-encoding (would strip EXIF/GPS; needs an
  image library, so it is a separate decision). Tests: `ImageInspectorTests`, `LocalFileStorageTests`, `MediaEndpointsTests`.
  The real Kestrel 413 above the limit is not covered (the in-memory test server has no body limit); the test
  checks the endpoint metadata.

- [x] **P6-T4 Result pattern & ProjectAdminService**
  Scope: `Result`/`Error` (exist since P6-T3: `Application/Common/Results`), create/update commands + FluentValidation, Markdown body via `IMarkdownRenderer`, slug uniqueness, tech ids must exist in the résumé (`techStack` or `alsoUsed`), admin endpoints.
  Depends on: **P7-T1** (Markdown renderer) — do that first; it has no other dependencies.
  Done when: service tests cover create/update/duplicate slug.
  Status: done 2026-11-05. FluentValidation 12.2.0 (Apache-2.0; validators registered by hand, no DI package).
  `Application/Projects`: `CreateProjectCommand`/`UpdateProjectCommand` share `IProjectFields` + `ProjectFieldsValidator`
  (field codes from `Common/Validation/FieldErrorCodes`, e.g. `slug: ["invalid_slug"]`; tech ids via
  `ResumeService.IsTechId`); `ProjectAdminService` List (paged, `Common/Paging`)/Get/Create/Update/Delete: validate →
  DB checks (slug free per language, translation group exists and lacks the language, cover is an uploaded image) →
  entity methods → one save; body rendered on save; new project = last in its language. `Error` gained `Fields`
  (→ `HttpValidationProblemDetails` in `ErrorResults`), non-generic `Result`. Endpoints `/api/admin/projects`
  (`AdminProjectEndpoints`). Language/ProjectStatus/DemoKey as camelCase JSON strings (no numbers), registered in
  `AddApi`. Dashboard counts projects. A slug race between two saves ends at the unique index (500), accepted for
  one admin. `AdminAuthorizationTests` now also fills inline `{id:guid}` constraints.

- [x] **P6-T5 Admin CRUD for projects**
  Scope: React list (sortable order, featured toggle) and form (title, slug suggestion, summary, Markdown body with the **case-study template**, status, live/health/source URLs, demo key, tech tags, cover upload, dates), delete with confirmation dialog.
  Done when: full CRUD works in the browser.
  Status: done 2026-12-24. Two endpoints were missing and came first: `PUT /api/admin/projects/order` (`{language, ids}`:
  the whole list of that language, else 409 `project.order_outdated`) and `PUT /api/admin/projects/{id}/featured`.
  UI in `src/app/admin/(panel)/projects/` + `src/components/admin/projects/`: one ordered list per language (move up/down
  buttons instead of dragging: they work by keyboard and touch and need no package), featured star, delete in a native
  `<dialog>`, link to the other language's version or "write it" (`new?lang=&from=`: facts copied, text empty). The form
  is controlled and `noValidate`: the API's field codes are shown per field (`src/lib/admin/api-failure.ts`,
  `admin.fieldErrors.*`), and nothing typed is lost when a save fails or the session ended. The cover is uploaded on its
  own before saving; an uploaded image whose project is never saved stays in the storage. No preview of the Markdown
  yet: that comes with the post editor (`architecture.md §5.2`).

- [x] **P6-T6 Cache revalidation across apps**
  Scope: `IFrontendRevalidator` (API → `POST {FRONTEND_INTERNAL_URL}/internal/revalidate`, shared secret `Revalidate__Secret`, timeout, failure logged not thrown), Next route handler revalidating tags; tags `projects`, `project:{id}`, `blog`, `post:{id}` as constants on both sides.
  Done when: integration test with a fake front-end; e2e: edit in admin shows on the public page on the next request.
  Learn: cache invalidation across services.
  Status: done 2026-12-24, except the e2e line: no public page reads projects yet, so "an edit shows on the next request"
  is tested with P6-T7 (checked by hand here with a temporary page against the real API, and the hook inside the
  production compose stack). API: `CacheTags` (`Application/Common/Caching`), `IFrontendRevalidator` (never throws, takes
  no CancellationToken: the change is already saved) → `Infrastructure/Frontend/HttpFrontendRevalidator`, options
  `Revalidate:{FrontendUrl,Secret,Timeout}` (3 s), called by every write of `ProjectAdminService` after the save.
  Front-end: `POST /internal/revalidate` (Bearer secret, only known tags, `revalidateTag(tag, { expire: 0 })`),
  `src/lib/api/cache-tags.ts`, `createCachedServerApi(...tags)` (answers expire after an hour anyway). One new value in
  `.env` for both apps: `REVALIDATE_SECRET` (on the server since `v0.3.0`).

- [x] **P6-T7 Public project pages**
  Scope: `/{locale}/projects` (Bento cards: cover, title, summary, tech tags, "Live" badge + status, demo badge), `/{locale}/projects/{slug}` (case study, demo slot), featured projects on Home.
  Read projects through `createCachedServerApi(cacheTags.projects)` (P6-T6). A page knows the slug, not the id, before it
  asks, so the case study is tagged `projects` too.
  Done when: your live project is visible with a working link; e2e: an edit in the admin panel shows on the public page
  on the next request (from P6-T6).
  Status: done 2026-12-25 (code; the two projects themselves are entered in the admin panel, possible since `v0.3.0`).
  Shahram, 2026-12-25: show both the gym and Yalfan; "Visit site" goes to the public site, never to a panel. So the gym's
  live URL is its public site, and Yalfan's stays empty until its store is online: no address, no button.
  API: `GET /api/projects?lang=&page=&pageSize=` and `GET /api/projects/{lang}/{slug}` (`ProjectService`,
  `PublicProjectDtos`): technology names and categories from the résumé, table of contents, translations' slugs; no ids,
  Markdown or health URL. Every saved project is public (there is no draft status).
  Front-end: list = a large lead card + smaller ones on 5 columns, without holes for any count (`showcaseSpan`); case
  study = facts in a side column beside the text; Home = "Featured projects" section, or the "In progress" card while
  none is featured. A project without a cover gets a **system map** drawn from its tech stack in the keyboard's colors.
  A slug that exists only in the other language redirects to its translation, or to the list. `mainNav` shows Projects.
  Left out on purpose: the demo badge and the demo slot (nothing to show before P6-T11/T12, which add them), and "role"
  in the facts (`Project` has no such field).

> **Next after P6-T7: the site's AI assistant** — P12-T1, P12-T2, P12-T8, P12-T9, P12-T10, P12-T11, in this order (ADR-030, Shahram's
> decision of 2026-12-25). P6-T8 and the rest of this phase continue after it.

- [x] **P6-T8 Live status monitor**
  Scope: `ProjectHealthMonitor : BackgroundService` (`PeriodicTimer` 5 min, 5 s timeout, typed `HttpClient`), last result in memory (`Up`/`Down`/`Unknown` + checked-at), exposed by the project endpoints; badge 🟢/🔴 "checked N min ago".
  Done when: tests with a fake handler cover up, down and timeout; failures never break a page.
  Differences: a *named* client (a typed one inside a singleton would never be renewed); an endpoint of its own,
  `GET /api/projects/health?lang=`, because the project answers are cached for up to an hour; off in production until
  P12-T10 opens a way out.
  Learn: background services, `IHttpClientFactory`.

- [ ] **P6-T9 Gym system — flagship case study (content)**
  Scope: client permission is given — record it (date, scope) in the admin record; case study with the template in both languages; screenshots/video with fake data; public site link + health URL; the client's admin panel is never linked.
  Done when: case study published in both languages.
  Status: written 2026-12-25, **not published yet**: nothing is deployed for now, and the live site's admin panel is where it goes.
  Everything is in `case-studies/pasargad-plus/`: `fa.md`, `en.md`, two pictures, and a `README.md` with the form's fields, the
  steps, the client's permission and the source of every statement. Each was checked in the gym's own repository, against the
  release that runs there. Entered once through the real admin panel on a throwaway database and looked at in both languages, themes
  and widths.
  Added for it: "Image in the case study" in the project form (upload and insert at the cursor). The form could only upload a
  cover. P7-T4 reuses `ImageUpload` and `insertMarkdownImage`.
  Differences: the permission is recorded in that README, not in the admin record: `Project` has no field for private notes, and one
  sentence isn't worth a migration. Pictures, no video. The health URL is an address of the gym's public site that reads the
  database, because the site itself is static and would answer with the system down.
  **Open, Shahram:** read and correct the texts; enter them in the live panel (possible since `v0.3.0`); decide whether the source code is linked.

- [x] **P6-T10 Demo sandbox infrastructure** (ADR-027)
  Scope: `demo` schema + migration, `DemoSeeder`, reset job (nightly + `POST /api/demos/{key}/reset` with cooldown), `/api/demos` group with rate limit `public-api`, session-free design (a visitor gets a random demo session id in a cookie), "Live demo — sandbox data" label component.
  Done when: integration tests for reset and rate limiting; demo data never appears in public content queries.
  Status: done 2026-12-25. One sandbox per demo, shared by all visitors. `DemoSandboxService` (Application) resets it in one
  transaction, claimed by a conditional `UPDATE` on `demo.sandboxes`; cooldown 1 min → 409 `demo.reset_cooldown`.
  `public-api` = 120 requests per IP per minute. Content services can't see the demo tables: `IDemoDbContext` has them,
  `IAppDbContext` doesn't.
  Differences: the job looks every 5 min whether a reset is *due* (last one before 00:30 UTC = 04:00 Tehran) instead of
  sleeping until then, which also fills an empty database, so `--migrate` seeds no demo data; the cookie is set only by an
  endpoint that declares a `DemoSession` parameter (none before P6-T11). Columns that only a demo's own behaviour needs
  (`held_by`, `version`, check-out) are left to P6-T11 and P6-T12. `DemoLabel` is in the style guide only until then.
  Learn: check and claim in one statement; background work that asks "is it due?".

- [x] **P6-T11 Cinema live demo**
  Scope: the demo badge on `ProjectCard` and the demo slot in the case study (left out of P6-T7); seat map UI (screen, rows, seat states, price total updating instantly), hold → purchase flow on real endpoints with a concurrency guard (row lock or optimistic `version` column — decide and explain in the task), **"simulate simultaneous purchase"** fires two parallel purchases for the same seat: one succeeds, the other gets a clean "seat already taken", and the UI explains why with a link to the code excerpt; Motion for seat feedback; keyboard operable; text summary for reduced motion.
  From P6-T10: who holds a seat = the `DemoSession` parameter (its id never goes to another visitor). Every write first locks the
  demo's row in `demo.sandboxes` `FOR SHARE`, so a reset waits for it and it never works in a half-emptied hall. The migration
  adds the hold (`held_by`, until when) and, if chosen, `version`.
  Done when: a test fires N parallel purchases for one seat and always gets exactly one success; demo works in both languages.
  Status: done 2026-12-25. **Decision: row locks** (`SELECT … ORDER BY row, number FOR UPDATE`), no `version` column: people
  fight for exactly these rows, and a purchase of several seats must win or lose as a whole. The loser waits a moment and gets
  a plain 409 `demo.seat_taken`, with no retry loop. The fixed order keeps two overlapping purchases from a deadlock. Each
  lock was taken out once to see its test fail. A hold lasts 3 minutes, 6 seats at most.
  The race sends two real purchases from the browser, one with `credentials: "omit"` (to the API a visitor it has never met),
  in random order, and shows what each was told and after how many milliseconds. The code on the page is a copy that a
  Vitest test compares with the C# file.
  Differences: the column is `visitor_id`, because it also names the buyer; CSS animations (`motion-safe:`) instead of Motion,
  which would be a new dependency for two small effects; the hall is `dir="ltr"` in both languages (a place, not a text);
  Home's demo card leads to the first project with a built demo. The GitHub links work once `main` has this code.
  **On the site it shows only after a project gets the demo "Cinema" in the admin panel** (fa and en each).
  Learn: race conditions, row locks vs optimistic concurrency.

- [x] **P6-T12 Gym live demo**
  Scope: mini dashboard: check in an invented member, assign a free locker from a visual locker grid, capacity chart updates live (Server-Sent Events or short polling — decide in task); all data invented.
  From P6-T10: the same `FOR SHARE` lock before a write; one check-in per member and per locker is already a unique index
  (a history for the chart would make those indexes partial).
  Done when: two browser tabs see each other's check-ins; works in both languages and themes.
  Status: done 2026-12-25. **Decision: Server-Sent Events** (`GET /api/demos/gym/stream`), and short polling as the fallback when
  the stream isn't available (50 watchers at most, then 204; a dead or refused connection). The page says which of the two
  it is. A change only wakes the watchers up (`GymFeed`); each then reads the gym itself, so no event can be lost or overtake
  another. Measured on the real API: a click in one browser shows in the other within about 0.1 s.
  **Guard: two partial unique indexes** (`checked_out_at IS NULL`) + `INSERT … ON CONFLICT DO NOTHING`: a free locker has no row
  to lock. A visit is ended by its id, not by its locker's number, which may have a new guest by then.
  Differences: no visitor cookie (everybody works at the same desk); 15 lockers for 20 members, so the gym can be full; the
  chart shows the members inside after each of the last 24 arrivals and departures, not over time (after a quiet hour that would
  be a flat line); a hidden tab closes its connection and gets a fresh picture when it is shown again; Home's demo card leads
  to every demo that a project has; `lib/demos/{ask,grid-focus}.ts` and `CodeExcerpts` are shared with the cinema now.
  **On the site it shows only after a project gets the demo "Gym" in the admin panel** (fa and en each).
  Checked with `v0.3.0` on the real address (2026-12-26): Yalfan's proxy passes the events on, the first arrives after 0.7 s.
  Learn: real-time updates over HTTP.

## Phase 7 — Blog

- [x] **P7-T1 Markdown renderer**
  Scope: `IMarkdownRenderer` → `MarkdigRenderer` (advanced extensions, `DisableHtml`, heading ids, `dir="auto"` on paragraphs, `dir="ltr"` on code blocks, external links `rel="noopener nofollow"`), HtmlSanitizer allow-list, TOC extraction, reading time; unit tests with XSS payloads.
  Done when: `<script>`/`javascript:` payloads are stripped in tests.
  Learn: XSS, defense in depth.
  Status: done 2026-11-05. Markdig 1.6.0 + HtmlSanitizer 10.0.1120 (AngleSharp 1.9 transitively; no known
  vulnerabilities). `Application/Common/Abstractions/IMarkdownRenderer` → `Infrastructure/Markdown/MarkdigRenderer`
  (singleton). Extensions chosen one by one instead of `UseAdvancedExtensions` (no media iframes, math, diagrams,
  generic attributes, custom containers). Heading ids GitHub-style (Persian letters kept). Post-sanitize pass: `dir`,
  external `rel` (host ≠ `Site:BaseUrl`), external/`data:` images removed (CSP `img-src 'self'`), inline code also
  `dir="ltr"`. TOC = top-level h2/h3; reading time = words / 200, rounded, min 1. 28 payloads in
  `MarkdigRendererTests` (16 Markdown, 12 raw HTML straight into the sanitizer), checked on the parsed DOM.
  Server-side code highlighting stays with the post page (roadmap P7).

- [x] **P7-T2 Domain & persistence: Post, Tag**
  Scope: entities, `PostStatus` transitions, `GrowthStage` (default `Seedling`, `post.SetGrowthStage(stage)`), many-to-many tags, indexes, migration.
  Done when: domain tests pass.
  Status: done 2026-12-25. `Domain/Blog`: `Post`, `Tag`, `PostStatus`, `GrowthStage`; migration `AddPostsAndTags` (`posts`, `tags`,
  `post_tags`); `IAppDbContext.Posts`/`Tags`. Transitions: architecture.md §4.1 "Post status". A draft may miss its excerpt and text, a
  post that is or was public may not (`Post.IsComplete`: P7-T3 asks it and answers with an `Error`, because `Publish` throws).
  28 unit tests, 9 on PostgreSQL. Tried once with 2,000 posts: the public list's first page reads 11 rows of the partial index.

- [x] **P7-T3 PostAdminService**
  Scope: create/update/publish/unpublish/delete, tag upsert, SEO fields, re-render HTML on save, revalidation (P6-T6), admin endpoints.
  From P7-T2: load `Tags` (`Include`) before `SetTags`; also `Archive`, and the dashboard's count of posts.
  Done when: service tests pass.
  Status: done 2026-12-26. `Application/Blog/PostAdminService` (List/Get/Create/Update/ChangeStatus/Delete) behind
  `/api/admin/posts` (`architecture.md §6`). **Saving and publishing are separate:** the form's fields have no status;
  `PUT …/{id}/status {status}` publishes, takes back and archives, and may be sent twice. An unfinished draft → 409
  `post.incomplete` naming the fields; a post that is or was public can't be saved without its excerpt or text.
  **Tags come as `{slug, name}`:** an unknown slug creates the tag, a known one is reused, and another name for it renames it on
  all its posts (there is no other place to correct a tag). Tags without posts stay.
  The list has the filters P7-T4 needs (`lang`, `status`, `search` in the title): a paged list can't be filtered in the browser.
  `EnumParameter<T>` replaces `DemoKeyParameter` (P7-T5's `?stage=` can use it). 30 tests on PostgreSQL.
  Learn: idempotent requests.

- [ ] **P7-T4 Admin post editor with live preview**
  Scope: React list (filter by status, search) and editor (title, slug, excerpt, tags, growth stage, cover, SEO fields, Markdown editor in monospace), debounced `POST /api/admin/markdown/preview`, side-by-side on desktop / tabs on mobile, image upload inserting `![alt](/media/...)` at the cursor, save draft / publish.
  From P6-T9: the upload at the cursor exists (`components/admin/projects/ImageUpload.tsx`, `lib/admin/markdown-image.ts`); move the component
  out of `projects/` when the editor uses it too.
  From P7-T3: "Publish" = save, then `PUT …/status`. Still missing in the API: the preview, and the tags of a language to choose
  from. Show the known name as soon as a known slug is typed: another name renames the tag everywhere. The `post.*` codes need
  their words in `api-failure.ts` (`notFound` and `taken` say "project" today), and warn before the slug of a post that was
  public changes: its old address stops working.
  Done when: preview matches the published output exactly.

- [ ] **P7-T5 Public blog list & tag pages**
  Scope: `/{locale}/blog` paged (10/page), post cards (title, excerpt, date, reading time, tags, growth-stage badge 🌱/🌿/🌳), filter `?stage=`, tag pages, latest 3 posts on Home.
  Done when: pagination correct; empty state designed.

- [ ] **P7-T6 Post page**
  From P12-T2: posts join the content index here, once their pages exist (the assistant links to them): `ContentOwnerType.Post`,
  an `IContentSource` for **published** posts only, and a job from every write of `PostAdminService`.
  Scope: title, meta line, cover, TOC (collapsible; sticky on desktop), body typography for RTL with LTR code, server-side code highlighting (Shiki — decide API vs front-end in the task), copy-code button, prev/next, tags.
  Done when: mixed Persian text + English code renders correctly; no highlighting JS shipped to the browser.
  Learn: bidi text (`dir="auto"`, isolation).

- [ ] **P7-T7 Blog caching**
  Scope: tagged fetches (`blog`, `post:{id}`) on all blog pages; revalidation from `PostAdminService`; API `Cache-Control` for public reads; no caching for authenticated requests.
  Done when: edit in admin shows on the next request; repeated reads don't hit the DB (logs).
  Learn: caching & invalidation.

- [ ] **P7-T8 Translations for posts & projects**
  Scope: admin "Add translation" (new row, same `translation_group`, other language), per-language lists, language switcher links to the translated URL when one exists (else that language's list page).
  Done when: a Persian post and its English translation link to each other; untranslated items fall back cleanly.

## Phase 8 — Comments with moderation

- [ ] **P8-T1 Domain & persistence: Comment**
  Scope: entity + `CommentStatus` + `Approve/Reject/MarkSpam`, `ip_hash` (salted SHA-256), migration, index.
  Done when: domain tests pass.

- [ ] **P8-T2 Spam guard**
  Scope: `ISpamGuard` (honeypot, Data-Protection-signed render timestamp, min 3 s / max 24 h), `GET /api/forms/token` used by server components, rate limiter `public-forms`, reusable `AntiSpamFields` React component.
  Done when: tests: filled honeypot → dropped; instant submit → dropped; 4th submit in window → 429.
  Learn: honeypots, time traps, rate limiting.

- [ ] **P8-T3 Comment form & display**
  Scope: form under posts (if `allow_comments` and flag `Comments.Enabled`), "awaits approval" message, approved list (name, localized date, text with line breaks), count.
  Done when: pending not visible; approved visible; emails never in any public response.

- [ ] **P8-T4 Moderation queue**
  Scope: `/admin/comments` tabs (Pending/Approved/Rejected/Spam), per-item + bulk actions, link to post, pending badge, revalidation on approve.
  Done when: an approved comment shows publicly on the next request.

- [ ] **P8-T5 Email notification (flagged off)**
  Scope: `IEmailSender`, `LoggingEmailSender` (default), `SmtpEmailSender` (MailKit), notify on new comment when `Notifications.Email` is on.
  Done when: flag off → log line only; flag on + local MailPit → email received.

## Phase 9 — Contact form & resume PDF

- [ ] **P9-T1 Contact form**
  Scope: `ContactMessage` + migration (`type`: `Hiring` | `Project` | `Other`), `ContactService`, form on `/{locale}/contact` with anti-spam and the type preselected from `?type=`, success state, admin notification via `IEmailSender`.
  Done when: submission stored with its type; spam protections tested.

- [ ] **P9-T2 Admin inbox**
  Scope: list (New/Read/Archived, filter by type), detail marks as read, reply via `mailto:`, archive, new-count badge.
  Done when: workflow works end to end.

- [ ] **P9-T3 Resume PDF management**
  Scope: `ResumeDocument` + migration, admin upload/replace (PDF only, magic bytes, ≤ 10 MB), history, one current per language.
  Done when: uploading a new file switches current.

- [ ] **P9-T4 Resume download endpoint**
  Scope: `GET /api/resume/{lang}/download` streams the current file (`Content-Disposition: attachment; filename="Resume-<Name>.pdf"`, `ETag`), 404 if none; enable the buttons on Resume and Home.
  Done when: download works; buttons hidden without a file.

## Phase 10 — SEO & machine-readable → MVP launch

- [ ] **P10-T1 Metadata & structured data**
  Scope: Next.js metadata per page (title template, description, canonical, OG, Twitter, `og:locale` `fa_IR`/`en_US`), JSON-LD `Person` (`name` Mahdi Azghandi, `alternateName` Shahram Azghandi + Persian forms, `sameAs` from `/api/site`; ADR-017) + `WebSite` + `BlogPosting`.
  Done when: Rich Results Test and OG previews pass.

- [ ] **P10-T2 Sitemap, robots, feeds, hreflang**
  Scope: `sitemap.ts` (pages, projects, posts, tags with `lastmod` and language alternates), `robots.ts` (disallow `/admin`), Atom feed per locale (route handler), `<link rel="alternate">` for feeds, hreflang for translated pairs + `x-default`.
  Done when: feeds validate; hreflang pairs are reciprocal (test).

- [ ] **P10-T3 OG images**
  Scope: per-page OG images (1200×630) in the site's style. Persian shaping in `next/og` (Satori) must be verified first; if it breaks Persian text, render them in the API (SkiaSharp + HarfBuzzSharp) instead.
  Done when: Persian and English titles render correctly in Telegram/LinkedIn previews.

- [ ] **P10-T4 Performance pass**
  Scope: `next/image` with responsive sizes for uploads, lazy loading, bundle analysis (heavy parts only where used), font preload check, compression in Caddy, cache headers review.
  Done when: Lighthouse ≥ 90 in all categories on Home, a blog post and Projects (mobile).

- [ ] **P10-T5 Machine-readable résumé: JSON, `curl`, `llms.txt`**
  Scope: from the structured résumé (P3-T1): `GET /api/resume.json?lang=fa|en` (JSON Resume schema); `curl mahdiazghandi.ir` (Caddy routes terminal User-Agents without `text/html` in `Accept` on `/` to the API) returns a plain-text card with ANSI colours, `Vary: User-Agent, Accept`; `/llms.txt`. Rate limit `public-api`.
  The gateway rule goes into `deploy/gateway/Caddyfile` with this task, together with the card (removed on 2026-12-25: without
  the card it answered `curl` with a 404): a matcher `@terminal` with `path /`, `header_regexp User-Agent
  (?i)^(curl|wget|httpie)/` and `not header Accept *text/html*` → `import to_api`.
  Done when: integration tests for each; browsers still get the normal redirect.
  Learn: content negotiation, `Vary`.

- [ ] **P10-T6 Launch checklist**
  Scope: real content in **both languages** (about, services, decisions, résumé data + PDF, gym case study, demos live, at least 2 posts), the assistant answers with sources in both languages (P12-T10), favicon/app icons, final backup check, admin password rotated, dev seeders off in prod.
  Done when: every item ticked → 🚀

## Phase 11 — Under the hood: X-Ray, scrollytelling, metrics & analytics

> Honest telemetry only (ADR-018): every number shown is measured by this site; X-Ray and scrollytelling show the
> real stack. Never public: CPU/RAM, container names, package versions, internal hostnames.

- [ ] **P11-T1 Umami service**: compose (pinned tag), init script creates the `umami` DB/user, `APP_SECRET`, Caddy route (`analytics.<domain>`). Done when: dashboard reachable, admin password changed.
- [ ] **P11-T2 Tracking integration**: script served from our own domain with the CSP nonce, behind `Analytics.Umami`, excluded on admin, respects DNT. Done when: page views appear.
- [ ] **P11-T3 Custom events & privacy page**: resume download, contact submit (with type), live-project click, demo run, `curl` card hit; short privacy page. Done when: events visible.

- [ ] **P11-T4 Request metrics & build info**
  Scope: `System.Diagnostics.Metrics` + in-memory rolling window (1 h / 24 h): request count, p50/p95 latency, error rate, cache hit ratio; build info (version, commit SHA, build time) stamped by CI into both images; "deployed at".
  Done when: percentile window unit-tested; numbers match a local load test.
  Learn: percentiles vs averages.

- [ ] **P11-T5 Per-page timing line**
  Scope: API emits `Server-Timing` (handler time, DB query count via a `DbCommandInterceptor`, cache hit); the front-end collects the timings of the API calls made while rendering the page plus its own render time and shows "this page: 12 ms · 2 queries" in the footer (server-rendered).
  Done when: correct on cached and uncached data.
  Learn: `Server-Timing`, EF Core interceptors.

- [ ] **P11-T6 Status API & "Under the hood" page**
  Scope: `GET /api/status` (P11-T4 + project statuses, cached 10 s, `public-api`); `/{locale}/under-the-hood`: live numbers (poll 30 s, paused when hidden), architecture section, "what is measured and what isn't", links to CI and decisions.
  Done when: both languages and themes; numbers update.

- [ ] **P11-T7 Hero status line**
  Scope: `🟢 online · p95 38 ms · deployed 2 h ago` in the Home slot, from `/api/status` after first paint, linking to under-the-hood.
  Done when: Home LCP unchanged.

- [ ] **P11-T8 X-Ray mode**
  Scope: global toggle "See behind the scenes"; the UI layer peels back (CSS 3D / Motion) to show, per section: the real code excerpt that produced it (extracted at build time from regions marked `// xray:<name>` in the repo, with a GitHub link at the build's commit), and the API calls, queries and timings of *this* request (P11-T5). Keyboard operable; reduced motion → instant switch.
  Done when: every Home section has an X-Ray view; excerpts can't drift from the code (build fails on a missing marker).
  Learn: build-time code extraction, honest demos.

- [ ] **P11-T9 Scrollytelling request journey**
  Scope: on under-the-hood: a scroll-driven line follows a real request — browser → Caddy → Next.js → ASP.NET Core → PostgreSQL → back — each stop annotated with what it does on this site and the visitor's own measured timings; CSS scroll-driven animations with a static diagram fallback.
  Done when: both languages; readable as a static page without animation.

## Phase 12 — AI layer

> AI is optional (ADR-014): every feature is behind an `Ai.*` flag; with all off the site is complete. New
> dependencies (pgvector, ONNX Runtime, MCP C# SDK, Microsoft.Extensions.AI) are approved by Shahram at the start of
> the task that adds them. Searching always runs on our own server; only the public assistant (ADR-030) and the admin
> assistant (ADR-015) call an external model, to write the answer.
>
> **Before the launch, right after P6-T7:** P12-T1 → P12-T2 → P12-T8 → P12-T9 → P12-T10 → P12-T11. The others stay after
> the launch.

- [x] **P12-T1 Local embedding model**
  Scope: `IEmbeddingGenerator<string, Embedding<float>>` with ONNX Runtime and a small multilingual model with good Persian support (licence checked); model file in the image or a mounted volume — never downloaded at runtime.
  The API container is limited to 384 MB: measure the model's memory first; a higher limit is agreed with Yalfan.
  Done when: two Persian sentences with the same meaning score closer than an unrelated pair; one embedding < 100 ms on the VPS CPU.
  Learn: embeddings, cosine similarity.
  Status: done 2026-12-25; measured on the VPS on 2026-12-26: a question 16 ms, a passage of 539 characters 138 ms, loading 3.6 s (first
  use only), 260 MB for the process. To measure again:
  `docker compose -f compose.yaml -f compose.prod.yaml run --rm --no-deps api --embedding-check` (`deploy/README.md §6`).
  Model: `multilingual-e5-small`, int8, 384 numbers, MIT (`models/README.md`). Published Persian scores (MTEB results
  repository): better than `paraphrase-multilingual-MiniLM-L12-v2` in 22 of 24 tests.
  Measured on Shahram's PC in the hardened image (one CPU, 384 MB): a question 4 ms, a passage of 540 characters 33 ms, loading
  1.6 s (first use only). Memory: the whole process needs between 200 and 240 MB with the model; the API under load
  without it 114 MB, so about 300 of the 384 MB together. The limit stays; look again after P12-T2.

- [x] **P12-T2 Vector storage & indexing**
  Scope: pgvector (DB image becomes a pgvector build of PostgreSQL 17), `content_embeddings`, HNSW index, indexing on publish via a background queue, admin "re-index all".
  First sources: the résumé and the published projects; posts join when P7 exists. About, Services and Decisions are MDX in
  the front-end, which the API can't read: decide in this task how their text gets into the index (e.g. exported at build).
  Every chunk keeps its language, title and page URL, so an answer can link to its source.
  From P12-T1: vectors have 384 numbers and length 1; store the model's name with them (another model = re-index). The
  model reads 512 tokens and drops the rest, so chunks stay below that. **Before storing anything, compare e5 with MiniLM
  on the real chunks** with about 30 questions per language: with 11 colloquial questions per language over 11 passages, e5 had the right passage first in 7
  and among the first three in 9; MiniLM in 6 (fa) / 8 (en) and in 11. Too few to decide, and against the published
  scores, but changing the model is cheap only until vectors are stored.
  Done when: publishing a project (later: a post) creates its chunks; integration test with pgvector.
  Status: done 2026-12-25 (`architecture.md §5.6`). Image `pgvector/pgvector:1.0.0-pg17-trixie` and
  `Pgvector.EntityFrameworkCore` 0.3.0, approved by Shahram. The pages' text is exported by the front-end into committed JSON
  (`pnpm gen:content`); Home and Contact are in it too. Compared on the real text (34 questions per language, right passage among the
  first 1/3/5): e5 en 26/31/32, fa 17/26/29; MiniLM en 24/27/29, fa 16/23/24 → **e5 stays**. Pieces of ≤ 500 characters beat whole
  sections (first place en 26 instead of 19). `RetrievalQualityTests` keeps watch with these questions.
  The database moved to the new image's volume on the server with `v0.3.0` on 2026-12-26 (`deploy/README.md §7`, "Once").
  Posts: P7 adds one `IContentSource` and one `ContentOwnerType`. The full-text half of the hybrid search is not built: P12-T8.

- [ ] **P12-T3 Semantic search page**
  Scope: `/{locale}/search?q=` hybrid ranking (vector + full-text with Persian normalization: ي→ی, ك→ک, ZWNJ), rate limit `public-api`, flag `Ai.SemanticSearch`; "found in 40 ms by a local model".
  Done when: a query sharing no words with a post still finds it; works without JS (plain form).
  Learn: hybrid search, Persian normalization.

- [ ] **P12-T4 Related posts**: nearest neighbours computed on publish and stored; shown at the end of posts; fallback to shared tags.

- [ ] **P12-T5 Ctrl+K command palette**
  Scope: React palette: go to pages/projects, switch language and theme, download résumé, copy email, search (P12-T3); visible search button on touch devices.
  Done when: fully keyboard operable (`Esc` closes, focus restored); usable at 360 px.

- [ ] **P12-T6 MCP server**
  Scope: official MCP C# SDK, Streamable HTTP at `/mcp`; read-only tools `get_resume`, `list_projects`, `get_project`, `search_posts`, `get_post` over the same Application services; rate limit `public-api`; flag `Ai.Mcp`.
  Done when: an MCP client lists and calls every tool; integration test per tool.
  Learn: the Model Context Protocol.

- [ ] **P12-T7 Admin AI assistant**
  Scope: `IChatClient` against an OpenAI-compatible endpoint (AvalAI today; `Ai:Chat:BaseUrl|ApiKey|Model`, validated when the flag is on, in `.env.example`); admin-only: suggest excerpt + SEO description, suggest tags, draft an English translation (never auto-published); daily token budget; flag `Ai.AdminAssistant` (off). ADR-015.
  Done when: tests with a fake `IChatClient`; budget exceeded → actions disabled; no AI endpoint reachable without `Admin`.

- [x] **P12-T8 Public assistant: API** (ADR-030)
  Scope: `POST /api/assistant/messages` (Server-Sent Events): embed the question → search (`IContentVectorSearch`, P12-T2) → prompt with the
  best passages → `IChatClient` (`Ai:Chat:*`, AvalAI today) → stream the answer with its sources. Nothing relevant found →
  "I don't know" without calling the model. **A threshold on the score can't decide that** (measured in P12-T2: best score of
  questions the site answers 0.81–0.84, of unrelated ones up to 0.85), so look for another way, e.g. let the model say it. Give the
  model at least five passages: in Persian the right one is first in only half of the cases. Full-text search beside the vectors
  (hybrid) is this task's to measure with `questions.json`: a rough trial helped English a little and Persian not at all. Public content only, no tools, so an injected instruction has nothing to
  reach. Limits: own rate limit `assistant`, question length, answer tokens, a daily token budget kept in the DB, timeout.
  Flag `Ai.Chat`. The answer also carries what really happened: passages, scores, milliseconds per step (ADR-018).
  Done when: tests with a fake `IChatClient` cover answer + sources, nothing found, budget spent, provider down, flag off
  → 404; a small set of real questions per language is checked for the right source.
  Learn: RAG, chunking, prompt injection, streaming with SSE.
  Status: done 2026-12-25 (`architecture.md §5.7`): service, prompt, daily budget (migration `AddAssistantUsage`), endpoint, rate
  limit 15 per hour, provider client (`Microsoft.Extensions.AI.OpenAI`, approved by Shahram). Tried through two Caddys with
  `encode` like on the server: every piece arrives at once; a visitor who leaves stops the model. **No real model has answered
  yet**: how well one keeps to the rules (`NO_ANSWER`, citations, Persian) shows with a key, in P12-T10.
  Decided: 8 passages, no full-text search beside the vectors (measured, §5.7); "I don't know" comes from the model
  (`NO_ANSWER`); one question = one answer, no conversation; nothing stored or logged of either.

- [x] **P12-T9 Public assistant: UI**
  Scope: the assistant on Home (the AI card's third part) and a page `/{locale}/assistant`; streamed answer with source
  links, example questions, stop button, and "How was this answered?" (passages, scores, timings). Before the first
  question it says that this is an AI, that it can be wrong, and that the question goes to an outside AI service.
  Clear states for budget spent and service down. Loaded only when opened.
  From P12-T8: read the stream with `fetch` (it is a POST); the event types are in `schema.d.ts` (`AssistantEvent`). The passages come
  before the answer and also when it fails: show them as "these pages may help". `GET /api/site` doesn't say yet whether
  `Ai.Chat` is on. An answer can cite `[2]`, `[1, 3]` or `[۲]`.
  Done when: keyboard and screen reader (answers announced), fa/en, both themes, 360/1440; e2e with the mock API.
  Status: done 2026-12-25 (`architecture.md §8`, "Assistant"). `features.assistant` in `GET /api/site`; off → "In progress" on
  Home and 404 for the page. Tried in a browser with the real API and search and a local stand-in for the model: the text
  grows word by word. The API's stream now also says `no-transform`, like the gym's. The four example questions are part of the
  search's test: "Can you build a chatbot for our documents?" was one until the real search missed it in Persian. **Not heard
  with a real screen reader yet**: the announcements are tested as text; NVDA comes in P13-T4.

- [ ] **P12-T10 Public assistant: way out to the provider and switch on**
  Scope: today no container of this site can reach the internet (`internal` + `isolated` networks). Open one narrow way: only
  the API, only to the provider's host over HTTPS; everything else stays closed. The pgvector image comes earlier, with the first
  release after `v0.2.0` (`deploy/README.md §7`). `Ai__Chat__*` in `.env`. Before that, with the key on Shahram's PC: choose the
  model by asking it the 35 questions of `questions.json` and some the site can't answer, in both languages; check that the
  provider accepts `max_completion_tokens` and reports usage in the stream; set the daily budget from the measured tokens and its price. **Ask Yalfan first**, then Shahram's yes for each server command.
  The same way out, to the hosts of the projects' health URLs, brings the live status (P6-T8): then
  `ProjectHealth__Enabled` in `compose.prod.yaml` becomes `"true"`.
  Looked at on 2026-12-25, then put off (Shahram has no key yet): AvalAI's `https://api.avalai.ir/public/models` lists models, prices and
  limits without a key. Idea for the way out, not decided: one more container of the Caddy image that is on the server already, on a
  network of its own with the API, which passes requests on to the hosts of one list in `.env` and refuses the rest.
  Done when: from the API container the provider answers and any other host fails; the daily budget is tested on the
  server; switching `Ai.Chat` off removes the assistant and the rest of the site is unchanged.

- [ ] **P12-T11 Public assistant: the write-up** (Shahram's decision of 2026-12-25: what we build with AI is documented here)
  Scope: a project page (P6-T7) with the case-study template in both languages: the problem, the path of one question
  (embedding → search → prompt → answer), decisions and their cost, measured numbers, what went wrong; a card on
  Engineering decisions; linked from the AI card and from the assistant itself.
  Done when: published in fa and en; every number in it was measured on this site (ADR-018).

## Phase 13 — Hardening & polish

- [ ] **P13-T1 CSP & security headers audit** (ADR-025) — securityheaders.com A on HTML and API responses.
- [ ] **P13-T2 Admin 2FA (TOTP)** with recovery codes.
- [x] **P13-T3 Dependabot (NuGet + npm)** + `dotnet list package --vulnerable` and `pnpm audit` in CI.
  Status: done 2026-10-25, pulled forward before the first deploy (security before sharing the gym's server).
  `.github/dependabot.yml`: weekly, grouped minor/patch for NuGet, npm, Actions, Docker base images; majors and the
  held-back TypeScript ≥ 6.1 / ESLint ≥ 10 excluded. CI fails on any vulnerable NuGet package (incl. transitive) and on
  high/critical `pnpm audit --prod` findings. Open: Shahram enables Dependabot alerts + security updates in the
  GitHub repository settings.
- [ ] **P13-T4 Accessibility audit** (keyboard pass, NVDA smoke test, contrast re-check, signature features' fallbacks).
- [ ] **P13-T5 Resume print stylesheet** & page polish.
- [ ] **P13-T6 Backup restore drill #2** + documented RPO/RTO.

## Phase 14 — Newsletter (signup only)

- [ ] **P14-T1 Subscriber model**: entity per architecture §4, token hashing, unique email (citext), migration, domain tests.
- [ ] **P14-T2 Signup UI**: component (footer + end of post), `/{locale}/newsletter` page, anti-spam, flag `Newsletter.Signup`; stored as `Pending`; idempotent (no enumeration leak).
- [ ] **P14-T3 Admin subscribers**: list, filter, CSV export, manual unsubscribe/delete.
- [ ] **P14-T4 Sending scaffold (disabled)**: `INewsletterSender`, confirm/unsubscribe handlers behind `Newsletter.Sending` (false → 404/no-op), tests for both flag states.

## Phase 15 — International move (ADR-023)

- [ ] **P15-T1 Domain & server choice**: `.com` name, foreign VPS, DNS plan; decide the `.ir` domains' role (301 to `.com` or a Persian mirror).
- [ ] **P15-T2 Migration runbook & move**: volumes + `pg_dump` restore + DNS switch, rehearsed once on a staging host; downtime noted.
- [ ] **P15-T3 English-first default**: `/` defaults to `en`, canonical `Site__BaseUrl`/`SITE_URL` = `.com`, hreflang/sitemaps updated, redirects per P15-T1.
- [ ] **P15-T4 GeoIP language step** on `/` only (GeoLite2 file mounted, refreshed monthly; `IR → fa`, else `en`).
- [ ] **P15-T5 Provider review**: AI assistant provider (ADR-015), optional English display font, the public assistant's provider (ADR-030).

## Content track (parallel, writing only)

> No code. Drafts are written by Shahram (Claude helps with structure and the English versions) and published through
> the admin once P7 exists. Two posts must be ready for the launch (P10-T6).

- [ ] **C-T1 Series ".NET under Iranian constraints"**: outline + first two posts (images built abroad and pulled from GHCR; `docker save | docker load`; mirrors; Let's Encrypt on a `.ir` domain).
- [ ] **C-T2 Series "Building this site"**: one post per finished phase — now a full-stack story (Next.js + .NET on one origin), made from the ADRs and `learning.md`.
- [ ] **C-T3 Case-study texts**: gym system (P6-T9), cinema reservation, microservices platform, and Yalfan's AI (sales analysis, support assistant) once it is built in Yalfan's own repository — Problem · Architecture · Key decisions · Results · What went wrong.
