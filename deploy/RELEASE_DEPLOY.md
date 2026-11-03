# Deploying release images to a server

The `release` GitHub Actions workflow builds the API, teacher UI, student app, and gateway images, then pushes them to GHCR with the mutable `release` tag and an immutable commit SHA tag.

The VM uses a systemd timer to check GHCR every five minutes and restart the Compose services when their image changes. The VM only makes outbound HTTPS connections, so no public SSH access is needed. The PostgreSQL image is deliberately not pulled by the updater.

## One-time setup on the VM

After the images have been published successfully at least once:

1. Create `/opt/synapse-blocks/.env` with production values. Keep this file on the server only and set permissions to `600`. Required values are `POSTGRES_PASSWORD`, `BOOTSTRAP_ADMIN_EMAIL`, `BOOTSTRAP_ADMIN_PASSWORD`, and `PUBLIC_ORIGIN`. Set `COOKIE_SECURE=true` and use an HTTPS `PUBLIC_ORIGIN` when TLS is configured. During a temporary LAN-only HTTP setup, use `COOKIE_SECURE=false` and `PUBLIC_ORIGIN=http://<server-ip>:8080`.
2. GHCR packages are private by default. Either make all four packages public in their GitHub package settings, or sign in on the VM with a classic GitHub token that has only `read:packages`:

   ```bash
   read -rsp 'GitHub read:packages token: ' GHCR_TOKEN; echo
   printf '%s' "$GHCR_TOKEN" | sudo docker login ghcr.io -u NeDoshirak --password-stdin
   unset GHCR_TOKEN
   ```

   The token is not echoed or placed in shell history. Docker stores the login for root, which is the account used by the systemd updater.

3. From the checked-out `release` branch, install the updater as root:

   ```bash
   sudo bash deploy/install-release-updater.sh
   ```

4. Start the initial deployment and check its output:

   ```bash
   sudo systemctl start synapse-release-update.service
   sudo systemctl status synapse-release-update.service --no-pager
   ```

The timer runs at boot and every five minutes. To view update logs:

```bash
sudo journalctl -u synapse-release-update.service -n 100 --no-pager
```
