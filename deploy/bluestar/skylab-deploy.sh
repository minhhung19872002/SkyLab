#!/bin/sh
# Deploy SkyLab on the shared BlueStar VM (14.225.83.93) to a pushed commit — CD step of
# .github/workflows/cd-bluestar.yml. Installed on the VM as ~/apps/skylab-deploy.sh: a COPY, so a commit
# cannot change what the deploy key runs. After editing this file, copy it again:
#   scp deploy/bluestar/skylab-deploy.sh hung@14.225.83.93:apps/skylab-deploy.sh
# The GitHub Actions key is pinned to it in ~/.ssh/authorized_keys:
#   restrict,command="/home/hung/apps/skylab-deploy.sh" ssh-ed25519 ... github-actions-deploy-skylab
# so "<sha> pull" arrives in SSH_ORIGINAL_COMMAND, and two lines on stdin: GHCR user, then a token that can
# read the packages (the job's GITHUB_TOKEN).
# Images are built on GitHub Actions; this VM only pulls them (never build here: shared, 11 GB, no swap).
# Manual run / rollback to an already built commit:  ~/apps/skylab-deploy.sh <full sha> pull  (then type
# user + token), or with images already present locally:  ~/apps/skylab-deploy.sh <full sha> local
set -eu
set -f
[ $# -gt 0 ] || set -- ${SSH_ORIGINAL_COMMAND:-}
set +f
rev="${1:-}"
mode="${2:-}"
usage() { echo "usage: skylab-deploy.sh <git sha> pull|local" >&2; exit 2; }
case "$rev" in *[!0-9a-f]* | "") usage ;; esac
[ "${#rev}" -eq 40 ] || usage
case "$mode" in pull | local) ;; *) usage ;; esac
registry=ghcr.io/minhhung19872002
app="$HOME/SkyLab"
exec 9> "$HOME/apps/skylab.lock"
flock 9
log=$(mktemp)
ghcr=$(mktemp -d) # throwaway docker config for the GHCR login; ~/.docker belongs to every app on the VM
trap 'rm -rf "$log" "$ghcr"' EXIT
# Show the tail of a step's output; a failing step stops the deploy with its log (sh has no pipefail).
step() { echo "==> $*"; if ! "$@" > "$log" 2>&1; then tail -40 "$log"; echo "FAILED: $*" >&2; exit 1; fi; grep -vE "^#|^ *$" "$log" | tail -5; }
dc() { docker compose --env-file deploy/bluestar/.env -f deploy/bluestar/docker-compose.yml "$@"; }

cd "$app"
step git fetch -q origin main
step git checkout -q -f -B main "$rev"

# GHCR name -> the tag compose uses, so the compose file never changes per deploy.
images="skylab-backend:skylab/backend skylab-db-migrator:skylab/db-migrator skylab-frontend-bluestar:skylab/frontend"
if [ "$mode" = pull ]; then
  IFS= read -r ghcr_user && IFS= read -r ghcr_token || { echo "FAILED: pull needs '<user>' and '<token>' on stdin" >&2; exit 1; }
  printf '%s' "$ghcr_token" | docker --config "$ghcr" login ghcr.io -u "$ghcr_user" --password-stdin > "$log" 2>&1 \
    || { tail -5 "$log"; echo "FAILED: docker login ghcr.io" >&2; exit 1; }
  for pair in $images; do
    step docker --config "$ghcr" pull -q "$registry/${pair%%:*}:$rev"
  done
fi
for pair in $images; do
  docker tag "$registry/${pair%%:*}:$rev" "${pair#*:}:current"
  docker rmi "$registry/${pair%%:*}:$rev" > /dev/null || true # drops the GHCR tag only
done

# Snapshot before migrations touch the schema (only once the DB exists).
mkdir -p "$HOME/backups/skylab"
if [ -n "$(dc ps -q skylab-postgres)" ]; then
  dump="$HOME/backups/skylab/predeploy-$(date -u +%Y%m%d%H%M%S)-$(echo "$rev" | cut -c1-8).sql.gz"
  echo "==> backup $dump"
  dc exec -T skylab-postgres pg_dump -U postgres SkyLab | gzip > "$dump"
  ls -1t "$HOME"/backups/skylab/predeploy-*.sql.gz | tail -n +11 | xargs -r rm -f # keep the last 10
fi

step dc up -d --wait --wait-timeout 300 skylab-postgres skylab-redis
step dc run --rm --no-deps skylab-db-migrator
step dc up -d --no-build --wait --wait-timeout 600 --remove-orphans

echo "$rev" > "$HOME/apps/skylab.REVISION"
docker image prune -f --filter "label=org.opencontainers.image.source=https://github.com/minhhung19872002/SkyLab" > /dev/null || true
dc ps --format "table {{.Name}}\t{{.Status}}"
echo "Deployed $rev"
