# Personal Website

Personal site of Mahdi Azghandi — full-stack engineer (C#/.NET + React/TypeScript): resume, portfolio with live
demos, technical blog, services, contact. Content in Persian (RTL) and English (LTR).

[![CI](https://github.com/shahramdevops-rgb/my-website/actions/workflows/ci.yml/badge.svg)](https://github.com/shahramdevops-rgb/my-website/actions/workflows/ci.yml)

> **Status:** Phase 0 (foundation) complete. Phase 1 built a Razor Pages front-end that is now **retired**: the site
> is being rebuilt as a **Next.js front-end + ASP.NET Core API** behind one origin (ADR-021).
> Next: Phase 2 (full-stack foundation); see [`TASKS.md`](TASKS.md). Today the API runs alone (JSON + health); the
> Next.js front-end arrives in P2-T3 and both sit behind Caddy from P2-T5.

## Documentation

| File | Purpose |
|---|---|
| [`CLAUDE.md`](CLAUDE.md) | Project context & workflow for Claude (read first in every AI session) |
| [`architecture.md`](architecture.md) | Layers, folders, data model, flows, decision log |
| [`rules.md`](rules.md) | Coding conventions |
| [`roadmap.md`](roadmap.md) | Phases and ordering |
| [`TASKS.md`](TASKS.md) | Small executable tasks with acceptance criteria |
| [`learning.md`](learning.md) | Concepts & decisions explained simply |

## Stack

**Front-end:** Next.js 16 · React 19 · TypeScript · Tailwind CSS v4 · next-intl · Motion · React Three Fiber · Vitest · Playwright.
**Back-end:** ASP.NET Core 10 (Minimal APIs, OpenAPI) · PostgreSQL 17 · EF Core 10 · ASP.NET Identity · xUnit + Testcontainers.
**Ops:** Docker Compose · Caddy · Umami · GitHub Actions → GHCR.

## Prerequisites (Windows dev machine)

- .NET 10 SDK
- Node.js 24 LTS + pnpm via Corepack: run `corepack enable` once in an **admin** PowerShell (it writes the `pnpm`
  shim next to `node.exe`). The exact pnpm version comes from `frontend/package.json` (`packageManager`).
- Docker Desktop (WSL 2 backend)
- Git
- Editor: Visual Studio 2026 / VS Code / Rider

## Getting started

The browser always sees **one origin**: pages come from Next.js, `/api/*` from the ASP.NET Core API. Pick one of two
ways to run it.

```powershell
git clone <repo-url> my-website
cd my-website
Copy-Item .env.example .env        # then edit values (at least POSTGRES_PASSWORD)
dotnet msbuild models/embedding-model.proj   # once: the local embedding model (123 MB, models/README.md); tests need it
```

### Option A — everything in containers (closest to production)

```powershell
docker compose up --build          # http://localhost:8080
```

Caddy (`deploy/Caddyfile.dev`) is the only published port and splits the traffic by path:

| Path | Goes to |
|---|---|
| `/api/*`, `/health*`, `/media/*`, `/llms.txt`, `/mcp` | `api` (ASP.NET Core) |
| `/internal/*` | 404 (front-end internals, reachable only inside Docker) |
| everything else | `frontend` (Next.js) |

The front-end's server calls the API directly at `http://api:8080` (compose network), not through Caddy.

### Option B — apps on the host, only the database in Docker (best for debugging, hot reload)

```powershell
docker compose up -d db
# once: connection string for the host API (stored outside the repo; use the password from .env)
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=site;Username=site;Password=<POSTGRES_PASSWORD>" --project src/PersonalSite.Api
# once: the dev admin account (created at startup if the dev DB has none; password ≥ 12 characters)
dotnet user-secrets set "Admin:Email" "you@example.com" --project src/PersonalSite.Api
dotnet user-secrets set "Admin:Password" "<a long passphrase>" --project src/PersonalSite.Api
dotnet watch --project src/PersonalSite.Api        # API on http://localhost:5080

# second terminal
cd frontend
pnpm install
pnpm dev                                           # site on http://localhost:3000
```

In this mode Next.js itself forwards `/api/*` to `:5080` (a `rewrites` rule active only in development; settings in
`frontend/.env.development`), so `http://localhost:3000/api/site` works like `:8080/api/site` does behind Caddy.

### Good to know

- Health: `/health` (liveness) · `/health/ready` (checks the DB). Unknown API paths answer `404` with a ProblemDetails JSON body.
- In Development the API applies pending EF Core migrations at startup; in production that is a separate deploy step.
- The front-end refuses to start without `API_INTERNAL_URL` and `REVALIDATE_SECRET` (validated in `frontend/src/lib/env.ts`);
  `pnpm dev` and `docker compose up` bring development values.
- PostgreSQL (dev): `localhost:5433` (host port 5433 avoids clashing with another local PostgreSQL).
- `docker compose down` keeps the database (named volume `pgdata-trixie`); `docker compose down -v` **deletes** it.

### Moving a dev database from before P12-T2

Since P12-T2 PostgreSQL runs from a Debian image with pgvector and starts with an empty volume (`architecture.md §9` says
why). The data from before is still in the volume `personalsite_pgdata`. To take it over, before the API's first start:

```powershell
docker run -d --rm --name old-db -v personalsite_pgdata:/var/lib/postgresql/data postgres:17-alpine
docker exec old-db pg_dump -U site -d site -Fc -f /tmp/site.dump
docker cp old-db:/tmp/site.dump site.dump
docker stop old-db
docker compose up -d db
docker compose cp site.dump db:/tmp/site.dump
docker compose exec db pg_restore -U site -d site --no-owner /tmp/site.dump
```

The API applies the newer migrations at its next start. `docker volume rm personalsite_pgdata` once everything is there.

## Common commands

```powershell
dotnet build
dotnet test                                        # needs Docker running (Testcontainers)
dotnet format --verify-no-changes
dotnet run --project src/PersonalSite.Api -- --embedding-check   # speed and memory of the embedding model here
dotnet ef migrations add <Name> -p src/PersonalSite.Infrastructure -s src/PersonalSite.Api
dotnet ef migrations script -p src/PersonalSite.Infrastructure -s src/PersonalSite.Api   # review SQL

# front-end, in frontend/
pnpm install                                       # exact versions from pnpm-lock.yaml
pnpm dev                                           # http://localhost:3000
pnpm lint; pnpm typecheck; pnpm test; pnpm build
pnpm gen:api                                       # after `dotnet build` changed openapi/v1.json: regenerate TS types
pnpm gen:content                                   # after a change of MDX, page texts or the résumé: text for the search index
pnpm exec playwright install chromium              # once, for the e2e tests
pnpm e2e                                           # builds, starts on :3100, runs Playwright
```

## Environment variables

Documented in `.env.example`. Key ones (some arrive in later phases):

| Variable | Example | Notes |
|---|---|---|
| `ConnectionStrings__Default` | `Host=db;Database=site;Username=site;Password=...` | |
| `POSTGRES_PASSWORD` | `...` | DB container superuser |
| `Admin__Email` / `Admin__Password` | | Create the single admin account when the DB has none (`--migrate` deploy step; dev: startup). Remove after the first deploy |
| `Security__IpHashSalt` | random 32+ chars | For hashing commenter IPs |
| `FeatureManagement__Newsletter.Sending` | `false` | Keep off until an email provider is chosen |
| `Smtp__Host`, `Smtp__User`, `Smtp__Password` | | Only needed when email flags are on |

## Deployment

The production stack is `compose.yaml` + `compose.prod.yaml`: release images (never built on the server), no published
ports, CPU/memory limits, every service restarts on its own, data in the volumes `pgdata-trixie`, `uploads`, `dpkeys`. It runs
on the server of another project, Yalfan, whose proxy ends HTTPS and forwards this site's hostnames to the service
`personalsite`, a small Caddy with this site's routes (`deploy/gateway/Caddyfile`, ADR-029) — see
[`deploy/SHARED-SERVER.md`](deploy/SHARED-SERVER.md). On the server, `.env` needs the "Production only" values from
`.env.example` (`SITE_HOST`, `SITE_NOINDEX`; `deploy.sh` writes `IMAGE_TAG`).

```bash
docker compose -f compose.yaml -f compose.prod.yaml config    # validate the merged file
```

To try the whole flow locally, use a clone in another folder with its own `.env` and `COMPOSE_PROJECT_NAME` (so the dev
stack is untouched), an internal docker network of your own as `PROXY_NETWORK` + `PROXY_SUBNET`, `SITE_HOST=site.localhost`,
and a Caddy with `tls internal` and `reverse_proxy personalsite:8080` on that network as a stand-in for Yalfan's proxy.

1. Tag a release: `git tag v0.2.0 && git push origin v0.2.0` → the Release workflow (`.github/workflows/release.yml`)
   runs CI, then builds both images and pushes them to GHCR as `ghcr.io/<owner>/personalsite-{api,frontend}` with the
   tags `v0.2.0` and `sha-<commit>`. A manual run (Actions → Release → Run workflow) pushes `sha-<commit>` only.
   (`v0.1.0` predates the gateway and can't be deployed.)
2. From your PC, send the tag and the images over SSH, then run
   `ssh yalfan /opt/personalsite/deploy/scripts/deploy.sh v0.2.0` (take the server's turn → load the images → check out the tag → check images, network and
   gateway config → migrate → up → check from inside and over HTTPS → prune old images). Rollback = the same command
   with the previous tag.
3. Backups run nightly via cron (`deploy/scripts/backup.sh`; restore with `deploy/scripts/restore.sh`), and your PC
   pulls a copy — see `deploy/README.md §7`.

The exact commands, `.env` and the order of the first deploy are in [`deploy/README.md`](deploy/README.md).

## Working with Claude

Tell Claude: **"Do task P0-T1"** (or any task ID). Claude follows `CLAUDE.md`: reads the task, implements it,
runs tests, ticks the checkbox, and explains the key decisions.
