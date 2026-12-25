# Deployment

How this site gets onto the production server, and how it is run there. The server belongs to Shahram's other
project, Yalfan: read [`SHARED-SERVER.md`](SHARED-SERVER.md) first (shape, rules, the order of the first deploy).
Background: `architecture.md §9`.

One release = one git tag `vX.Y.Z` = one image tag. GitHub Actions builds the images; they are **never built on the
server**, and the server downloads nothing: your PC sends it the tag and the images over SSH.

Commands for your PC are for **Git Bash**, not PowerShell: Windows PowerShell 5.1 re-encodes binary data in a `|`
pipe and corrupts the image archive. `yalfan` is the server's alias in `~/.ssh/config`.

## 1. Before you start

- Yalfan's release with the network is running: `docker network inspect yalfan_personal-front` works on the server.
- `docker compose version` on the server is 2.24.4 or newer (`compose.prod.yaml` uses `!reset`).

## 2. DNS

`A` records for `mahdiazghandi.ir`, `www.mahdiazghandi.ir`, `shahramazghandi.ir` and `www.shahramazghandi.ir` → the
server's IPv4. No `AAAA` records and no CDN/proxy mode: the visitor's address must reach Yalfan's proxy unchanged.
DNS can come first or later: until `PERSONAL_HOSTS` names them, Yalfan's proxy has no certificate for these names and
serves nothing on them.

## 3. The folder (once)

```bash
# on the server, as yalfan
sudo install -d -m 750 -o yalfan -g yalfan /opt/personalsite
git init --quiet /opt/personalsite
```

The clone has no remote: tags are pushed into it from your PC (§5).

## 4. `.env` (once, after the first tag was pushed)

```bash
cd /opt/personalsite && git checkout --quiet v0.2.0
cp .env.example .env && chmod 600 .env
openssl rand -hex 24              # a POSTGRES_PASSWORD (hex: no ';' that would break the connection string)
openssl rand -hex 32              # a REVALIDATE_SECRET
nano .env
```

| Key | Value |
|---|---|
| `POSTGRES_PASSWORD` | the generated value. Set it **before the first deploy**: PostgreSQL stores it when it creates its volume |
| `REVALIDATE_SECRET` | the second generated value, needed from the first release after v0.2.0 on (P6-T6). **Add it before that deploy**: without it `deploy.sh` stops before anything changes; with fewer than 32 characters both apps refuse to start |
| `SITE_HOST` | `mahdiazghandi.ir` |
| `SITE_NOINDEX` | `true` until launch (hidden from search engines), then `false` |
| `Site__Social__*` | contact links |
| `Admin__Email`, `Admin__Password` | your admin login (password ≥ 12 characters) |

Delete the `Site__BaseUrl=` line (production builds it from `SITE_HOST`). Don't set `IMAGE_TAG`: `deploy.sh` writes it.
Never edit tracked files on the server — the deploy script refuses to run if `git status` shows changes.

**After the first deploy, delete both `Admin__` lines** and re-create the api container; `.env` is handed to it, and
`docker inspect` would keep showing the password. Later deploys never change an existing admin.

```bash
docker compose -f compose.yaml -f compose.prod.yaml up -d api
```

## 5. Deploy a release

1. Tag it and wait for the **Release** workflow on GitHub (CI first, then both images):

   ```bash
   git tag v0.2.0 && git push origin v0.2.0
   ```

2. Send the tag and the images to the server. The first time add `caddy:2.11-alpine pgvector/pgvector:1.0.0-pg17-trixie` to both
   lines; later only when `compose*.yaml` names another version.

   ```bash
   TAG=v0.2.0
   IMAGES="ghcr.io/shahramdevops-rgb/personalsite-api:$TAG ghcr.io/shahramdevops-rgb/personalsite-frontend:$TAG"
   git push yalfan:/opt/personalsite "$TAG"
   for image in $IMAGES; do docker pull "$image"; done
   docker save $IMAGES | gzip > "personalsite-$TAG.tar.gz"
   scp "personalsite-$TAG.tar.gz" yalfan:/opt/personalsite/
   ```

   Only an upload: nothing on the server changes yet, so it needs no turn (`SHARED-SERVER.md`, "The server's turn").
   `deploy.sh` loads the file and deletes it. If the upload broke off, `deploy.sh` says so; send the file again.

   **`v0.2.0`'s `deploy.sh` knows neither the file nor the turn**, and the script that starts is the one on the server.
   So after a rollback to `v0.2.0`, load the images by hand and agree on the
   time with Yalfan's session:

   ```bash
   ssh yalfan "docker load --input /opt/personalsite/personalsite-$TAG.tar.gz && rm /opt/personalsite/personalsite-$TAG.tar.gz"
   ```

3. Deploy. The first time, before DNS and Yalfan's proxy know the site, with `--before-public` at the end:

   ```bash
   ssh yalfan /opt/personalsite/deploy/scripts/deploy.sh v0.2.0
   ```

The script stops at the first failing step:

| Step | What it does |
|---|---|
| turn | takes the server's turn; while another deploy has it: exit code 75, nothing changed |
| load | loads `personalsite-<tag>.tar.gz` if it is there, then deletes it |
| check out | refuses if tracked files changed, the tag is missing, or it predates the gateway (`v0.1.0`) |
| check | every image is loaded; Yalfan's network exists with the expected subnet; the gateway's config is valid. If a check fails, the previous release's files are put back and nothing has changed |
| migrate | `docker compose run --rm api --migrate` — starts `db` if needed, applies pending migrations, creates the first admin, exits. If it fails, the previous files are put back too |
| up | writes `IMAGE_TAG` to `.env`, `docker compose up -d --wait` until every service is healthy, re-creates the gateway |
| inside check | asks the gateway the way Yalfan's proxy does: `/health` from the API, `/fa` from Next.js |
| public check | `https://SITE_HOST/health` and `/fa` through Yalfan's proxy, with a valid certificate (skipped by `--before-public`) |
| prune | removes this app's images except the running and the previous release; nothing else on the server |

**Rollback:** run the script with the previous tag (it prints it at the end). Migrations only go forward, so a
rollback over a release that changed the database needs a restore (§7).

**The public check fails, the inside check passed:** the site works; the way to it doesn't. DNS, `PERSONAL_HOSTS` in
Yalfan's `.env`, or the certificate — Yalfan's proxy logs say which.

## 6. Everyday commands (on the server)

```bash
cd /opt/personalsite
alias dc='docker compose -f compose.yaml -f compose.prod.yaml'   # put it in ~/.bashrc
dc ps                         # state and health of every service
dc logs --tail 100 -f api     # follow one service's logs
dc restart frontend           # restart one service
dc up -d                      # apply a changed .env
```

How fast the local embedding model runs on this server, and how much memory it needs (P12-T1; a separate container that
exits by itself, no database, the running site is not touched; aim: a question below 100 ms):

```bash
dc run --rm --no-deps api --embedding-check
```

Always with both `-f` files: a bare `docker compose` would load the development overrides.

## 7. Backups and restore

`deploy/scripts/backup.sh` writes two files per run to `/opt/personalsite/backups` (git-ignored; override with
`BACKUP_DIR`), named by UTC time: `<time>.db.dump` (`pg_dump -Fc`, checked with `pg_restore --list`) and
`<time>.uploads.tar.gz` (the `uploads` volume). Both get their final names only when both are complete, so a failed
run leaves nothing half-written. Backups older than 14 days are removed — only after a successful run, so the newest
always survives. Not in the backup: `.env` (keep a copy in your password manager), Data Protection keys (losing them
only signs the admin out). The files are not encrypted yet (`SHARED-SERVER.md §4`).

**Set up once** (03:45: Yalfan's own backup runs at 03:00):

```bash
mkdir -p -m 700 /opt/personalsite/backups
crontab -e      # add the line below
```

```text
45 3 * * * /opt/personalsite/deploy/scripts/backup.sh >> /opt/personalsite/backups/backup.log 2>&1
```

Run it once by hand and check that the two files appear.

**Off-server copy:** a backup on the same disk doesn't survive losing the server. Your PC pulls the files (the
server holds no credentials for other machines, so a hacked server can't delete the copies), weekly at least:

```bash
mkdir -p ~/Backups/personalsite
scp -p "yalfan:/opt/personalsite/backups/*.db.dump" "yalfan:/opt/personalsite/backups/*.uploads.tar.gz" ~/Backups/personalsite
```

**Restore:**

```bash
deploy/scripts/restore.sh latest                      # shows which backup, changes nothing
deploy/scripts/restore.sh 20261023T031500Z --yes      # restores that one
```

It first backs up the current state (a safety net if the wrong backup was picked), stops `frontend` and `api`,
drops and re-creates the database, runs `pg_restore --single-transaction` (all or nothing), replaces the `uploads`
volume, applies the migrations the backup doesn't have yet, and starts the stack. On a **new server**: deploy first (it creates the volumes), copy the backup files into
`backups/`, then `restore.sh <time> --yes`.

**Restore drills** (a backup that was never restored is a hope, not a backup):

| Date | Where | What | Result |
|---|---|---|---|
| 2026-10-23 | local (Docker Desktop, prod compose with `localhost`) | seeded a table (incl. Persian text) + an uploaded file → `backup.sh` → every volume deleted → fresh deploy → `restore.sh --yes` | rows, EF migration history and the file back; `/health` and `/fa` 200 |
| 2026-12-24 | local, the stack behind the gateway | uploaded an image → `backup.sh` → deleted its record → `restore.sh --yes` | record back; the image served over HTTPS |
| 2026-12-25 | local, isolated project | `v0.2.0` with a Persian project + a file → `backup.sh` → deploy of the release with pgvector (by `v0.2.0`'s own `deploy.sh`) → `restore.sh --yes` → rollback to `v0.2.0` | project, admin and file back, newer migration applied, index filled by itself; the rollback found the old volume with its data |
| 2026-12-26 | server, `v0.2.0` → `v0.3.0` | the move to the pgvector image (below) with the real database: `backup.sh` → deploy into the new, empty volume → `restore.sh --yes` | the admin account back (no projects or files existed yet), newer migrations applied; rehearsed on the PC right before with a project and a file |

### Once: the database moves to the pgvector image (P12-T2)

The first release with P12-T2 brings another PostgreSQL image (Debian instead of Alpine) and with it a new, **empty** volume,
`personalsite_pgdata-trixie`: the two sort text differently, and one can't use the other's indexes. So this one deploy had
two more steps. **Done on 2026-12-26 with `v0.3.0`**; kept for a rollback and as the pattern for the next such move.

1. Send the new image too: add `pgvector/pgvector:1.0.0-pg17-trixie` to `IMAGES` (§5, step 2; about 170 MB compressed).
2. Right before the deploy: `deploy/scripts/backup.sh`, and note the time it prints. Change nothing in the admin panel from
   here until step 4 is done.
3. Deploy as always. The script reports success, and the site runs **with an empty database**: no projects, no admin.
4. `deploy/scripts/restore.sh <time from step 2> --yes`. Then check: the projects are on the site, signing in works.

**Way back:** deploy the previous tag. Its compose file names the old volume, `personalsite_pgdata`, which nothing has touched;
what was entered since step 2 is not in it. After a few good weeks: `docker volume rm personalsite_pgdata`.

## 8. Domain renewals

`.ir` domains are renewed at IRNIC (nic.ir). Keep the dates here so a renewal is never missed.

| Domain | Expires |
|---|---|
| `mahdiazghandi.ir` | [placeholder] |
| `shahramazghandi.ir` | [placeholder] |
