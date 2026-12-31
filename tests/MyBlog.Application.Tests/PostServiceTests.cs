using MyBlog.Application.Common;
using MyBlog.Application.Posts;
using MyBlog.Domain.Entities;
using MyBlog.Domain.Enums;

namespace MyBlog.Application.Tests;

public class PostServiceTests
{
    private static async Task<(Infrastructure.Persistence.AppDbContext db, PostService service, User author, int categoryId)> SetupAsync()
    {
        var db = TestDb.Create();
        var author = await TestDb.AddUserAsync(db, "Author");
        var category = new Category { Name = "General", Slug = "general" };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return (db, new PostService(db), author, category.Id);
    }

    private static PostEditDto Draft(int categoryId, string title = "Hello World", string content = "<p>x</p>") =>
        new() { Title = title, Summary = "sum", Content = content, CategoryId = categoryId };

    [Fact]
    public async Task SaveAsync_TwoPostsSameTitle_GetDistinctSlugs()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;

        var a = await service.SaveAsync(Draft(cat), author.Id);
        var b = await service.SaveAsync(Draft(cat), author.Id);

        Assert.Equal("hello-world", db.Posts.Find(a)!.Slug);
        Assert.Equal("hello-world-2", db.Posts.Find(b)!.Slug);
    }

    [Fact]
    public async Task SaveAsync_SanitizesContent()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;

        var id = await service.SaveAsync(Draft(cat, content: "<p>ok</p><script>alert(1)</script>"), author.Id);

        Assert.DoesNotContain("<script", db.Posts.Find(id)!.Content);
    }

    [Fact]
    public async Task SaveAsync_EditKeepsSlug()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        var id = await service.SaveAsync(Draft(cat), author.Id);

        var edit = (await service.GetForEditAsync(id))!;
        edit.Title = "Renamed";
        await service.SaveAsync(edit, author.Id);

        Assert.Equal("hello-world", db.Posts.Find(id)!.Slug);
        Assert.Equal("Renamed", db.Posts.Find(id)!.Title);
    }

    [Fact]
    public async Task ShowCover_IsOnUnlessTurnedOff()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        var id = await service.SaveAsync(Draft(cat), author.Id);
        await service.SetPublishedAsync(id, true);

        Assert.True((await service.GetPublishedBySlugAsync("hello-world", null))!.ShowCover);

        var edit = (await service.GetForEditAsync(id))!;
        edit.ShowCover = false;
        await service.SaveAsync(edit, author.Id);

        Assert.False((await service.GetForEditAsync(id))!.ShowCover);
        Assert.False((await service.GetPublishedBySlugAsync("hello-world", null))!.ShowCover);
    }

    [Fact]
    public async Task GetPublishedAsync_ExcludesDrafts()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        await service.SaveAsync(Draft(cat, "Draft one"), author.Id);
        var published = await service.SaveAsync(Draft(cat, "Live one"), author.Id);
        await service.SetPublishedAsync(published, true);

        var page = await service.GetPublishedAsync(1, 10, null, null);

        Assert.Equal(1, page.TotalCount);
        Assert.Equal("Live one", page.Items.Single().Title);
    }

    [Fact]
    public async Task GetPublishedAsync_SearchesTitle()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        foreach (var t in new[] { "Docker tips", "EF Core notes" })
            await service.SetPublishedAsync(await service.SaveAsync(Draft(cat, t), author.Id), true);

        var page = await service.GetPublishedAsync(1, 10, null, "docker");

        Assert.Equal("Docker tips", page.Items.Single().Title);
    }

    [Fact]
    public async Task GetPublishedAsync_VeryLongSearch_FindsNothing()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        await service.SetPublishedAsync(await service.SaveAsync(Draft(cat), author.Id), true);

        // Databases reject long LIKE patterns: SQL Server over 4,000 characters, SQLite (used here) over 50,000.
        var page = await service.GetPublishedAsync(1, 10, null, new string('a', 60_000));

        Assert.Empty(page.Items);
        Assert.Equal(0, page.TotalCount);
    }

    [Fact]
    public async Task GetPublishedBySlugAsync_DraftReturnsNull()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        await service.SaveAsync(Draft(cat), author.Id);

        Assert.Null(await service.GetPublishedBySlugAsync("hello-world", null));
    }

    [Fact]
    public async Task GetPublishedBySlugAsync_ReturnsAverageRatingAndMyReaction()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        var id = await service.SaveAsync(Draft(cat), author.Id);
        await service.SetPublishedAsync(id, true);
        var other = await TestDb.AddUserAsync(db);
        db.Ratings.AddRange(
            new Rating { PostId = id, UserId = author.Id, Stars = 4 },
            new Rating { PostId = id, UserId = other.Id, Stars = 5 });
        db.Reactions.Add(new Reaction { PostId = id, UserId = other.Id, Type = ReactionType.Love });
        await db.SaveChangesAsync();

        var detail = (await service.GetPublishedBySlugAsync("hello-world", other.Id))!;

        Assert.Equal(4.5, detail.AverageRating);
        Assert.Equal(2, detail.RatingCount);
        Assert.Equal(ReactionType.Love, detail.MyReaction);
        Assert.Equal(5, detail.MyRating);
        Assert.Equal(1, detail.ReactionCounts[ReactionType.Love]);
    }

    [Fact]
    public async Task ScheduledPost_IsHiddenUntilItsTime()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        var id = await service.SaveAsync(Draft(cat), author.Id);
        await service.SetPublishedAsync(id, true, DateTime.UtcNow.AddHours(1));

        Assert.Equal(0, (await service.GetPublishedAsync(1, 10, null, null)).TotalCount);
        Assert.Null(await service.GetPublishedBySlugAsync("hello-world", null));
        Assert.True((await service.ListAllAsync()).Single().IsScheduled);

        db.Posts.Find(id)!.PublishedAt = DateTime.UtcNow.AddSeconds(-1); // its time has come
        await db.SaveChangesAsync();

        Assert.Equal(1, (await service.GetPublishedAsync(1, 10, null, null)).TotalCount);
        Assert.NotNull(await service.GetPublishedBySlugAsync("hello-world", null));
        Assert.False((await service.ListAllAsync()).Single().IsScheduled);
    }

    [Fact]
    public async Task SetPublishedAsync_WithoutTime_PublishesScheduledPostNow()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        var id = await service.SaveAsync(Draft(cat), author.Id);
        await service.SetPublishedAsync(id, true, DateTime.UtcNow.AddHours(1));

        await service.SetPublishedAsync(id, true);

        Assert.InRange(db.Posts.Find(id)!.PublishedAt!.Value, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow);
    }

    [Fact]
    public async Task SetPublishedAsync_BackToDraft_ClearsOnlyAFutureDate()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        var id = await service.SaveAsync(Draft(cat), author.Id);
        await service.SetPublishedAsync(id, true, DateTime.UtcNow.AddHours(1));

        await service.SetPublishedAsync(id, false);

        var post = db.Posts.Find(id)!;
        Assert.Equal(PostStatus.Draft, post.Status);
        Assert.Null(post.PublishedAt);

        // A post that was live keeps its date when it is unpublished and published again.
        var original = post.PublishedAt = new DateTime(2026, 1, 5);
        await db.SaveChangesAsync();
        await service.SetPublishedAsync(id, true);
        await service.SetPublishedAsync(id, false);
        await service.SetPublishedAsync(id, true);

        Assert.Equal(original, post.PublishedAt);
    }

    [Fact]
    public async Task SaveAsync_PastPublishTime_RefusedBeforeAnythingIsStored()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        var dto = Draft(cat);
        dto.PublishAt = DateTime.UtcNow.AddMinutes(-1);

        await Assert.ThrowsAsync<ValidationException>(() => service.SaveAsync(dto, author.Id));

        // A stored draft would be duplicated when the author corrects the time and saves again.
        await db.SaveChangesAsync();
        Assert.Empty(await service.ListAllAsync());
    }

    [Fact]
    public async Task SaveAsync_ScheduledPost_MovesToNewTime()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        var id = await service.SaveAsync(Draft(cat), author.Id);
        var first = DateTime.UtcNow.AddHours(1);
        await service.SetPublishedAsync(id, true, first);

        var edit = (await service.GetForEditAsync(id))!;
        Assert.Equal(first, edit.PublishAt);
        edit.PublishAt = null;
        await service.SaveAsync(edit, author.Id);
        Assert.Equal(first, db.Posts.Find(id)!.PublishedAt); // no time given: the schedule stays

        edit.PublishAt = first.AddDays(1);
        await service.SaveAsync(edit, author.Id);
        Assert.Equal(first.AddDays(1), db.Posts.Find(id)!.PublishedAt);
    }

    [Fact]
    public async Task SaveAsync_PostWentLiveWhileEditing_KeepsItsDate()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        var id = await service.SaveAsync(Draft(cat), author.Id);
        await service.SetPublishedAsync(id, true, DateTime.UtcNow.AddHours(1));
        var edit = (await service.GetForEditAsync(id))!;
        var wentLive = db.Posts.Find(id)!.PublishedAt = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();

        edit.PublishAt = wentLive;
        edit.Title = "Fixed typo";
        await service.SaveAsync(edit, author.Id);

        Assert.Equal("Fixed typo", db.Posts.Find(id)!.Title);
        Assert.Equal(wentLive, db.Posts.Find(id)!.PublishedAt);
        Assert.Null((await service.GetForEditAsync(id))!.PublishAt); // a live post has nothing to schedule
    }

    private static PostEditDto Tagged(int categoryId, string tags, string title = "Hello World")
    {
        var dto = Draft(categoryId, title);
        dto.Tags = tags;
        return dto;
    }

    [Fact]
    public async Task SaveAsync_Tags_ReuseExistingIgnoringCase()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;

        await service.SaveAsync(Tagged(cat, "Docker, docker,, "), author.Id);
        var second = await service.SaveAsync(Tagged(cat, "DOCKER"), author.Id);

        Assert.Equal("Docker", db.Tags.Single().Name);
        Assert.Equal("Docker", (await service.GetForEditAsync(second))!.Tags);
    }

    [Fact]
    public async Task SaveAsync_TagsWithTheSameSlug_StaySeparate()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;

        await service.SaveAsync(Tagged(cat, "C#, C++"), author.Id);

        Assert.Equal([("C#", "c"), ("C++", "c-2")], db.Tags.OrderBy(t => t.Slug).AsEnumerable().Select(t => (t.Name, t.Slug)));
    }

    [Fact]
    public async Task SaveAsync_EditReplacesTags_AndRemovesUnusedOnes()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        var id = await service.SaveAsync(Tagged(cat, "a, b"), author.Id);
        db.ChangeTracker.Clear(); // an edit is a new request

        await service.SaveAsync(new PostEditDto { Id = id, Title = "x", CategoryId = cat, Tags = "c, b" }, author.Id);

        Assert.Equal("b, c", (await service.GetForEditAsync(id))!.Tags);
        Assert.Equal(["b", "c"], db.Tags.Select(t => t.Name).OrderBy(n => n));

        await service.SaveAsync(new PostEditDto { Id = id, Title = "x", CategoryId = cat, Tags = null }, author.Id);
        Assert.Empty(db.Tags);
    }

    [Theory]
    [InlineData("1,2,3,4,5,6,7,8,9,10,11")]
    [InlineData("123456789012345678901234567890123456789012345678901")] // 51 characters
    [InlineData("ok, ###")]
    public async Task SaveAsync_InvalidTags_RefusedBeforeAnythingIsStored(string tags)
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;

        await Assert.ThrowsAsync<ValidationException>(() => service.SaveAsync(Tagged(cat, tags), author.Id));

        await db.SaveChangesAsync();
        Assert.Empty(db.Posts);
        Assert.Empty(db.Tags);
    }

    [Fact]
    public async Task TagPage_ShowsOnlyPublicPosts()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        await service.SaveAsync(Tagged(cat, "docker, secret", "Draft"), author.Id);
        var scheduled = await service.SaveAsync(Tagged(cat, "docker, soon", "Scheduled"), author.Id);
        await service.SetPublishedAsync(scheduled, true, DateTime.UtcNow.AddHours(1));
        await service.SetPublishedAsync(await service.SaveAsync(Tagged(cat, "web, docker", "Live"), author.Id), true);
        await service.SetPublishedAsync(await service.SaveAsync(Tagged(cat, "web", "Other"), author.Id), true);

        var page = await service.GetPublishedAsync(1, 10, null, null, "docker");

        Assert.Equal("Live", page.Items.Single().Title);
        Assert.Equal("docker", (await service.GetPublishedTagAsync("docker"))!.Name);
        Assert.Null(await service.GetPublishedTagAsync("secret"));
        Assert.Null(await service.GetPublishedTagAsync("soon"));
        Assert.Null(await service.GetPublishedTagAsync("unknown"));
        Assert.Equal(["docker", "web"], (await service.GetPublishedBySlugAsync("live", null))!.Tags.Select(t => t.Name));
    }

    [Fact]
    public async Task DeleteAsync_PostWithTags_KeepsOtherPostsTags()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        var id = await service.SaveAsync(Tagged(cat, "docker"), author.Id);
        var other = await service.SaveAsync(Tagged(cat, "docker"), author.Id);
        db.ChangeTracker.Clear();

        await service.DeleteAsync(id);

        Assert.Equal("docker", (await service.GetForEditAsync(other))!.Tags);
    }

    [Fact]
    public async Task GetFeedAsync_ReturnsTheNewest20PublicPosts()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        for (var day = 1; day <= 21; day++)
        {
            var id = await service.SaveAsync(Tagged(cat, "web, docker", $"Day {day}"), author.Id);
            await service.SetPublishedAsync(id, true, new DateTime(2026, 1, day));
        }
        await service.SaveAsync(Draft(cat, "Draft"), author.Id);
        await service.SetPublishedAsync(await service.SaveAsync(Draft(cat, "Scheduled"), author.Id), true, DateTime.UtcNow.AddHours(1));

        var feed = await service.GetFeedAsync();

        Assert.Equal(Enumerable.Range(2, 20).Reverse().Select(day => $"Day {day}"), feed.Select(p => p.Title));
        Assert.Equal(["docker", "web"], feed[0].Tags);
        Assert.Equal("General", feed[0].CategoryName);
    }

    [Fact]
    public async Task PostsWithTheSameTime_KeepOneOrderAcrossPages()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        foreach (var title in new[] { "First", "Second", "Third" })
        {
            var id = await service.SaveAsync(Draft(cat, title), author.Id);
            await service.SetPublishedAsync(id, true, new DateTime(2026, 1, 5, 9, 0, 0)); // scheduled times are whole minutes
        }

        var pages = new[] { 1, 2, 3 }.Select(async n => (await service.GetPublishedAsync(n, 1, null, null)).Items.Single().Title);

        Assert.Equal(["Third", "Second", "First"], await Task.WhenAll(pages));
        Assert.Equal(["Third", "Second", "First"], (await service.GetFeedAsync()).Select(p => p.Title));
    }

    [Fact]
    public async Task PublishedPosts_CarryTheirSummaryAndLastChange()
    {
        var (db, service, author, cat) = await SetupAsync();
        using var _ = db;
        var id = await service.SaveAsync(Draft(cat), author.Id);
        await service.SetPublishedAsync(id, true);
        var changed = new DateTime(2030, 1, 2); // unlike the publish date
        db.Posts.Find(id)!.UpdatedAt = changed;
        await db.SaveChangesAsync();

        var listed = (await service.GetPublishedAsync(1, 10, null, null)).Items.Single();
        var detail = (await service.GetPublishedBySlugAsync("hello-world", null))!;

        Assert.Equal(changed, listed.UpdatedAt);
        Assert.Equal(changed, detail.UpdatedAt);
        Assert.Equal("sum", detail.Summary);
    }
}
