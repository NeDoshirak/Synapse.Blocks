#!/usr/bin/env bash
# Build the complete stack, exercise it via the gateway and discard the test data.
set -euo pipefail
cd "$(dirname "$0")/.."
run_dir=$(mktemp -d)
run_suffix=$(basename "$run_dir" | tr '[:upper:]' '[:lower:]' | tr -cd 'a-z0-9')
project="synapse-ci-$run_suffix"
export WEB_PORT=${TEST_WEB_PORT:-18980} API_PORT=${TEST_API_PORT:-18981}
export WEB_BIND_ADDRESS=127.0.0.1 API_BIND_ADDRESS=127.0.0.1
export PUBLIC_ORIGIN="http://127.0.0.1:$WEB_PORT" COOKIE_SECURE=false
export POSTGRES_DB=synapse_test POSTGRES_USER=synapse_test
export POSTGRES_PASSWORD=$(openssl rand -hex 24)
export BOOTSTRAP_ADMIN_EMAIL=smoke@example.test
export BOOTSTRAP_ADMIN_PASSWORD="Aa1!$(openssl rand -hex 24)"
compose=(docker compose --env-file /dev/null -f docker-compose.yml -p "$project")
cleanup() {
  "${compose[@]}" down --volumes --remove-orphans --rmi local >/dev/null
  rmdir "$run_dir"
}
trap cleanup EXIT
printf '\n[1/3] Build application images\n'
"${compose[@]}" build
printf '\n[2/3] Deploy disposable PostgreSQL and services\n'
"${compose[@]}" up -d --no-build --wait --wait-timeout 150
curl --fail --silent --show-error --retry 40 --retry-delay 2 --retry-all-errors --max-time 5 "$PUBLIC_ORIGIN/health/ready"
printf '\n'
"${compose[@]}" ps --format 'table {{.Service}}\t{{.Status}}'
printf '\n[3/3] Exercise student and teacher flow via gateway\n'
python3 tests/smoke/evaluation.py "$PUBLIC_ORIGIN"
# Keep exactly the locally verified images for the tag-only release job.
if [[ -n "${RELEASE_IMAGE_PREFIX:-}" ]]; then
  : "${RELEASE_IMAGE_TAG:?Set an immutable build revision}"
  for service in evaluator api teacher student gateway; do
    docker tag "$project-$service" "$RELEASE_IMAGE_PREFIX/$service:$RELEASE_IMAGE_TAG"
  done
fi
printf 'PASS: full stack and persisted evaluation verified\n'
