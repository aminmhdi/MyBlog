# RSS Feed, Tags and Scheduled Publishing Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Posts can be scheduled, tagged and followed by RSS.

**Architecture:** A scheduled post is `Published` with a `PublishedAt` in the future; one shared rule (`PostQueries.IsPublic`) decides what readers see. Tags are a many-to-many relation edited as comma-separated text. The feed is an XML string built in the Application layer and served by one endpoint.

**Tech Stack:** .NET 10, Razor Pages, EF Core (SQL Server; SQLite in tests), xUnit, plain JavaScript.

**Spec:** [docs/superpowers/specs/2026-12-29-rss-tags-scheduling-design.md](../specs/2026-12-29-rss-tags-scheduling-design.md)

## Global Constraints

- No new packages. The migration only adds tables.
- Dates are stored and compared in UTC, with the app's clock (`DateTime.UtcNow`), not the database's.
- Limits: 10 tags per post, 50 characters per tag, 20 posts in the feed.
- No commits: the owner has not asked for any. Each task ends with `dotnet test` passing instead.

## Review Focus

1. A scheduled post goes live while its editor is open, then Save is pressed: the save works and the date stays. (Task 1)
2. A new post with a past time is refused before anything is stored, so retrying doesn't create a duplicate. (Task 1)
3. A publish time the server can't read must not turn into "publish right now". (Task 2)
4. "C#" and "C++" typed together on one new post: two tags with two addresses. (Task 3)
5. A title with a control character, or a summary like `List<T>`: the feed stays valid and shows the text. (Task 5)

---

### Task 1: Scheduling rules

**Files:**
- Create: `src/MyBlog.Application/Posts/PostQueries.cs`
- Modify: `Posts/PostService.cs`, `Posts/IPostService.cs`, `Posts/PostDtos.cs`, `Categories/CategoryService.cs`, `Comments/CommentService.cs`, `Engagement/EngagementService.cs` (all in `src/MyBlog.Application`)
- Test: `PostServiceTests.cs`, `CategoryServiceTests.cs`, `CommentServiceTests.cs`, `EngagementServiceTests.cs`

**Interfaces (produces):**
- `static Expression<Func<Post, bool>> PostQueries.IsPublic()`
- `PostEditDto.PublishAt` (`DateTime?`, UTC): loaded only when the post is scheduled
- `Task SetPublishedAsync(int id, bool published, DateTime? publishAt = null)`
- `PostAdminRowDto(..., DateTime UpdatedAt, DateTime? PublishedAt)` with `bool IsScheduled`

- [x] **Step 1: Failing tests**
  - `ScheduledPost_IsHiddenUntilItsTime`: absent from `GetPublishedAsync`, `GetPublishedBySlugAsync` is null, `ListAllAsync().IsScheduled` is true; with `PublishedAt` moved to the past, all three flip.
  - `SetPublishedAsync_WithoutTime_PublishesScheduledPostNow`: `PublishedAt <= UtcNow`.
  - `SetPublishedAsync_FalseOnScheduledPost_ClearsDate`: Draft and `PublishedAt` null. For a post that was live, the date survives unpublish and republish.
  - `SaveAsync_PastPublishTime_RefusedBeforeAnythingIsStored`: `ValidationException`, no posts in the database.
  - `SaveAsync_ScheduledPost_MovesToNewTime`, and without a time the schedule is unchanged.
  - `SaveAsync_PostWentLiveWhileEditing_KeepsDate`: old time submitted, no exception, title saved.
  - Category counts and latest post skip a scheduled post; comments and ratings on it throw "Post not found."
- [x] **Step 2:** `dotnet test`: fails to compile on the new members.
- [x] **Step 3: Implement.** `IsPublic` captures `DateTime.UtcNow` once. Replace every `Status == PostStatus.Published` filter with it; inside a category projection use `c.Posts.AsQueryable()`. `SaveAsync` checks the time before `Add`: "Pick a publish time in the future." `SetPublishedAsync` leaves the date of a live post alone.
- [x] **Step 4:** `dotnet test` passes.

### Task 2: Scheduling in the admin pages

**Files:**
- Modify: `Posts/Edit.cshtml`, `Posts/Edit.cshtml.cs`, `Posts/Index.cshtml`, `Shared/_PostStatus.cshtml` (in `src/MyBlog.Web/Areas/Admin/Pages`), `src/MyBlog.Web/wwwroot/js/admin-editor.js`
- Test: `tests/web/editor-test.html`

**Interfaces (consumes):** everything Task 1 produces. `_PostStatus` takes a `PostAdminRowDto`.

- [x] **Step 1: Failing browser checks** in `editor-test.html`: `publishTimeShownLocal` (hidden UTC value fills the visible field in local time) and `publishTimeSentAsUtc` (a typed local time fills the hidden field with the matching UTC value; emptying it empties the hidden field).
- [x] **Step 2:** `tests/web/run-editor-test.ps1`: the new checks are false.
- [x] **Step 3: Implement.**
  - Visible `datetime-local` `#publish-local` (no name, `disabled` until the script runs, so a time can't be typed and then ignored) plus hidden `Input.PublishAt` in UTC. The script part comes before Quill starts.
  - Buttons. Draft: Save draft, Publish. Scheduled: Save changes, Publish now (`publishNow=true`), Move to drafts (`publish=false`). Live: Save changes, Unpublish; no time field.
  - Handler `OnPostSaveAsync(bool? publish, bool publishNow)`: an unreadable `Input.PublishAt` re-displays the form with an error; Publish now and Move to drafts ignore the time field.
  - Saving a draft with a time filled in says the time was not kept.
  - The list and editor show a Scheduled badge with the UTC time, and View only for live posts.
- [x] **Step 4:** `run-editor-test.ps1` prints only true; `dotnet build` passes.

### Task 3: Tags in the data and post service

**Files:**
- Create: `src/MyBlog.Domain/Entities/Tag.cs`, migration `AddTags`
- Modify: `Post.cs`, `IAppDbContext.cs`, `AppDbContext.cs`, `EntityConfigurations.cs`, `PostService.cs`, `IPostService.cs`, `PostDtos.cs`
- Test: `PostServiceTests.cs`

**Interfaces (produces):**
- `Tag { int Id; string Name; string Slug; List<Post> Posts }`, `Post.Tags`
- `PostEditDto.Tags` (`string?`, comma-separated), `record TagDto(string Name, string Slug)`, `PostDetailDto.Tags`
- `GetPublishedAsync(int page, int pageSize, string? categorySlug, string? search, string? tagSlug = null)`
- `Task<TagDto?> GetPublishedTagAsync(string slug)`: null without a public post

- [x] **Step 1: Failing tests**
  - `SaveAsync_Tags_ReuseExistingIgnoringCase`: "Docker, docker" then "DOCKER" on a second post give one tag named "Docker".
  - `SaveAsync_TagsWithSameSlug_StaySeparate`: "C#, C++" give slugs `c` and `c-2`.
  - `SaveAsync_EditReplacesTags_AndRemovesUnused`: "a, b" to "b, c" leaves b and c; `GetForEditAsync` returns "b, c".
  - `SaveAsync_InvalidTags_Throw`: 11 tags, 51 characters, "###".
  - `GetPublishedAsync_FiltersByTag`, and `GetPublishedTagAsync` is null when only a draft or scheduled post has the tag.
- [x] **Step 2:** `dotnet test` fails to compile.
- [x] **Step 3: Implement.** Name max 50, slug max 220 and unique. Match with `ToLower()` in the query. Validate before anything is added. Tags without posts are deleted after the save. Then `dotnet ef migrations add AddTags -p src/MyBlog.Infrastructure -s src/MyBlog.Web -o Persistence/Migrations`; it must only create `Tags` and `PostTag`.
- [x] **Step 4:** `dotnet test` passes.

### Task 4: Tags in the pages

**Files:**
- Create: `src/MyBlog.Web/Pages/Tag.cshtml`, `Tag.cshtml.cs`
- Modify: `Pages/Posts/Details.cshtml`, `Areas/Admin/Pages/Posts/Edit.cshtml`, `wwwroot/css/site.css`

- [x] **Step 1:** Tags text field under Category in the editor, help text "Separate with commas".
- [x] **Step 2:** Tag links below the post content; `/tag/{slug}` copies the category page (paging, "not found" for an unknown tag).
- [x] **Step 3:** `dotnet build` passes; checked in the browser in Task 6.

### Task 5: RSS feed

**Files:**
- Create: `src/MyBlog.Application/Posts/RssFeed.cs`, `tests/MyBlog.Application.Tests/RssFeedTests.cs`
- Modify: `PostService.cs`, `IPostService.cs`, `PostDtos.cs`, `Program.cs`, `Pages/Shared/_Layout.cshtml`

**Interfaces (produces):**
- `record PostFeedDto(string Title, string Slug, string Summary, string CategoryName, DateTime PublishedAt, IReadOnlyList<string> Tags)`
- `Task<IReadOnlyList<PostFeedDto>> GetFeedAsync()`: newest 20 public posts
- `static string RssFeed.Build(string siteUrl, IEnumerable<PostFeedDto> posts)`

- [x] **Step 1: Failing tests**
  - `Build_WritesOneItemPerPost`: title, `https://blog.test/posts/hello` as link and guid, `pubDate` `Mon, 05 Jan 2026 09:00:00 GMT`, category then tags.
  - `Build_SurvivesControlCharactersAndMarkup`: title `"a\vb 🎉"` reads back as `"ab 🎉"`; summary `List<T> & more` reads back as `List&lt;T&gt; &amp; more`, because readers treat descriptions as HTML.
  - `GetFeedAsync_NewestPublicPostsWithTags`: 21 public posts and a scheduled one give 20, newest first.
- [x] **Step 2:** `dotnet test` fails to compile.
- [x] **Step 3: Implement** with `XDocument`; `MapGet("/feed.xml")` as `application/rss+xml`; `<link rel="alternate">` in the head and an RSS link in the footer.
- [x] **Step 4:** `dotnet test` passes.

### Task 6: Docs and a real run

- [x] **Step 1:** README intro mentions the three features; `docs/posts/inside-this-blog.html` only says there is no full-text search.
- [x] **Step 2:** Run the site against a throwaway LocalDB database on a spare port. As admin: schedule a tagged post; its page, home, tag page and feed don't show it; publish now; all four do. Check a restart applies no second migration. Delete the database afterwards.
