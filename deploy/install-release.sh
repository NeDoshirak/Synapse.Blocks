#!/usr/bin/env bash
set -Eeuo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

getent group docker >/dev/null || {
  echo "Docker is not installed or the docker group is missing." >&2
  exit 1
}

install -d -o root -g docker -m 0750 /opt/synapse-blocks
install -o root -g docker -m 0640 "$repo_root/docker-compose.prod.yml" /opt/synapse-blocks/docker-compose.prod.yml
install -o root -g docker -m 0750 "$repo_root/deploy/update-release.sh" /opt/synapse-blocks/update-release.sh

if [[ -f /opt/synapse-blocks/.env ]]; then
  chown root:docker /opt/synapse-blocks/.env
  chmod 0640 /opt/synapse-blocks/.env
else
  echo "Create /opt/synapse-blocks/.env before deploying." >&2
fi

echo "Installed production Compose and the fixed release deployment command."
