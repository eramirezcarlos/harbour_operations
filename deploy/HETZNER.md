# Deploying Harbour Ops on a Hetzner server

Any Hetzner Cloud server with 2 GB RAM or more works (CX22 or similar), Ubuntu 24.04.
Running, the three containers use about 150 MB of RAM (each is capped in `docker-compose.yml`) and about 1 GB of disk for images.
Building needs more for a few minutes: up to about 1.5 GB of RAM and 3 to 4 GB of disk for the .NET SDK and Node images.
On a small server, build one image at a time (`docker compose build api && docker compose build web`) and clean up afterwards with
`docker image prune -f && docker builder prune -f`.
Everything runs in Docker: PostgreSQL, the .NET API, and Caddy serving the Vue app with automatic HTTPS.

Steps 1 to 3 secure the server itself. Do them **before** you put anything on it: a new server
with a public IP is scanned by bots within minutes. See [SECURITY.md](../SECURITY.md) for why
each step matters and a checklist you can reuse for any app.

## 1. Create the server with an SSH key, not a password

In the Hetzner Cloud console, add your **public** SSH key (Security > SSH Keys) and select it
when you create the server. Hetzner then never emails you a root password.

If you don't have a key yet, on your own computer:

```bash
ssh-keygen -t ed25519 -C "you@laptop"      # set a passphrase when asked
cat ~/.ssh/id_ed25519.pub                  # this public half goes to Hetzner
```

Also create a **Hetzner Cloud Firewall** (Firewalls > Create) that allows inbound TCP 22, 80 and 443
only, and attach it to the server. It blocks traffic before it even reaches the machine, and,
unlike `ufw`, Docker can't bypass it (see step 3).

## 2. Create a normal user and lock down SSH

Log in once as root, create your own user, and give it your key:

```bash
ssh root@<server-ip>
adduser deploy                              # choose a strong password; used for sudo only
usermod -aG sudo deploy
rsync --archive --chown=deploy:deploy ~/.ssh /home/deploy
```

In a **second terminal**, check that `ssh deploy@<server-ip>` works and `sudo -v` accepts the password.
Only then turn off root login and passwords for SSH:

```bash
sudo tee /etc/ssh/sshd_config.d/99-hardening.conf <<'EOF'
PermitRootLogin no
PasswordAuthentication no
KbdInteractiveAuthentication no
PubkeyAuthentication yes
MaxAuthTries 3
AllowUsers deploy
EOF
sudo sshd -t && sudo systemctl restart ssh
```

Keep the first terminal open until you've confirmed you can still log in as `deploy` in a new one.

## 3. Firewall, automatic security updates, and ban brute-forcers

```bash
sudo apt update && sudo apt -y upgrade
sudo apt -y install ufw fail2ban unattended-upgrades

# Firewall: SSH, HTTP and HTTPS only
sudo ufw default deny incoming
sudo ufw default allow outgoing
sudo ufw allow OpenSSH && sudo ufw allow 80/tcp && sudo ufw allow 443/tcp
sudo ufw enable

# Install security updates automatically every day
sudo dpkg-reconfigure -plow unattended-upgrades

# Ban IPs that keep failing SSH logins (the default jail protects sshd)
sudo systemctl enable --now fail2ban
```

> **Docker and ufw:** a port published by Docker (`ports:` in docker-compose) is opened in the
> kernel firewall directly and **skips ufw rules**. That is why only Caddy publishes ports here, and
> why PostgreSQL and the API have no `ports:` at all. Never add `ports: "5432:5432"` to the
> database on a server. The Hetzner Cloud Firewall from step 1 is not affected by this.

## 4. Point a domain at the server (recommended)

Create an `A` record such as `harbour.yourdomain.com` pointing to the server's IPv4 address.
Without a domain you can still use `http://<server-ip>`, but there is no HTTPS, so the login
password would travel unencrypted. Use a domain if you plan to log in.

## 5. Install Docker

```bash
curl -fsSL https://get.docker.com | sh
sudo usermod -aG docker deploy     # log out and back in afterwards
```

Membership of the `docker` group is effectively root access. Only give it to the deploy user.

If the server already runs another site on ports 80/443 (for example Apache or Nginx), see "Existing nginx on the server" below.

## 6. Get the code and configure

```bash
# Keep each site in /var/www, owned by the deploy user (not root)
sudo mkdir -p /var/www/harbour-ops && sudo chown deploy:deploy /var/www/harbour-ops
git clone https://github.com/eramirezcarlos/harbour_operations.git /var/www/harbour-ops
cd /var/www/harbour-ops
cp .env.example .env
chmod 600 .env                          # only your user can read the secrets
openssl rand -base64 32                 # use the output as POSTGRES_PASSWORD
nano .env
#   POSTGRES_PASSWORD=<the random value>
#   DOMAIN=harbour.yourdomain.com      (or :80 for plain HTTP on the IP)
#   ADMIN_USERNAME=<pick a name>
```

If the repository is private, the server needs read access: add a read-only
[deploy key](https://docs.github.com/en/authentication/connecting-to-github-with-ssh/managing-deploy-keys)
instead of putting your personal GitHub credentials on the server.

Create the admin password hash. You type the password (12+ characters, ideally from a password
manager); only the hash is printed, and only the hash goes into `.env`:

```bash
docker compose build api
read -rs -p 'Admin password: ' PW; echo          # typing is hidden
HASH=$(printf '%s\n' "$PW" | docker compose run --rm --no-deps -T api hash-password 2>/dev/null); unset PW
if [ "${HASH:0:6}" = "AQAAAA" ]; then
  sed -i "s|^ADMIN_PASSWORD_HASH=.*|ADMIN_PASSWORD_HASH=$HASH|" .env && docker compose up -d --force-recreate api && echo "Admin password set."
else
  echo "ERROR: no hash was created (password shorter than 12 characters?). .env was not changed."
fi
```

If login still fails, check what the API actually got, and test without the browser:

```bash
docker compose exec api printenv | grep Admin__ | cut -c1-40
docker compose logs api --since 15m | grep -iE "login|admin"
```

Without `ADMIN_PASSWORD_HASH` the site still runs, read-only.

## 7. Start it

```bash
docker compose up -d --build
docker compose ps
docker compose logs -f api
```

Open `https://harbour.yourdomain.com`. Caddy requests the TLS certificate on first start.
The API applies database migrations and loads demo data automatically.

Check the security headers with `curl -I https://harbour.yourdomain.com` or at
[securityheaders.com](https://securityheaders.com).

## 8. Automatic deploys from GitHub (optional)

The CI workflow deploys on every push to `main` after the tests pass, once these repository secrets exist
(GitHub > Settings > Secrets and variables > Actions):

| Secret | Value |
| --- | --- |
| `HETZNER_HOST` | Server IP or hostname |
| `HETZNER_USER` | `deploy` (never `root`) |
| `HETZNER_SSH_KEY` | Private key of a key pair made only for GitHub (below) |
| `HETZNER_HOST_FINGERPRINT` | The server's SSH host key fingerprint (below). Stops the key being sent to an impostor server. |

Create a dedicated key for GitHub, not your personal one, so you can revoke it on its own:

```bash
# On your computer
ssh-keygen -t ed25519 -f harbour_deploy -C "github-deploy" -N ""
ssh-copy-id -i harbour_deploy.pub deploy@<server-ip>
# paste the contents of harbour_deploy (private key) into HETZNER_SSH_KEY, then delete the local file

# The fingerprint, run on the server
ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub | cut -d ' ' -f2
```

## Backups

```bash
docker compose exec db pg_dump -U harbour harbourops | gzip > backup-$(date +%F).sql.gz
```

Copy backups **off the server** (for example to a Hetzner Storage Box) and test a restore now and then.
A backup on the same disk disappears with the server. Turn on Hetzner's server backups too.

## Keeping it secure

- Dependabot opens pull requests for outdated or vulnerable packages and base images; merge them.
- CI fails if a NuGet or npm package has a known high-severity vulnerability.
- Rebuild regularly so the base images get security patches: `docker compose build --pull && docker compose up -d`.
- Watch for failed logins: `docker compose logs api | grep "Failed login"` and `sudo fail2ban-client status sshd`.

## Existing nginx on the server (sharing 80/443 with another site)

If nginx already serves another site on ports 80/443, Caddy can't have those ports. Instead nginx
handles HTTPS for Harbour Ops too and forwards its traffic to Caddy on `127.0.0.1:8081`:

```
visitor ─HTTPS─▶ nginx :443 ─▶ 127.0.0.1:8081 Caddy ─▶ API ─▶ PostgreSQL
```

1. Add to `.env`, so every `docker compose` command uses `docker-compose.nginx.yml`:

   ```bash
   COMPOSE_FILE=docker-compose.yml:docker-compose.nginx.yml
   DOMAIN=:80
   ```

   Check the port is free first: `sudo ss -tlnp | grep 8081` should print nothing. If it's taken,
   set `HARBOUR_PORT=<another port>` in `.env` and use the same port in the nginx file.

2. Start the containers (`docker compose up -d --build`), then check `curl -I http://127.0.0.1:8081` answers.

3. Add the nginx site from [`deploy/nginx/harbour-ops.conf`](nginx/harbour-ops.conf) (change `server_name`
   to your domain) and get a certificate:

   ```bash
   sudo cp deploy/nginx/harbour-ops.conf /etc/nginx/sites-available/harbour-ops
   sudo ln -s /etc/nginx/sites-available/harbour-ops /etc/nginx/sites-enabled/harbour-ops
   sudo nginx -t && sudo systemctl reload nginx
   sudo apt install -y certbot python3-certbot-nginx
   sudo certbot --nginx -d harbour-ops.yourdomain.com --redirect
   ```

Why it's safe: the app is published on `127.0.0.1` only. Docker-published ports skip `ufw`, so
`"8081:80"` without the `127.0.0.1:` would open the app to the internet, bypassing nginx and HTTPS.
nginx passes the visitor's IP and `https` on to the app, so rate limiting works per visitor and the
login cookie is marked Secure. Caddy still adds the security headers.
