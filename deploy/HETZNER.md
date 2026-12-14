# Deploying Harbour Ops on a Hetzner server

Any Hetzner Cloud server with 2 GB RAM or more works (CX22 or similar), Ubuntu 24.04.
Everything runs in Docker: PostgreSQL, the .NET API, and Caddy serving the Vue app with automatic HTTPS.

## 1. Point a domain at the server (recommended)

Create an `A` record such as `harbour.yourdomain.com` pointing to the server's IPv4 address.
Without a domain you can still use `http://<server-ip>`, but there is no HTTPS.

## 2. Install Docker on the server

```bash
ssh root@<server-ip>
curl -fsSL https://get.docker.com | sh
```

If the server already runs another site on ports 80/443 (for example Apache or Nginx), see "Sharing the server" below.

## 3. Get the code and configure

```bash
git clone https://github.com/eramirezcarlos/harbour_operations.git ~/harbour-ops
cd ~/harbour-ops
cp .env.example .env
nano .env
#   POSTGRES_PASSWORD=<a long random password>
#   DOMAIN=harbour.yourdomain.com      (or :80 for plain HTTP on the IP)
```

## 4. Start it

```bash
docker compose up -d --build
docker compose ps
docker compose logs -f api
```

Open `https://harbour.yourdomain.com`. Caddy requests the TLS certificate on first start.
The API applies database migrations and loads demo data automatically.

## 5. Firewall

In the Hetzner Cloud console, or with `ufw`, allow only 22, 80 and 443:

```bash
ufw allow OpenSSH && ufw allow 80 && ufw allow 443 && ufw enable
```

PostgreSQL is not exposed outside Docker.

## 6. Automatic deploys from GitHub (optional)

The CI workflow deploys on every push to `main` after the tests pass, once these repository secrets exist
(GitHub > Settings > Secrets and variables > Actions):

| Secret | Value |
| --- | --- |
| `HETZNER_HOST` | Server IP or hostname |
| `HETZNER_USER` | SSH user, e.g. `root` or a deploy user in the `docker` group |
| `HETZNER_SSH_KEY` | Private key whose public key is in that user's `~/.ssh/authorized_keys` |

Create a dedicated key for this, not your personal one:

```bash
ssh-keygen -t ed25519 -f harbour_deploy -C "github-deploy"
ssh-copy-id -i harbour_deploy.pub root@<server-ip>
# paste the contents of harbour_deploy (private key) into HETZNER_SSH_KEY
```

## Backups

```bash
docker compose exec db pg_dump -U harbour harbourops > backup-$(date +%F).sql
```

## Sharing the server with an existing site

If Nginx or Apache already owns ports 80/443, change the `web` service ports in `docker-compose.yml` to
`"8081:80"` and remove the 443 mapping, set `DOMAIN=:80`, and add a reverse proxy in your existing web server
from `harbour.yourdomain.com` to `http://127.0.0.1:8081`. Your existing server keeps handling HTTPS.
