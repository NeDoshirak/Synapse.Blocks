#!/usr/bin/env bash
set -Eeuo pipefail

cd /opt/synapse-blocks

# Pull only application images; database image upgrades remain deliberate.
docker compose -f docker-compose.prod.yml pull api teacher student gateway
docker compose -f docker-compose.prod.yml up -d --remove-orphans

web_port="$(sed -n 's/^WEB_PORT=//p' .env | tail -n 1)"
web_port="${web_port:-8080}"
curl --fail --silent --show-error --retry 10 --retry-connrefused --retry-delay 3 \
  "http://127.0.0.1:${web_port}/health/ready"
