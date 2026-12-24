#!/usr/bin/env bash
# Deploy one release on the server (architecture.md §9, deploy/README.md). Run as the server's user, from anywhere:
#   deploy/scripts/deploy.sh v0.2.0                 take the server's turn, load the images, check out the tag, migrate,
#                                                   restart, check from inside and over HTTPS, prune
#   deploy/scripts/deploy.sh v0.2.0 --before-public the same without the HTTPS check: for the first deploy, while
#                                                   Yalfan's proxy or DNS doesn't know this site's hostnames yet
# Never contacts GitHub, GHCR or Docker Hub: the tag was pushed to this clone and the images were uploaded as a file
# before (deploy/README.md §5), so a deploy also works while the international internet is down.
# The server belongs to Yalfan (deploy/SHARED-SERVER.md): this script touches only what is named after this site.
# Rollback = run it again with the previous tag (printed at the end). Migrations only go forward: rolling back over
# a release that changed the database needs a restore (restore.sh, deploy/README.md §7).
# Exit code 75: another deploy (Yalfan's, or one of this site) has the server's turn; nothing was changed.
set -euo pipefail

# The gateway service (compose.prod.yaml) and its config, which marks the first release that can run here.
readonly GATEWAY=personalsite
readonly GATEWAY_CONFIG=deploy/gateway/Caddyfile

# One deploy at a time on this server, for both projects (deploy/SHARED-SERVER.md, "The server's turn"; Yalfan's half
# is deploy/server-turn.sh in its repository). Both deploy as the same user, so its home belongs to neither project.
readonly TURN_DIR=$HOME/server-turn

# What on_exit has to know. Globals, because a trap runs after main's locals are gone.
turn_name=""
undo_checkout=""
finished=false

compose() {
	docker compose -f compose.yaml -f compose.prod.yaml "$@"
}

log() {
	printf '\n==> %s\n' "$*"
}

die() {
	printf 'deploy: %s\n' "$*" >&2
	exit 1
}

turn_log() {
	printf '%s %s\n' "$(date -u +%Y-%m-%dT%H:%M:%SZ)" "$1" >>"$TURN_DIR/log"
}

# Takes the turn for as long as this process and the children it started live, or stops with exit code 75. The turn is
# the kernel's lock on the open file, not the text in it: however this script ends, no stale lock stays behind.
take_turn() {
	local holder
	# shellcheck disable=SC2174 # -m for the last folder only is enough: the one above it is $HOME
	mkdir -p -m 700 "$TURN_DIR"
	# Opened without emptying it: until the lock is ours, the line in it belongs to the holder.
	exec 9<>"$TURN_DIR/lock"
	# Two seconds of patience, for somebody who only looks or a deploy that is just ending.
	if ! flock --exclusive --timeout 2 9; then
		holder=$(<"$TURN_DIR/lock")
		echo "deploy: another deploy has this server's turn: ${holder:-one that has not said its name yet}. Nothing was changed." >&2
		exit 75
	fi
	# Only now: a refused deploy must not write an end, or empty the file of the one that runs.
	turn_name=$1
	trap on_exit EXIT
	holder=$(<"$TURN_DIR/lock")
	if [[ -n $holder ]]; then
		turn_log "$holder: cut off, it never said its end"
		echo "NOTE: the deploy before this one was cut off, look at what it left: $holder"
	fi
	printf '%s, since %s\n' "$turn_name" "$(date -u +%Y-%m-%dT%H:%M:%SZ)" >"$TURN_DIR/lock"
	turn_log "$turn_name: started"
}

# The only EXIT trap. A refused release is undone first, still inside the turn; a failure there must not keep the end
# of the turn from being written. The lock itself goes with the process.
# shellcheck disable=SC2329 # called by the trap in take_turn
on_exit() {
	local code=$?
	if [[ -n $undo_checkout ]]; then
		git checkout --quiet --detach "$undo_checkout" ||
			echo "deploy: could not go back to $undo_checkout; check it out by hand" >&2
	fi
	# A signal (a reboot, an ssh connection that drops) runs this trap too, and $? is then the last command's, often 0.
	# So "done" needs main's last line; without it the name stays in the file, and the next deploy says "cut off".
	if [[ $finished == true ]]; then
		turn_log "$turn_name: done"
	elif ((code != 0)); then
		turn_log "$turn_name: failed (exit $code)"
	else
		return
	fi
	: >"$TURN_DIR/lock"
}

# The images of the release, uploaded as one file (deploy/README.md §5). Loaded here, inside the turn, because Yalfan's
# deploy ends with a `docker image prune`. Without the file they were loaded before, e.g. for a rollback.
load_images() {
	local archive=personalsite-$1.tar.gz
	[[ -f $archive ]] || return 0
	log "Loading the images of $1"
	gzip --test "$archive" || die "$archive is not complete; upload it again"
	docker load --input "$archive"
	rm "$archive"
}

# Value of KEY in .env (last line wins, like compose), without surrounding quotes; empty if missing.
env_value() {
	local value
	value=$(grep -E "^$1=" .env | tail -n 1 | cut -d= -f2- || true)
	# A .env saved on Windows has CRLF line ends.
	value=${value%$'\r'}
	value=${value%\"}
	value=${value#\"}
	printf '%s' "$value"
}

# Sets IMAGE_TAG in .env, so later `docker compose ps/logs/up` on the server (by hand, after a reboot) use the
# release that is running instead of failing on a missing variable.
save_image_tag() {
	if grep -qE '^IMAGE_TAG=' .env; then
		sed -i -E "s/^IMAGE_TAG=.*/IMAGE_TAG=$1/" .env
	else
		printf 'IMAGE_TAG=%s\n' "$1" >>.env
	fi
}

# Runs the new gateway once, beside the live one, before anything changes: compose stops here if Yalfan's network
# doesn't exist, and Caddy checks its config. The gateway believes X-Forwarded-For from PROXY_SUBNET only, so on a
# network with another range every visitor would look like one (a single login rate limit for all).
check_gateway() {
	local output
	# shellcheck disable=SC2016 # $PROXY_SUBNET is expanded by the container's shell, not this one
	if ! output=$(compose run --rm --no-deps -T "$GATEWAY" sh -c '
		ip route | grep -q "^$PROXY_SUBNET " || { echo "the proxy network does not have the subnet $PROXY_SUBNET"; exit 1; }
		caddy validate --config /etc/caddy/Caddyfile' 2>&1); then
		printf '%s\n' "$output" >&2
		die "the gateway can't run here; nothing was changed"
	fi
}

# The site answers inside the gateway, the way Yalfan's proxy asks for it (plain HTTP, the real hostname): the API's
# liveness and a real page from Next.js, which called the API to render it. Bodies are compared, because a request
# that matches no site gets an empty 200 or a redirect from Caddy, not an error.
check_inside() {
	local host=$1 body
	body=$(ask_gateway "$host" /health) && [[ $body == Healthy ]] ||
		die "the gateway does not reach the API (expected 'Healthy', got '${body:0:80}')"
	echo "ok  gateway → api        /health"
	body=$(ask_gateway "$host" /fa) && [[ $body == *'<html'*'lang="fa"'* ]] ||
		die "the gateway does not reach the front-end (/fa is not the Persian home page)"
	echo "ok  gateway → frontend   /fa"
}

ask_gateway() {
	compose exec -T "$GATEWAY" wget -q -T 10 -O - --header "Host: $1" "http://127.0.0.1:8080$2"
}

# The site answers over HTTPS through Yalfan's proxy, with a valid certificate. --resolve sends the request to this
# machine under the real hostname, so DNS and hairpin routing don't matter. Retries ≈ 1 minute.
check_public() {
	local host=$1 path
	local -a curl_opts=(--fail --silent --show-error --output /dev/null --max-time 5 --resolve "$host:443:127.0.0.1")
	# Local try-out only: Caddy signs *.localhost with its own CA, which curl doesn't trust.
	if [[ $host == *.localhost ]]; then
		curl_opts+=(--insecure)
	fi
	for path in /health /fa; do
		for _ in $(seq 1 12); do
			if curl "${curl_opts[@]}" "https://$host$path" 2>/dev/null; then
				echo "ok  https://$host$path"
				continue 2
			fi
			sleep 5
		done
		curl "${curl_opts[@]}" "https://$host$path" || true
		return 1
	done
}

# Removes this app's images except the release now running and the previous one (kept for a quick rollback).
# Nothing else on the host is touched: no `docker image prune`, which would also delete Yalfan's untagged images.
prune_images() {
	local keep_current=$1 keep_previous=$2 image repo ref
	for image in $(compose config --images | grep '/personalsite-'); do
		repo=${image%:*}
		for ref in $(docker image ls "$repo" --format '{{.Repository}}:{{.Tag}}'); do
			if [[ $ref != "$repo:$keep_current" && $ref != "$repo:$keep_previous" ]]; then
				docker image rm "$ref" >/dev/null && echo "removed $ref"
			fi
		done
	done
}

main() {
	local tag="" public=true arg
	for arg in "$@"; do
		case $arg in
		--before-public) public=false ;;
		-*) die "unknown option $arg" ;;
		*) tag=$arg ;;
		esac
	done
	# Release tags only (the release workflow's v* tags; rules.md §6 forbids "latest").
	[[ $tag =~ ^v[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.-]+)?$ ]] ||
		die "usage: deploy.sh vX.Y.Z [--before-public]"

	# The repository root: compose files, the gateway's config and .env live there.
	cd "$(dirname "${BASH_SOURCE[0]}")/../.."
	[[ -f .env ]] || die ".env is missing in $PWD (deploy/README.md §4)"

	local previous host
	previous=$(env_value IMAGE_TAG)
	host=$(env_value SITE_HOST)
	# The hostname becomes part of the gateway's config: letters, digits, dots and hyphens only.
	[[ $host =~ ^[A-Za-z0-9.-]+$ ]] || die "SITE_HOST in .env must be one hostname, e.g. mahdiazghandi.ir"
	[[ $(env_value SITE_NOINDEX) =~ ^(true|false)$ ]] ||
		die "SITE_NOINDEX in .env must be true (hidden from search engines) or false"
	# Both apps refuse to start with a shorter one: better to stop here, while the old release is still running.
	local secret
	secret=$(env_value REVALIDATE_SECRET)
	((${#secret} >= 32)) || die "REVALIDATE_SECRET in .env must have at least 32 characters (openssl rand -hex 32)"

	# Everything above only read. From here on the server changes, so nobody else may deploy.
	take_turn "personalsite deploy $tag"
	load_images "$tag"

	# Compose files and the gateway's config must belong to the same release as the images.
	log "Checking out $tag"
	if ! git diff --quiet || ! git diff --cached --quiet; then
		die "tracked files were changed on the server (git status); config belongs in .env, not in the repo"
	fi
	git rev-parse --quiet --verify "refs/tags/$tag" >/dev/null ||
		die "no tag $tag in this clone; push it from your PC first (deploy/README.md §5)"
	# Older releases bring their own Caddy on 80/443, which are Yalfan's here.
	git cat-file -e "refs/tags/$tag:$GATEWAY_CONFIG" 2>/dev/null ||
		die "$tag predates the gateway (ADR-029) and can't run on this server"
	# Until the migration below has passed, any exit puts the old files back: the running gateway mounts its config from
	# this folder, so a refused release left here would be what it reads after the server's next reboot.
	undo_checkout=$(git rev-parse HEAD)
	git -c advice.detachedHead=false checkout --quiet --detach "refs/tags/$tag"

	# The tag is passed in the environment for this run; .env is updated only once the new images are migrated.
	export IMAGE_TAG=$tag
	compose config --quiet

	log "Checking images, network and gateway config"
	local image missing=0
	for image in $(compose config --images); do
		docker image inspect "$image" >/dev/null 2>&1 || {
			echo "missing: $image"
			missing=1
		}
	done
	((missing == 0)) || die "load the missing images first (deploy/README.md §5)"
	check_gateway

	# Starts db if needed (depends_on), applies pending EF Core migrations with the new api image, creates the admin
	# account if the database has none (Admin__* in .env, P5-T2), then exits. A half-filled Admin__* stops here.
	log "Migrating the database"
	compose run --rm api --migrate
	undo_checkout=""

	# --wait: returns once every service reports healthy, fails if one turns unhealthy. The gateway is always
	# re-created: compose compares the service definition, not the mounted Caddyfile, and would keep the old config.
	log "Starting $tag"
	save_image_tag "$tag"
	compose up --detach --remove-orphans --wait --wait-timeout 180
	compose up --detach --no-deps --force-recreate --wait --wait-timeout 60 "$GATEWAY"

	log "Checking the site from inside the gateway"
	check_inside "$host"

	if [[ $public == true ]]; then
		log "Checking the site over HTTPS through Yalfan's proxy"
		if ! check_public "$host"; then
			[[ -n $previous && $previous != "$tag" ]] && echo "Rollback: deploy/scripts/deploy.sh $previous" >&2
			die "$tag runs and the gateway answers, but not over HTTPS: check PERSONAL_HOSTS in Yalfan's .env, its proxy's logs and DNS"
		fi
	else
		echo "HTTPS check skipped (--before-public): the site is not public until Yalfan's proxy and DNS know $host"
	fi

	# Deploying the running release again (e.g. after an .env change) says nothing about which older one to keep, and
	# an image removed here has to be uploaded again for a rollback.
	if [[ $previous != "$tag" ]]; then
		log "Removing old images"
		prune_images "$tag" "$previous"
	fi

	log "Deployed $tag"
	if [[ -n $previous && $previous != "$tag" ]]; then
		echo "Previous release: $previous (rollback: deploy/scripts/deploy.sh $previous)"
	fi
	finished=true
}

# `exit` sits on the same line as the call: bash has read this whole line before `git checkout` above replaces
# this file, so it never reads a mix of two versions of the script.
main "$@"; exit
