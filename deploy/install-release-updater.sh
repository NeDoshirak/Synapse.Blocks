#!/usr/bin/env bash
set -Eeuo pipefail

if [[ ! -f /opt/synapse-blocks/.env ]]; then
  echo "Create /opt/synapse-blocks/.env before installing the updater." >&2
  exit 1
fi

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

install -d -m 0755 /opt/synapse-blocks
install -m 0644 "$repo_root/docker-compose.prod.yml" /opt/synapse-blocks/docker-compose.prod.yml
install -m 0755 "$repo_root/deploy/update-release.sh" /opt/synapse-blocks/update-release.sh
install -m 0644 "$repo_root/deploy/systemd/synapse-release-update.service" /etc/systemd/system/synapse-release-update.service
install -m 0644 "$repo_root/deploy/systemd/synapse-release-update.timer" /etc/systemd/system/synapse-release-update.timer

systemctl daemon-reload
systemctl enable --now synapse-release-update.timer

echo "Release updater installed. Start the first deployment with:"
echo "  systemctl start synapse-release-update.service"
