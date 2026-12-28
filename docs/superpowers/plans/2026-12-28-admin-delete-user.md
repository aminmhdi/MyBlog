# Admin: delete a user Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Admins can delete another user and everything they own, after confirming.

**Architecture:** `UserDataService` already cleans up after someone who deletes their own account; it gains an opt-in to delete posts too, through `IPostService.DeleteAsync`. The Users page calls it and then deletes the Identity user, in one transaction, like `DeletePersonalData` does.

**Tech Stack:** ASP.NET Core 10 Razor Pages, Identity, EF Core (SQL Server; SQLite in tests), xUnit.

**Spec:** `docs/superpowers/specs/2026-12-28-admin-delete-user-design.md`

## Global Constraints

- Deleting your own account behaves as before: refused while you have posts.
- No new page, library or migration.
- Not committed by the implementer: a push to `main` deploys.

## Review Focus

- The user's posts have comment threads by other people: deleted without a foreign key error (Task 1 test).
- Other people's posts and comments elsewhere survive (Task 1 test).
- A forged request to delete yourself: refused (Task 2 check).
- A name with an apostrophe: the confirmation still appears (Task 2 check).
- The user was already deleted in another tab: "not found", no crash (Task 2 check).

### Task 1: Delete posts with the user's data

**Files:** modify `src/MyBlog.Application/Users/{IUserDataService,UserDataService}.cs`; test `tests/MyBlog.Application.Tests/UserDataServiceTests.cs`.

**Interfaces, produces:** `Task DeleteUserDataAsync(Guid userId, bool deletePosts = false)`; constructor `UserDataService(IAppDbContext db, ICommentService comments, IPostService posts)`.

- [x] Failing test `DeleteUserData_DeletePosts_RemovesPostsWithEverythingOnThem_KeepsOthersContent`: the author has two posts, one with a comment and reply by someone else plus their rating, and a comment on another author's post. Afterwards only the other author's post and its comment by the other person remain, and removing the author's `User` row succeeds.
- [x] Implement: with `deletePosts`, delete each post before the comments; without it, throw as today.
- [x] `dotnet test tests/MyBlog.Application.Tests` passes.

### Task 2: Delete button on the Users page

**Files:** modify `src/MyBlog.Web/Areas/Admin/Pages/Users/Index.cshtml` and `Index.cshtml.cs`.

**Interfaces, consumes:** Task 1's method. **Produces:** handler `OnPostDeleteAsync(Guid id)`; `Row` gains `int PostCount`.

- [x] Handler: refuse yourself, `NotFound` for an unknown id, then data and user in one transaction, then "User deleted."
- [x] Button: `data-confirm` with `confirm(this.dataset.confirm)`, as on the Categories page. The text mentions posts only if there are any.
- [x] Check in the running app, on a throwaway database: every Review Focus line, plus a user without posts.
