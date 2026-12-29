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
}
