# MyBlog — Design

Date: 2026-12-08

## Intent

A personal blog the owner runs themselves. Admins publish posts. Readers can browse freely and, after signing up, comment, react and rate. The owner wants built-in statistics to see what gets read, where readers come from, and how many people sign up and engage, without relying on a third-party analytics service.

## Goals

- Public site: home (latest posts, paged), post page, category page, search by title.
- Admin area: manage posts, categories, comments (moderation), users/roles, and a statistics dashboard.
- Sign up / sign in with **email + password** or **Google**.
- Signed-in users can comment, react, and rate posts.
- Built-in usage statistics.
- Runs with `docker compose up`.

## Non-goals (for now)

- Yahoo and Apple sign-in (dropped by owner).
- Reader country / GeoIP in stats (skipped by owner).
- Multiple authors / `Author` role: only admins write posts. Can be added later.
- Third-party analytics other than Google Analytics (added by the owner on 2026-12-29, only after consent).
- Newsletter, RSS, tags, deeply nested comment threads, image uploads by readers.

## Anti-goals

- Public pages that search engines can't read (no client-side-only rendering).
- Ceremony that outweighs the app: no MediatR/CQRS, no generic repository over EF Core.

## Constraints

- .NET 10 (SDK 10.0.403 installed), C#, EF Core 10, SQL Server.
- Clean Architecture.
- Bootstrap 5 for UI.
- Docker / docker compose.

## Approaches considered

1. **Classic Clean Architecture, 4 projects, plain services. Chosen.** It gives clear layering with the least ceremony, and it is easy to test.
2. Clean Architecture + CQRS with MediatR. Rejected: about 3× the files for a blog-sized app, and MediatR now has commercial licensing.
3. Single project, organized by feature. Rejected: not Clean Architecture, which the owner asked for.

UI: **Razor Pages** (server-rendered) for both the public site and the admin area. Rejected alternatives: Blazor (extra complexity a blog doesn't need), and a SPA (React/Angular) + API (about twice the work, SEO problems).

## Solution layout

```
MyBlog.slnx
src/
  MyBlog.Domain/          entities, enums; no dependencies
  MyBlog.Application/     service interfaces + implementations, DTOs, validation; depends on Domain
  MyBlog.Infrastructure/  EF Core DbContext, migrations, Identity, email (MailKit); depends on Application
  MyBlog.Web/             Razor Pages, /Admin area, Identity UI, DI wiring; depends on Application + Infrastructure
tests/
  MyBlog.Application.Tests/   xUnit
Dockerfile
docker-compose.yml
```

Application defines an `IAppDbContext` interface (DbSets it needs). Infrastructure implements it. No repository layer on top of EF Core.

## Entities

- **User**: ASP.NET Core Identity user (`IdentityUser<Guid>` subclass) with `DisplayName` and `CreatedAt`.
- **Role**: Identity role. Seeded roles: `Admin`, `User`. New sign-ups get `User`.
- **Category**: Id, Name, Slug (unique).
- **Post**: Id, Title, Slug (unique), Summary, Content (sanitized HTML), CategoryId, AuthorId, Status (Draft/Published), PublishedAt, CreatedAt, UpdatedAt.
- **Comment**: Id, PostId, UserId (nullable, null once deleted), ParentCommentId (nullable, self-reference), Body, CreatedAt, IsHidden (set by moderation), IsDeleted.
- **Post** also gets CoverImagePath (nullable).
- **Reaction**: PostId, UserId, Type (enum: Like, Love, Laugh, Wow, Sad). One per user per post. Unique (PostId, UserId). The user can change or remove it.
- **Rating**: PostId, UserId, Stars (1–5), CreatedAt. One per user per post. Unique (PostId, UserId). Can be changed.
- **PageVisit** (statistics): Id, Path, PostId (nullable), VisitorHash (see Privacy), UserId (nullable), ReferrerHost (nullable), UtmSource (nullable), VisitedAt. Index on VisitedAt and on PostId.

## Authentication

- ASP.NET Core Identity with the default Identity UI (scaffolded, Bootstrap styled).
- Email sign-up requires confirmation. Password reset by email.
- Google sign-in via `Microsoft.AspNetCore.Authentication.Google`. ClientId/Secret come from env vars / user-secrets. If they are not configured, the Google button is hidden.
- Email sending: MailKit over SMTP, configured via settings. In dev and compose, a **Mailpit** container catches all mail (web UI on port 8025).
- The first admin is seeded at startup from env vars `Seed__AdminEmail` / `Seed__AdminPassword`.

## Public site behavior

- Only Published posts are visible.
- Post page shows the post's HTML content (sanitized on save), average rating plus count, reaction counts, and visible comments (newest last).
- Anonymous users see a "sign in to comment/react/rate" prompt.
- Comments go live immediately. Admins can hide or delete them.
- Replies: signed-in users can reply to a comment. Threads are one level deep: replying to a reply attaches to the same top-level comment, and the reply is prefixed with "@DisplayName". Replies are shown under their parent, oldest first.
- Deleting a comment (by its author, an admin, or account deletion): if it has replies, it stays as a "[deleted]" placeholder with Body cleared and UserId null, so the thread survives. Otherwise the row is removed. A user can delete their own comments.

## Image uploads

- Admins upload images in the post editor. Two kinds: a **cover image** per post, and **inline images** (upload returns a URL, and the editor inserts the image at the cursor).
- Allowed types: JPEG, PNG, WebP, GIF. Max 5 MB. The type is checked by file signature (magic bytes), not by extension. Files are saved under a random GUID name.
- Files are stored on a named Docker volume mounted at `/app/uploads` and served at `/uploads/...` by the static files middleware. They are included in `scripts/backup.sh`.
- No resizing or thumbnails in v1 (shortcut: originals served as-is; add ImageSharp resizing if pages get heavy).
- Only admins can upload. Readers cannot attach images to comments.

## Admin area (`/Admin`, `Admin` role only)

- Posts: list, create, edit, publish/unpublish, delete.
- Categories: CRUD. Deleting a category that still has posts is blocked.
- Comments: list (filter by post), hide/unhide, delete.
- Users: list, assign/remove Admin role, lock/unlock.
- Statistics dashboard (date range, default last 30 days):
  - Visits per day (total + unique visitors).
  - Top posts by views and by unique readers.
  - Top referrer hosts (and UTM sources). "Direct" when there is no referrer.
  - Sign-ups per day.
  - Engagement: comments, reactions and ratings per day, and per post.

## Statistics capture

- A small middleware in Web records a `PageVisit` for successful GET requests to public Razor Pages. It skips `/Admin`, static files, Identity pages and bots (a user-agent contains "bot/crawler/spider").
- VisitorHash: no tracking cookie. Instead the app stores a SHA-256 of (daily random salt + client IP + user-agent). The salt rotates every UTC day and is never stored with the data. Unique visitors are therefore counted per day, not across days.
- ReferrerHost: the host from the `Referer` header, ignoring the site's own host.
- The insert is written in the request. This is acceptable at personal-blog scale (shortcut: synchronous insert per visit; move to a background queue if traffic grows).

## Privacy (EU readers)

- Language: English only, left-to-right. Slugs are lowercase ASCII.
- The built-in statistics are cookieless (see Statistics capture). Google Analytics, through Tag Manager, loads on public pages only after the reader accepts it in a banner, and can be declined later through "Cookie settings" in the footer. It is never loaded on account or admin pages, or in Development. All other cookies are strictly necessary ones: auth, antiforgery and the Google sign-in correlation cookie.
- Privacy page (`/privacy`) states what is stored and why. The owner fills in the text.
- Identity UI's built-in "Download personal data" and "Delete personal data" pages are kept. Deleting an account also deletes the user's comments (using the reply-placeholder rule above), reactions and ratings, and sets `UserId` to null on their PageVisits.
- Google Fonts and other third-party CDNs are avoided for public pages (the consented analytics tag is the exception). Bootstrap is served locally (libman/wwwroot). Chart.js on the admin dashboard is also served locally.

## Docker and deployment

Live hosting: the owner's own server, using `docker compose`.

- Multi-stage `Dockerfile` (sdk:10.0 build → aspnet:10.0 runtime).
- `docker-compose.yml` (production):
  - `caddy`: reverse proxy with automatic Let's Encrypt HTTPS on ports 80/443. The domain comes from env. Forwarded headers are enabled in the app so it sees the real scheme and IP.
  - `web`: not published directly; reached through Caddy.
  - `sqlserver`: mcr.microsoft.com/mssql/server:2022-latest with `MSSQL_PID=Express` (free for production; 10 GB per database, enough for a blog). Data lives in a named volume.
  - ASP.NET Core Data Protection keys are persisted to a named volume, so restarts don't sign people out or break email links.
- `docker-compose.override.yml` (dev, picked up automatically): adds `mailpit`, publishes `web` on 8080, and skips Caddy.
- Real email in production: any SMTP provider, configured through env vars. The owner picks the provider.
- Backups: a `scripts/backup.sh` runs `BACKUP DATABASE` inside the SQL container to a backup volume. The owner schedules it with the host's cron.
- Connection string, seed admin, SMTP, Google keys and domain come from env vars / a `.env` file (not committed). A `.env.example` is committed.
- EF Core migrations apply automatically at startup, with retry until SQL Server is ready.

## Testing

- xUnit tests for Application services: reaction/rating upsert rules, post publishing visibility, stats aggregation queries (EF Core SQLite in-memory provider).
- Manual run-through in docker compose before calling it done.

## Calls made by Claude (owner may override)

- Razor Pages for UI; Mailpit for dev email; MailKit for SMTP.
- Posts are written in a rich-text (HTML) editor: Quill 2, served locally. The HTML is sanitized with HtmlSanitizer on save.
- Image uploads for admins only (cover + inline), no resizing in v1.
- Comment replies are one level deep and published without pre-approval.
- Reaction set: Like, Love, Laugh, Wow, Sad.
- Charts on the dashboard with Chart.js, served locally.
- Bot filtering by user-agent keywords only.
- Pragmatic Clean Architecture: `User` lives in Domain and derives from `IdentityUser<Guid>` (Domain references `Microsoft.Extensions.Identity.Stores` only). Application references EF Core through `IAppDbContext`. No separate domain-user mapping.
- Statistics are stored in UTC and grouped by UTC day.
- Cookieless built-in statistics (daily-salted hash), so they need no consent. Trade-off: no unique-visitor counts across days. This is not legal advice; the owner should confirm it fits their situation.
- Caddy for HTTPS (automatic certificates, about 3 lines of config).
- SQL Server Express edition in production.
- Account deletion removes the user's comments, reactions and ratings (rather than anonymizing them).
- No import from an existing blog. Post URLs are `/posts/{slug}`, categories `/category/{slug}`.

## Left to the builder

- Exact page layouts and Bootstrap styling.
- Paging sizes, slug generation details, validation messages.
- Index tuning beyond those listed.
