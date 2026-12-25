# Sharing Yalfan's server

**Status (2026-12-24):** Shahram decided that this site runs on the server of his other project, **Yalfan**, not on
the gym's (ADR-029 replaces ADR-028). This repository's side is ready and was tested locally end to end with a
stand-in for Yalfan's proxy. Yalfan's release with the shared network runs on the server since 2026-12-24 (Docker 29.1.3:
`internal`, `isolated`, `10.201.89.0/24`, no address of the server on it). This site runs there and
is public since 2026-12-24 (`v0.3.0` since 2026-12-26), hidden from search engines until step 9 of §3.

Yalfan is live there with real data. **Ground rules:** nothing named `yalfan` is touched from here, and nothing named
`personalsite` from there; no global Docker clean-up (`docker system prune`, `docker image prune`); no second account
in the `docker` group; every server command is explained and approved first; Yalfan is asked before anything goes to
the server (next section), so the two projects never deploy at once.

## Before anything goes to the server: ask Yalfan

Shahram's standing rule since 2026-12-24. Before a deploy, images, a changed `.env` or crontab, a restart or a clean-up,
ask Yalfan **and wait for the answer**:

1. **A Yalfan session is open** (`ListAgents`; if the names don't show which one, ask Shahram): `SendMessage` with what
   goes out, which tag, when, and what it restarts. Start only after its answer. Say when it is done.
2. **None is open, or none answers:** with Shahram's yes, look at the server, reading only, and ask Shahram whether
   anything of Yalfan's is under way. Do not start while one of these is true:
   - `/opt/yalfan/load` or a file `/opt/yalfan/yalfan-*.tar.gz` exists: a Yalfan deploy is under way or broke off
   - a `docker load` or `docker save` is running
   - a Yalfan container is not up, or not healthy
   - it is between 02:55 and 03:15 Tehran time: Yalfan's nightly backup
3. **Never read or change `/opt/yalfan/.env`.** A new host name for the site is asked of Yalfan.

The server's turn (below) catches two deploys at once. It does not replace asking: a changed `.env`, a restart, a restore
or a reboot takes no turn.

Uploads to the server are capped at 2 GB a day for both projects together. None of this replaces Shahram's own yes for
the deploy.

### The server's turn: one deploy at a time

Built on 2026-12-25 in both repositories (Yalfan's ADR 0086, `deploy/server-turn.sh` there; `take_turn` and `on_exit` in
`deploy/scripts/deploy.sh` here). A change to it is agreed with Yalfan first: a lock works only if both sides keep it.

- **The turn is an exclusive `flock` on `~/server-turn/lock`** (home of the user `yalfan`, whom both projects deploy as).
  The kernel frees it once the deploy and the children it started have ended, so there is never a stale lock to clean.
- **Refused = exit code 75, nothing changed.** The message says who has it, from the one line in the file.
- **`~/server-turn/log`** gets a line at the start and at the end of every deploy of both projects.
- **"cut off"** in the log: that deploy never reached its end (killed, reboot, ssh connection lost). Look at what it left
  before going on.
- **It counts only once a release with it runs on the server.** This side has it since `v0.3.0` (2026-12-26); a deploy after a
  rollback to `v0.2.0` runs without a turn. `~/server-turn` appears with the first deploy that takes one.

Who has it, from the PC, before a long upload:

```bash
ssh yalfan 'cd ~/server-turn && { flock --shared --nonblock lock true && echo free || cat lock; }'
```

## 1. Shape

```text
Internet ──443──► Yalfan's proxy (Caddy; owns 80/443 and every certificate)
                    ├─ Yalfan's own names ──► Yalfan
                    └─ PERSONAL_HOSTS ──plain HTTP──► personalsite:8080     network yalfan_personal-front
                                                        │ (this site's gateway, a Caddy: deploy/gateway/Caddyfile)
                       network personalsite_default     ├─ /api/* /media/* /health ──► personalsite-api:8080
                                                        ├─ everything else ─────────► personalsite-frontend:3000
                                                        └─ any other hostname ──────► 301 to SITE_HOST
                       network personalsite_backend     api ──► db
```

- **One door.** The gateway is the only container of this stack on the shared network. Routes, redirects, HSTS,
  compression and the body limit are in its Caddyfile, so changing them is a release of this site only.
- **No published ports.** Nothing of this site listens on the server itself.
- **If Yalfan's proxy stops, this site is offline too.** Accepted for now: one server, less cost.

## 2. The contract with Yalfan

The other half is ADR 0078 and `docs/server.md` ("The developer's personal site") in Yalfan's repository.

| Yalfan's side | This side |
|---|---|
| Ends TLS and gets the certificates for every name in `PERSONAL_HOSTS`; sends http to https | `SITE_HOST` is one of those names; the gateway redirects the others to it |
| Forwards to `http://personalsite:8080` with the original `Host`, the visitor's address alone in `X-Forwarded-For`, `X-Forwarded-Proto: https`; adds no headers | The gateway believes those headers only from `10.201.89.0/24` and passes the visitor's address on to the API |
| Creates the internal network `yalfan_personal-front` with the subnet `10.201.89.0/24` | Only the service `personalsite` joins it, never `api`, `frontend` or `db`: Yalfan has containers with such names |
| The user `yalfan` runs both projects | Everything lives in `/opt/personalsite`: clone, `.env`, `backups/` |
| Deploys must work without the international internet | The tag arrives by `git push` over SSH, the images as a file by `scp`; `deploy.sh` never downloads anything |
| One deploy at a time, for both projects | `deploy.sh` takes the server's turn before it changes anything |

Two rules from Yalfan's side:
- **Never edit `/opt/yalfan/.env` from here.** One wrong character in `PERSONAL_HOSTS` stops Yalfan's proxy, and
  Yalfan with it. The value is set from Yalfan's side, after a config check.
- **If a Yalfan release changes the shared network itself**, this stack is stopped first (`dc down`, volumes stay) and
  started again afterwards: Docker can't replace a network that the gateway is still attached to.

Two mistakes this shape prevents, both seen in tests:
- **The wrong container answers.** A container on two networks looks a name up on both. With `reverse_proxy api:8080`
  and another `api` on the shared network, requests went to the other app. So the gateway uses aliases that exist only
  on this stack's own network (`personalsite-api`, `personalsite-frontend`).
- **Every visitor looks like one.** Behind two proxies Caddy appends the first proxy's address to `X-Forwarded-For`
  and the API reads the last entry: ten wrong logins by anyone would lock the login for all. So the gateway sends the
  visitor's address alone (`header_up X-Forwarded-For {client_ip}`).

## 3. Checklist, in order

| # | What | Who |
|---|---|---|
| 1 | ~~Real content instead of every `[placeholder]`~~ done 2026-12-24; contact links go into `.env` (step 3) | Shahram |
| 2 | ~~Yalfan's release with the network `yalfan_personal-front` runs on the server~~ done 2026-12-24 | Yalfan's repository |
| 3 | ~~`/opt/personalsite` and `.env` (`deploy/README.md §3–4`)~~ done 2026-12-24 | Shahram |
| 4 | ~~Tag, images, first deploy with `--before-public` (`deploy/README.md §5`)~~ done 2026-12-24 with `v0.2.0` | Shahram, one command each |
| 5 | ~~DNS: `A` records of the four names → the server~~ done 2026-12-24, answers at Google and Cloudflare | Shahram |
| 6 | ~~`PERSONAL_HOSTS` in Yalfan's `.env`~~ done 2026-12-24, four certificates | Yalfan's repository |
| 7 | ~~`deploy.sh` without `--before-public`: the HTTPS check must pass~~ done 2026-12-26 with `v0.3.0` | Claude, at Shahram's request |
| 8 | ~~Delete the `Admin__*` lines, nightly backup~~ done 2026-12-24, ~~restore on the server~~ 2026-12-26; open: copies on the PC (`deploy/README.md §4, §7`) | Shahram |
| 9 | `SITE_NOINDEX=false` when the site should appear in search engines | Shahram |

## 4. Isolation: if this site is ever compromised (P4-T7)

Yalfan holds real data; this site is newer code with public forms to come. The question for every layer: *if an
attacker gets code running inside one of this site's containers, what can they reach?*

| Layer | What is in place | What it stops |
|---|---|---|
| Users | `api` and `frontend` run as non-root; PostgreSQL drops to `postgres`. The gateway's Caddy runs as root inside its container, with one capability | Root inside the app containers |
| Linux capabilities | `cap_drop: [ALL]`; the db adds back the five its entrypoint needs, the gateway `NET_BIND_SERVICE` (its binary doesn't start without it) | Raw sockets, mounts, changing other files' owners, … |
| Privilege escalation | `no-new-privileges` | A setuid binary turning the attacker into root |
| Filesystem | `read_only: true`; writable only: named volumes and small tmpfs mounts | Dropping tools, changing the app's code, filling the disk |
| Processes | `pids_limit: 256`, `cpus: 1`, 384 MB (gateway 128 MB), `oom_score_adj: 500` | Fork bombs; starving Yalfan; the kernel stops this site first when memory runs out |
| Network: out | Both own networks are `internal` + `isolated` | Calling out to the internet, or reaching the server's own services (ssh) through the bridge address |
| Network: db | Only on `backend` (api ↔ db) | The frontend and the gateway can't reach PostgreSQL |
| Network: Yalfan | Only the gateway shares a network, and only with Yalfan's proxy | Reaching Yalfan's API or database |
| Host | No docker socket mounted, no admin API in the gateway | Controlling Docker from a container |
| Requests | Gateway: bodies > 10 MB refused (the visitor sees 502 through the second proxy); API: 1 MB, image upload 5 MB; `login` rate limit, lockout, CSRF check | Memory/CPU exhaustion through requests |

**Remaining risks:**
- **Shared kernel.** A kernel exploit escapes any container; security updates of the server protect both projects.
- **The `yalfan` user is in the `docker` group**, which is root on the server. Its SSH key guards both projects.
- **The app's database user is PostgreSQL's superuser** in its own container. A SQL injection could run programs
  inside the db container, which the table above contains. A least-privilege role is planned for the audit (P13).
- **Backups are not encrypted yet** and lie on the same server. That is acceptable only while the database holds no
  visitors' data; decide before comments and messages exist (P8/P9). Yalfan encrypts with a public key and decrypts on
  the PC — the example to follow.
- **Memory.** Measured locally under light load: about 190 MB for the four containers together. Look at
  `docker stats` a week after the first deploy. Once an `Ai.*` feature is on, the API also holds the embedding model
  (P12-T1): about 300 of its 384 MB under load, measured locally; 270 MB right after indexing the whole site (P12-T2), 83 MB
  after a restart with nothing to index. A higher limit is agreed with Yalfan first.
