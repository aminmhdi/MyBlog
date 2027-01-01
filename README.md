# MyBlog

A personal blog: public pages, an admin area, email/Google sign-up, tags, scheduled posts, an RSS feed (`/feed.xml`), comments with replies, reactions, ratings, image and video uploads with a file manager, and built-in cookieless statistics.

.NET 10 · Clean Architecture (Domain → Application → Infrastructure → Web) · Razor Pages + Bootstrap 5 · SQL Server · Docker.

Design: [docs/superpowers/specs/2026-12-08-myblog-design.md](docs/superpowers/specs/2026-12-08-myblog-design.md)

## Run locally with Docker

```bash
cp .env.example .env          # set DOMAIN=localhost and the passwords
docker compose up --build     # adds docker-compose.override.yml automatically
```

- Blog: http://localhost:8080 (admin area at `/Admin`, signed in as `Seed__AdminEmail`)
- Mail catcher (confirmation emails): http://localhost:8025

## Run from the IDE

Start SQL Server and Mailpit, then run the web project. It uses `appsettings.Development.json`.

```bash
docker run -d --name myblog-sql -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='Dev_Passw0rd!' -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
docker run -d --name myblog-mail -p 1025:1025 -p 8025:8025 axllent/mailpit
dotnet run --project src/MyBlog.Web
```

Tests: `dotnet test`

## Deploy to your server

Running the live site (automatic deploys, settings, troubleshooting, rebuilding): [docs/deployment.md](docs/deployment.md)

1. Point your domain's DNS at the server. Open ports 80 and 443.
2. Copy the project to the server. Create `.env` from `.env.example` with:
   - the real `DOMAIN`
   - strong passwords
   - your email settings: an SMTP provider or Resend's API (`Email__Provider`)
3. Start **without** the dev override:

   ```bash
   docker compose -f docker-compose.yml up -d --build
   ```

   Caddy gets a Let's Encrypt certificate for `DOMAIN` automatically. SQL Server runs as the free Express edition.

Database migrations run on startup. The first admin is created from `Seed__AdminEmail` / `Seed__AdminPassword`. Change that password after the first sign-in.

### Google sign-in (optional)

1. In Google Cloud Console, create an OAuth client of type *Web application*.
2. Add the redirect URI `https://<your domain>/signin-google`.
3. Put the client ID and secret in `.env` (`Authentication__Google__*`), then restart `web`.

The Google button only appears once these are set.

## Backups

In production, the `backup` container writes `backups/MyBlog-<date>.bak` and `backups/uploads-<date>.tgz` daily at 03:00 UTC and keeps 14 days. Copy `backups/` off the server too. To back up now:

```bash
docker compose -f docker-compose.yml exec backup bash /scripts/backup.sh
```

**Restore:**

```bash
# 1. Images (web must be running for this step)
docker compose -f docker-compose.yml exec -T web tar xzf - -C /app/uploads < backups/uploads-<date>.tgz
# 2. Database (stop web so nothing writes during the restore)
docker compose -f docker-compose.yml stop web
docker compose -f docker-compose.yml cp backups/MyBlog-<date>.bak sqlserver:/var/opt/mssql/restore.bak
docker compose -f docker-compose.yml exec sqlserver sh -c '/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -Q "RESTORE DATABASE MyBlog FROM DISK=N'"'"'/var/opt/mssql/restore.bak'"'"' WITH REPLACE"'
docker compose -f docker-compose.yml start web
```

## Where things are

| Path | What |
|---|---|
| `src/MyBlog.Domain` | Entities and enums |
| `src/MyBlog.Application` | Business rules: posts, categories, comments, engagement, images, statistics |
| `src/MyBlog.Infrastructure` | EF Core + migrations, Identity seeding, email (SMTP or Resend API), file storage |
| `src/MyBlog.Web` | Razor Pages: public site, `Areas/Admin`, Identity pages |
| `tests/MyBlog.Application.Tests` | xUnit tests (SQLite in-memory) |
