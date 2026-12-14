# Security

This file explains how Harbour Ops is protected and why, and ends with a checklist you can
reuse for any web app you deploy.

The idea behind all of it is **defense in depth**: no single protection is perfect, so there are
several layers. An attacker who gets past one still hits the next.

```
Internet ─▶ Hetzner Cloud Firewall ─▶ ufw + fail2ban ─▶ Caddy (HTTPS, headers, size limit)
         ─▶ API (login, deny-by-default, rate limits, validation) ─▶ PostgreSQL (not exposed)
```

## What this app does, and why

### Who can change data

| Protection | Where | Why |
| --- | --- | --- |
| Anyone can **read**; only the admin can **create or complete** anything | `Program.cs`, controllers | The demo stays explorable for visitors, but nobody can vandalize it. |
| **Deny by default**: every endpoint needs the Admin role unless marked `[AllowAnonymous]` | `SetFallbackPolicy` in `Program.cs` | If someone adds an endpoint and forgets to protect it, it is locked, not open. |
| The admin password is stored only as a **salted PBKDF2 hash** in `.env` | `Auth/AdminAuthenticator.cs` | If `.env` leaks, the password still isn't readable. |
| Wrong username and wrong password give the **same message**, and checks take the same time | `AdminAuthenticator`, `AuthController` | Attackers can't find out which usernames exist. |
| **5 login attempts per minute** per IP, 300 requests per minute overall | `AddRateLimiter` in `Program.cs` | Makes password guessing impractically slow; limits floods. |
| Failed logins are **logged** with the IP (never the password) | `AuthController` | You can see an attack happening. |

### The login cookie

The browser keeps the login in a cookie with three flags:

- **HttpOnly**: JavaScript can't read it, so even an XSS bug can't steal the session. (Storing a token
  in `localStorage` would be readable by any script on the page.)
- **Secure** (on HTTPS): it's never sent over plain HTTP.
- **SameSite=Strict**: the browser never attaches it to requests that start on another site. That
  blocks **CSRF**, where a malicious page makes your browser submit a form to this app while you're logged in.

The keys that encrypt the cookie live on a Docker volume (`dpkeys`), so a restart doesn't log you out.

### What the server reveals

- **Swagger only in Development.** It's a map of every endpoint. Useful to you, and equally to an attacker.
- **No error details** in production: a crash returns "Unexpected error"; the stack trace only goes to the logs.
- Caddy removes the `Server` header, so the software version isn't advertised.

### Browser security headers (`frontend/Caddyfile`)

| Header | What it stops |
| --- | --- |
| `Content-Security-Policy` | Only scripts, styles and requests from this site are allowed. An injected `<script>` won't run (XSS). |
| `Strict-Transport-Security` | After one visit the browser refuses plain HTTP for a year (stops downgrade attacks). |
| `X-Frame-Options: DENY`, `frame-ancestors 'none'` | Other sites can't show this one in an invisible frame and trick clicks (clickjacking). |
| `X-Content-Type-Options: nosniff` | The browser won't treat an uploaded text file as a script. |
| `Referrer-Policy` | Full URLs aren't leaked to other sites. |
| `Permissions-Policy` | Camera, microphone, location and payments are switched off. |

Caddy also rejects request bodies over 1 MB, and the API validates lengths and ranges on every input.

### Containers (`docker-compose.yml`, Dockerfiles)

- **Only Caddy publishes ports.** PostgreSQL and the API are reachable only inside the Docker network.
- The API runs as a **non-root user**, with a **read-only filesystem** and **no Linux capabilities**.
  If someone found a bug that let them run code, they couldn't modify the app or escalate easily.
- `no-new-privileges` on every container; log files are size-capped so they can't fill the disk.
- Secrets come from `.env` on the server (`chmod 600`), which `.gitignore` keeps out of Git, along with key files.

### Pipeline (`.github/workflows/ci.yml`, `.github/dependabot.yml`)

- The workflow token is **read-only** (`permissions: contents: read`).
- CI **fails on dependencies with known vulnerabilities** (`npm audit`, `dotnet list package --vulnerable`).
- **Dependabot** opens pull requests for package, GitHub Action and base image updates every week.
- Deploys use a **dedicated SSH key** for a **non-root user**, and check the server's **host fingerprint**.

### The server (`deploy/HETZNER.md`)

SSH keys only (no passwords, no root login), Hetzner Cloud Firewall plus `ufw`, `fail2ban`,
automatic security updates, and off-server backups.

### Known limits

- One shared admin account. For a real product: per-user accounts (ASP.NET Core Identity),
  roles per company, and two-factor login.
- The database user owns the database. A stricter setup uses a separate user with only the
  permissions the app needs, and a different one for migrations.

## Reusable checklist for deploying any web app

Copy this into your next project and tick it off.

**Server**
- [ ] Log in with SSH keys only; root login and password login disabled
- [ ] Work as a normal user with `sudo`, not as root
- [ ] Cloud firewall + host firewall: only 22, 80, 443 open
- [ ] Nothing else (database, admin panels, app ports) published to the internet; remember Docker bypasses `ufw`
- [ ] Automatic security updates on; `fail2ban` (or similar) on SSH
- [ ] Backups copied off the server, and a restore tested

**Secrets**
- [ ] No secrets in Git: `.env` and key files in `.gitignore`; check `git log` before making a repo public
- [ ] Long random passwords (`openssl rand -base64 32`); a password manager for your own
- [ ] Passwords stored only as slow salted hashes (bcrypt, PBKDF2, Argon2)
- [ ] CI secrets in GitHub Actions secrets; dedicated deploy keys, one per purpose, easy to revoke
- [ ] If a secret ever leaks: rotate it immediately. Deleting the commit isn't enough

**App**
- [ ] HTTPS everywhere (Caddy or Let's Encrypt make it free and automatic)
- [ ] Authentication on everything that changes data, deny by default
- [ ] Session cookies `HttpOnly`, `Secure`, `SameSite`; no tokens in `localStorage`
- [ ] Rate limits on login and on the API as a whole
- [ ] Validate every input on the server (the UI's checks are only a convenience)
- [ ] Parameterized queries or an ORM, never SQL built from strings
- [ ] No stack traces or debug tools (Swagger, phpMyAdmin, debug mode) in production
- [ ] Security headers: CSP, HSTS, frame-ancestors, nosniff, Referrer-Policy

**Containers**
- [ ] Run as non-root; read-only filesystem where possible; drop capabilities
- [ ] Use official, current base images and rebuild regularly to pick up patches

**Ongoing**
- [ ] Dependabot (or Renovate) on; CI fails on known-vulnerable dependencies
- [ ] Logs for failed logins and errors, and look at them now and then
- [ ] Least privilege everywhere: CI tokens, database users, deploy users

## Reporting a problem

If you find a security issue in this project, please open a private
[security advisory](https://github.com/eramirezcarlos/harbour_operations/security/advisories/new)
rather than a public issue.
