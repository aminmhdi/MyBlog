# File manager Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Admins manage uploaded files on a Files page and insert images and videos from them in the post editor.

**Architecture:** `ImageService` becomes `MediaService`: it also takes video, lists the uploads folder with the posts that use each file, and deletes unused files. The upload endpoint `/Admin/Uploads` becomes the Files page and also serves the editor's picker. No table, migration or library.

**Tech Stack:** ASP.NET Core 10 Razor Pages, EF Core (SQL Server; SQLite in tests), Quill 2.0.3, Bootstrap 5 modal, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-31-file-manager-design.md`

## Global Constraints

- Images max 5 MB, videos max 90 MB, one file per request.
- Cover images still accept images only.
- Not committed by the implementer: a push to `main` deploys.

## Review Focus

- An iPhone MOV or HEIC file, which has nearly the same signature as MP4: refused (Task 1 test).
- A file name without Latin letters, for example Persian: still uploads (Task 1 test).
- A forged delete with a path such as `../appsettings.json`: "File not found." (Task 1 test).
- A post with a video is opened and saved again: the video survives (Task 3 test).
- A pasted YouTube embed: still becomes a link, as today, not a broken player (Task 3 test).

### Task 1: MediaService

**Files:** move `src/MyBlog.Application/Images/*` to `Media/` (`IMediaService`, `MediaService`, `MediaValidator`, `IFileStorage`), add `MediaFileDto.cs`; modify `LocalFileStorage.cs`, `HtmlContent.cs`, both `DependencyInjection.cs`, `Posts/Edit.cshtml.cs`; test `MediaServiceTests.cs` (was `ImageServiceTests.cs`), `HtmlContentTests.cs`.

**Interfaces, produces:**
- `IMediaService`: `Task<string> SaveAsync(Stream content, long length, string fileName, bool allowVideo = false, CancellationToken ct = default)`, `Task<IReadOnlyList<MediaFileDto>> ListAsync()`, `Task DeleteAsync(string name)`
- `IFileStorage`: adds `IReadOnlyList<StoredFile> List()` and `void Delete(string fileName)`
- `MediaFileDto(string Name, string Url, long Size, DateTime AddedAt, bool IsVideo, IReadOnlyList<MediaUseDto> UsedIn)`, `MediaUseDto(int PostId, string Title)`

- [x] Failing tests for names, types, limits, usage, delete, storage and the sanitizer; then implement; `dotnet test` passes.

### Task 2: Files page

**Files:** modify `Areas/Admin/Pages/Uploads.cshtml(.cs)`, `_AdminLayout.cshtml`, `_Icon.cshtml`, `admin.css`; create `Shared/_FilePicker.cshtml`, `wwwroot/js/admin-files.js`.

**Interfaces, produces:** `POST /Admin/Uploads` returns `{ url }` or `{ error }`; `GET /Admin/Uploads?handler=Picker&kind=image|video` returns buttons with `data-url`; `uploadFile(file, token)` in `admin-files.js` returns the URL or throws.

- [x] Implement, then check in a running app: upload several files with one bad one, filter, copy link, delete, delete refused while used, signed-out access refused.

### Task 3: Editor buttons

**Files:** modify `Posts/Edit.cshtml`, `wwwroot/js/admin-editor.js`, `site.css`; test `tests/web/editor-test.html`.

- [x] Failing browser checks: picker inserts image and video, a saved video survives reopening, a YouTube embed stays a link; then implement; `tests/web/run-editor-test.ps1` passes.
- [x] Update `README.md` and `docs/deployment.md`.
