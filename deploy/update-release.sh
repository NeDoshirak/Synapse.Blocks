#!/usr/bin/env bash
set -Eeuo pipefail

cd /opt/synapse-blocks

# Pull only application images; database image upgrades remain deliberate.
docker compose -f docker-compose.prod.yml pull api teacher student gateway
docker compose -f docker-compose.prod.yml up -d --remove-orphans
