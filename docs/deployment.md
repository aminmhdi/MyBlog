# Deployment and operations

How the live site, https://aminmohammadi.com, is hosted, deployed and repaired. State as of 2026-12-28.

This repository is public. Never add passwords, private keys or the server's IP address to it.

## Overview

```
Visitor -> Cloudflare (DNS + proxy) -> EC2 server: Caddy (HTTPS) -> web (.NET 10) -> SQL Server
GitHub push to main -> Actions: tests -> SSH to the server -> git pull + docker compose up
```

| Part | Where |
|---|---|
| Server | One AWS EC2 instance, Ubuntu 24.04, x86-64, region `eu-north-1` (Stockholm) |
| Login | User `ubuntu`, SSH key only. The repository owner holds the private key; AWS can't issue it again |
| App folder | `/opt/myblog`, a clone of this repository |
| Settings and passwords | `/opt/myblog/.env`, on the server only |
| Containers | `web`, `sqlserver` (Express), `caddy`, `backup`, defined in [docker-compose.yml](../docker-compose.yml) |
| Data | Docker volumes `myblog_sqldata`, `myblog_uploads`, `myblog_dpkeys`, `myblog_caddy_data`, `myblog_caddy_config` |
| Firewall | EC2 security group: ports 22, 80 and 443 |
| DNS | Cloudflare |

There is one server and no failover. Run only one `web` container: uploads are stored on local disk and migrations run at startup.

## Rules that prevent outages

- **Always pass `-f docker-compose.yml` on the server.** Without it, Docker also loads the development override, which runs the site in Development mode, publishes the SQL Server port and doesn't start Caddy.
- **Never run `docker compose down -v`.** `-v` deletes the database and uploaded images.
- **Don't edit tracked files on the server.** Deploys use `git pull --ff-only`, which can fail on local changes. Only `.env` is edited there.

## Deploying

Every push to `main` runs [deploy.yml](../.github/workflows/deploy.yml): it runs the tests and, if they pass, updates the server over SSH. Follow it in the repository's **Actions** tab. The site is briefly unavailable while `web` restarts.

Repository secrets (**Settings → Secrets and variables → Actions**):

| Secret | Value |
|---|---|
| `SSH_KEY` | Private key for the server, without a passphrase |
| `SSH_TARGET` | `ubuntu@<server-ip>` |
| `SSH_KNOWN_HOSTS` | Output of `ssh-keyscan -t ed25519 <server-ip>` |

`SSH_KEY` gives full control of the server, so GitHub accounts with write access need two-factor login. Port 22 is open to all addresses because GitHub's runners don't have fixed ones.

**Deploy by hand**, on the server (this skips the tests):

```bash
cd /opt/myblog && git pull --ff-only && docker compose -f docker-compose.yml up -d --build
```

**Roll back:** run `git revert <commit>` and push. This restores the code but not the database. If the bad release included a migration, you may also need to restore a backup.

## Everyday commands

Run these on the server, in `/opt/myblog`:

```bash
docker compose -f docker-compose.yml ps                       # all four should be "Up"
docker compose -f docker-compose.yml logs --tail 50 web       # app log
docker compose -f docker-compose.yml logs --tail 50 caddy     # HTTPS and proxy log
docker compose -f docker-compose.yml restart web
docker compose -f docker-compose.yml logs web | grep -A 40 '<reference>'   # full exception behind an error page
```

The error page shows visitors a short message and a reference, never the exception itself.

Requests for paths such as `/.env` or `/.git/config` in the logs come from bots that scan every public site.

## Changing settings

Edit `/opt/myblog/.env`, then apply it with `docker compose -f docker-compose.yml up -d`. [.env.example](../.env.example) lists every setting. Avoid `$` and `#` in values, because Docker can drop part of the value.

| Setting | Note |
|---|---|
| `DOMAIN` | The only hostname Caddy serves. Point DNS at the server before changing it |
| `DB_PASSWORD` | Only applied when the database is first created. To change it later, change the `sa` login in SQL Server first, then `.env` |
| `Seed__AdminEmail`, `Seed__AdminPassword` | Create an admin at startup if no user has that email as username. The password needs upper and lower case, a digit and a symbol, or the app won't start. Change an existing admin's password on the site instead |
| `Email__Provider`, `Resend__ApiKey`, `Smtp__*` | Outgoing email, see [Email](#email). New accounts must confirm by email, so sign-up depends on this |

## Cloudflare

- The `A` record for `@` points to the server. `www` has no record, and Caddy isn't set up to serve it.
- The free plan rejects requests over 100 MB, so the app accepts videos up to 90 MB (`MediaService.MaxVideoBytes`).
- Keep the SSL/TLS mode on **Full (strict)**. **Flexible** causes an endless redirect, because Caddy redirects HTTP to HTTPS.
- **Known issue:** while the proxy (orange cloud) is on, the app sees Cloudflare's addresses instead of visitors', so unique-visitor statistics are unreliable. Either switch the record to **DNS only**, which makes the server's IP public, or configure Caddy's `trusted_proxies` for Cloudflare.

## Email

The app sends sign-up confirmations and password resets over SMTP or through Resend's HTTP API, as set by `Email__Provider`. The chosen provider is [Resend](https://resend.com): its free plan allows 100 emails a day and 3,000 a month.

1. In Resend, add the domain `aminmohammadi.com` (EU region) and create the DNS records it lists in Cloudflare, as **DNS only** where Cloudflare offers that choice. Wait until the domain shows **Verified**.
2. Create an API key with **Sending access** only. It's shown once.
3. Set these lines in `/opt/myblog/.env`. With both groups filled in, changing `Email__Provider` is all it takes to switch:

   ```
   # Smtp or Resend. Smtp when missing; the app doesn't start with any other value.
   Email__Provider=Resend

   # Used by both
   Smtp__From=MyBlog <no-reply@aminmohammadi.com>

   # Used by Resend (HTTP API)
   Resend__ApiKey=<Resend API key>

   # Used by Smtp
   Smtp__Host=smtp.resend.com
   Smtp__Port=587
   Smtp__UseSsl=true
   Smtp__User=resend
   Smtp__Password=<Resend API key>
   ```

   `Smtp__User` is literally `resend`. The `From` address must use the verified domain.
4. Run `docker compose -f docker-compose.yml up -d`, then sign up with a test address to check that the email arrives.

The API key can send email as this domain. If it leaks, delete it in Resend, create a new one and update `.env` (`Resend__ApiKey` and `Smtp__Password`).

## Backups

The `backup` container runs [scripts/backup.sh](../scripts/backup.sh) daily at 03:00 UTC. It saves the database and uploads to `/opt/myblog/backups` and keeps 14 days. To back up now, and to check past runs (a failed one logs `BACKUP FAILED`):

```bash
docker compose -f docker-compose.yml exec backup bash /scripts/backup.sh
docker compose -f docker-compose.yml logs backup
```

Backups used to run from cron. If the server still has that job, remove it: `crontab -l | grep -v backup.sh | crontab -`

Every backup holds a full copy of the uploads, so a 90 MB video takes about 1.3 GB in 14 days. The **Files** page in the admin area shows the total size and which files no post uses.

Copy `backups/` off the server as well: the database and its backups are on the same disk. Restore steps are in the [README](../README.md#backups).

## Troubleshooting

| Symptom | Cause and fix |
|---|---|
| Cloudflare error 525 | The server has no certificate for the domain. Check `DOMAIN` in `.env`, run `up -d`, then read the `caddy` log. If the certificate still isn't issued, set the DNS record to **DNS only** and retry |
| Error 502 | `web` is down or restarting. Read its log |
| `Seeding admin failed: Passwords must have…` in the `web` log | `Seed__AdminPassword` is too weak. Fix it in `.env` and run `up -d` |
| Sign-up fails or no confirmation email arrives | Check **Emails** in Resend and the `web` log, then the [email settings](#email). Once fixed, affected users can choose **Resend email confirmation** on the login page |
| Site doesn't open by IP address | Expected. Caddy only serves `DOMAIN` |
| `Permission denied (publickey)` | Wrong key or user. Use `ssh -i <key file> ubuntu@<server-ip>` |
| `Host key verification failed` in the deploy job | The server or its IP changed. Update `SSH_KNOWN_HOSTS` and `SSH_TARGET` |
| `choose_kex: unsupported KEX method` from `ssh-keyscan` on Windows | The built-in version is too old. Use `C:\Program Files\Git\usr\bin\ssh-keyscan.exe` |

## Rebuilding the server

1. Launch an EC2 instance: Ubuntu 24.04, **x86-64** (SQL Server's image doesn't run on ARM), at least 4 GB RAM and a 30 GB disk. Allow ports 22, 80 and 443, and attach an Elastic IP.
2. Install Docker and add swap, so that builds don't run out of memory next to SQL Server:

   ```bash
   curl -fsSL https://get.docker.com | sudo sh
   sudo usermod -aG docker $USER
   sudo install -d -o $USER /opt/myblog
   sudo fallocate -l 2G /swapfile && sudo chmod 600 /swapfile && sudo mkswap /swapfile && sudo swapon /swapfile
   echo '/swapfile none swap sw 0 0' | sudo tee -a /etc/fstab
   exit
   ```

3. Point the Cloudflare `A` record at the new IP.
4. Log in again, then start the site:

   ```bash
   git clone https://github.com/aminmhdi/MyBlog.git /opt/myblog
   cd /opt/myblog
   cp .env.example .env && chmod 600 .env && nano .env
   docker compose -f docker-compose.yml up -d --build
   ```

5. Restore the latest backup ([README](../README.md#backups)).
6. Update the three GitHub secrets.

## To confirm

These weren't verified when this document was written. Tick them off or fix them:

- [ ] The server's IP is an Elastic IP. Otherwise it changes when the instance is stopped and started, which breaks DNS and deploys.
- [ ] The old cron backup job is removed, and backups are copied off the server.
- [ ] A restore has been tested.
- [ ] [Email](#email) is set up, and a sign-up email arrives. On 2026-12-28 the domain had no Resend DNS records yet.
- [ ] The server has at least 4 GB RAM, and swap is on (`free -h`).
- [ ] Cloudflare's SSL/TLS mode is **Full (strict)**.
