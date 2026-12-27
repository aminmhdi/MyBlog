# Admin Dashboard Redesign Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Give the admin area its own dashboard layout, with Overview and Statistics merged into one page.

**Architecture:** `_AdminLayout.cshtml` becomes a standalone layout (side menu + top bar) instead of nesting in the public `_Layout`. `/Admin` takes over everything `/Admin/Stats` did, plus comparison, latest comments and drafts. One new stylesheet, `wwwroot/css/admin.css`, on top of `site.css`.

**Tech Stack:** .NET 10 Razor Pages, Bootstrap 5, Chart.js, Quill 2, xUnit + SQLite.

**Spec:** docs/superpowers/specs/2026-12-27-admin-dashboard-design.md

## Global Constraints

- No new libraries, no database changes, public pages look the same.
- Fonts and colour variables come from `site.css`. Chart series: `#3d55d6`, `#f47230`, `#00b894` (validated; daily table stays as the text alternative).
- Sentence case labels; status never shown by colour alone; dates labelled UTC.

## Review Focus

1. Clicking Publish with unsaved edits: the edits must be saved, not lost (Task 4).
2. Category name with an apostrophe: Delete must still ask first (Task 3).
3. Nothing in the earlier period: text, not a division by zero or "∞%" (Task 1).
4. Hide / delete from the dashboard: return to the dashboard with the same date range; never redirect off-site (Task 2).
5. A one-day range: the visits chart must still show its single point (Task 2).

---

### Task 1: Period totals and latest comments

**Files:** Modify `src/MyBlog.Application/Stats/StatsDtos.cs`, `Comments/ICommentService.cs`, `Comments/CommentService.cs`. Test: `StatsServiceTests.cs`, `CommentServiceTests.cs`.

**Produces:** on `DashboardDto`: `int TotalViews`, `int VisitorDays`, `int TotalSignUps`, `int TotalEngagement`, `static int? PercentChange(int current, int previous)`; `ICommentService.ListForAdminAsync(int? postId, int? take = null)`.

- [ ] Tests: `PercentChange` theory (112,100→12; 50,100→-50; 5,0→null; 0,0→null; 0,4→-100). Totals asserted in `Dashboard_TopPostsAndEngagement` (2 views, 2 visitor-days, 2 engagement). `ListForAdmin_Take_ReturnsNewestFirst`: three comments, take 2 → the newest two, newest first.
- [ ] Run `dotnet test`: fails to compile. Implement. Run again: all pass.

### Task 2: Frame and merged dashboard

**Files:** Create `wwwroot/css/admin.css`, `Pages/Shared/_StatusAlerts.cshtml` (the two TempData alerts moved out of `_Layout`), `Areas/Admin/Pages/Shared/_CommentRow.cshtml`. Modify `_Layout.cshtml`, `_AdminLayout.cshtml`, `Areas/Admin/Pages/Index.cshtml(.cs)`, `Comments/Index.cshtml.cs`, `wwwroot/js/admin-stats.js`. Delete `Areas/Admin/Pages/Stats.cshtml(.cs)`.

**Produces:** CSS classes `.panel`, `.panel-head`, `.panel-body`, `.btn-quiet`, `.empty`; `_CommentRow` (model `CommentAdminRowDto`) posts to `/Comments/Index` handlers `Hide` / `Delete` with a `returnUrl`, answered with `LocalRedirect`.

- [ ] Layout: menu Dashboard, Posts, Categories, Comments, Users; `offcanvas-lg`; `aria-current`; `_LoginPartial` at the bottom; top bar with `<h1>` from `ViewData["Title"]`, "View site" and "New post" (hidden in the editor).
- [ ] Dashboard sections in the order the spec gives. Build passes.

### Task 3: Lists

**Files:** `Posts/Index.cshtml`, `Categories/Index.cshtml`, `Comments/Index.cshtml`, `Users/Index.cshtml`.

- [ ] Each list in a `.panel` with its total in the heading, `.table-responsive`, subtle badges, `.btn-quiet` actions, an empty state. Category delete uses `data-confirm` + `confirm(this.dataset.confirm)`.

### Task 4: Post editor

**Files:** `Posts/Edit.cshtml`, `Posts/Edit.cshtml.cs`.

- [ ] Two columns. `OnPostSaveAsync(bool? publish)` saves, then sets the status when `publish` has a value; it replaces `OnPostPublishAsync`. Save comes first in the form so Enter saves. Delete stays a separate form, reached with the `form` attribute.

### Task 5: Check in a browser

- [ ] Run against a throwaway SQL Server container with sample data. Screenshot every admin page at 1440 px and 390 px. Exercise all five Review Focus items plus rename, lock and make admin. No console errors, no sideways page scroll. Public home page unchanged.
- [ ] `dotnet test` passes. Remove the container.
