# Build and deploy release images

Every push to `release` builds four images on a GitHub-hosted runner and publishes them to GHCR. After all four builds succeed, GitHub Actions connects to the VM over SSH and invokes a fixed deployment command. A merged PR to `release` creates the push event and deploys automatically. Pull requests that have not been merged do not restart production.

The SSH connection requires the VM to be reachable from GitHub Actions. Do not use password-based SSH for the public port. The deployment key is restricted to one server-side script, which pulls the images, runs Compose, and checks `/health/ready`.

## Prepare the VM once

1. Create `/opt/synapse-blocks/.env` on the VM. Required values are `POSTGRES_PASSWORD`, `BOOTSTRAP_ADMIN_EMAIL`, `BOOTSTRAP_ADMIN_PASSWORD`, and `PUBLIC_ORIGIN`. For a LAN-only first launch, use `COOKIE_SECURE=false` and `PUBLIC_ORIGIN=http://192.168.0.26:8080`; switch to `COOKIE_SECURE=true` and the HTTPS domain after TLS is configured.
2. From a checkout of the `release` branch, install the production Compose file and deployment script:

   ```bash
   sudo bash deploy/install-release.sh
   ```

3. Create the dedicated deployment user and its SSH folder:

   ```bash
   sudo useradd --create-home --shell /bin/bash synapse-deploy
   sudo usermod -aG docker synapse-deploy
   sudo install -d -o synapse-deploy -g synapse-deploy -m 0700 /home/synapse-deploy/.ssh
   ```

4. Generate a dedicated SSH key on your Mac. Leave its passphrase empty so GitHub Actions can use it:

   ```bash
   ssh-keygen -t ed25519 -C github-actions-release -f ~/.ssh/synapse-release-deploy
   ```

   Add the contents of `~/.ssh/synapse-release-deploy.pub` to `/home/synapse-deploy/.ssh/authorized_keys` on the VM, prefixed with this restriction:

   ```text
   command="/opt/synapse-blocks/update-release.sh",no-port-forwarding,no-agent-forwarding,no-X11-forwarding,no-pty ssh-ed25519 <public-key> github-actions-release
   ```

   Then set its permissions:

   ```bash
   sudo chown synapse-deploy:synapse-deploy /home/synapse-deploy/.ssh/authorized_keys
   sudo chmod 0600 /home/synapse-deploy/.ssh/authorized_keys
   ```

5. If the GHCR packages are private, sign in as the deployment user with a classic GitHub token that has only `read:packages`:

   ```bash
   read -rsp 'GitHub read:packages token: ' GHCR_TOKEN; echo
   printf '%s' "$GHCR_TOKEN" | sudo -u synapse-deploy docker login ghcr.io -u NeDoshirak --password-stdin
   unset GHCR_TOKEN
   ```

6. Forward an external TCP port on your router, for example `2222`, to `192.168.0.26:22`. Keep SSH key authentication enabled and disable password authentication before exposing the port. If your ISP uses CGNAT, router port forwarding will not make the VM reachable from GitHub Actions.

## Add GitHub Actions secrets

In the GitHub repository, open **Settings → Secrets and variables → Actions** and add:

- `DEPLOY_HOST` — your public IP address or domain.
- `DEPLOY_PORT` — forwarded external SSH port, for example `2222`.
- `DEPLOY_USER` — `synapse-deploy`.
- `DEPLOY_SSH_KEY` — the private key from `~/.ssh/synapse-release-deploy`.
- `DEPLOY_KNOWN_HOSTS` — the VM's SSH host key, in the form `github-deploy ssh-ed25519 <host-public-key>`. Obtain the public key from the VM with `sudo cat /etc/ssh/ssh_host_ed25519_key.pub`.

Also add the repository variable `DEPLOY_ENABLED` with value `true` only after the router forwarding and SSH secrets are ready. Until then, pushes still build and publish the images but skip the deploy job.

After that variable and the secrets are set, the next push or merged PR to `release` deploys the images. To deploy the current release immediately, push a small change to `release` or rerun a push-triggered workflow; manual runs only publish images.
