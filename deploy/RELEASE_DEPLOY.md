# Build and deploy on the Proxmox VM

The `release` workflow runs on the GitHub Actions runner installed on the VM. When a PR is merged into `release`, the workflow checks out the branch on that VM, runs `docker compose up --build -d`, and checks `/health/ready`. No GHCR, registry token, inbound SSH port, or router port-forward is used. The VM only needs outbound HTTPS access to GitHub and Docker image registries.

## Prepare the VM once

1. Create `/opt/synapse-blocks/.env` with the Compose settings and secrets. Keep it outside the repository and make it readable only by root. Required values are `POSTGRES_PASSWORD`, `BOOTSTRAP_ADMIN_EMAIL`, `BOOTSTRAP_ADMIN_PASSWORD`, and `PUBLIC_ORIGIN`. For initial LAN access, use `COOKIE_SECURE=false`, `PUBLIC_ORIGIN=http://192.168.0.26:8080`, and `WEB_BIND_ADDRESS=0.0.0.0`. Change to HTTPS values after setting up TLS.
2. Create a dedicated runner account and grant it Docker access:

   ```bash
   sudo useradd --create-home --shell /bin/bash github-runner
   sudo usermod -aG docker github-runner
   sudo chown root:github-runner /opt/synapse-blocks
   sudo chmod 0750 /opt/synapse-blocks
   sudo chown root:github-runner /opt/synapse-blocks/.env
   sudo chmod 0640 /opt/synapse-blocks/.env
   ```

3. On GitHub, open **Repository → Settings → Actions → Runners → New self-hosted runner**. Select **Linux** and **x64**. Follow the displayed download and configuration commands while signed in as `github-runner` on the VM. Install the runner as a service and start it so it reconnects to GitHub after VM restarts.

   ```bash
   sudo -iu github-runner
   ```

   After entering the generated runner directory and completing GitHub's commands, install and start the service with the provided `svc.sh` commands. The registration token is temporary; use the token shown by GitHub at setup time.

## Security

This repository is public, so the deployment workflow intentionally runs only on pushes to `release`; it does not run on untrusted pull requests. Protect the `release` branch so only reviewed, trusted changes can be merged. Anyone able to push a workflow change to `release` can execute commands on the VM through its runner.
