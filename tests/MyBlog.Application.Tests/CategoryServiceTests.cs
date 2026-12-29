using MyBlog.Application.Categories;
using MyBlog.Application.Common;
using MyBlog.Domain.Entities;
using MyBlog.Domain.Enums;

namespace MyBlog.Application.Tests;

public class CategoryServiceTests
{
    [Fact]
    public async Task CategoryDelete_WithPosts_Throws()
    {
        using var db = TestDb.Create();
        var (_, post) = await TestDb.SeedPostAsync(db);
        var service = new CategoryService(db);

        await Assert.ThrowsAsync<ValidationException>(() => service.DeleteAsync(post.CategoryId));
    }

    [Fact]
    public async Task Create_GeneratesSlug_AndListCountsPosts()
    {
        using var db = TestDb.Create();
        var service = new CategoryService(db);

        var id = await service.CreateAsync("Dot Net");
        var list = await service.ListAsync();

        Assert.Equal("dot-net", list.Single(c => c.Id == id).Slug);
        Assert.Equal(0, list.Single(c => c.Id == id).PostCount);
    }

    [Fact]
    public async Task ListWithLatestPost_PicksNewestPublished_AndSkipsCategoriesWithoutOne()
    {
        using var db = TestDb.Create();
        var author = await TestDb.AddUserAsync(db);
        Post NewPost(string slug, int day, PostStatus status = PostStatus.Published) => new()
        {
            Title = slug, Slug = slug, AuthorId = author.Id, Status = status, PublishedAt = new DateTime(2026, 1, day),
        };
        db.Categories.AddRange(
            new Category { Name = "Web", Slug = "web", Posts = [NewPost("web-only", 9)] },
            // An unpublished post keeps its date, so the newest date here belongs to a draft.
            new Category { Name = "Dot Net", Slug = "dot-net", Posts = [NewPost("old", 1), NewPost("new", 5), NewPost("mid", 3), NewPost("draft", 8, PostStatus.Draft)] },
            new Category { Name = "Drafts", Slug = "drafts", Posts = [NewPost("hidden", 7, PostStatus.Draft)] },
            new Category { Name = "Empty", Slug = "empty" });
        await db.SaveChangesAsync();

        var list = await new CategoryService(db).ListWithLatestPostAsync();

        Assert.Equal([("dot-net", 3, "new"), ("web", 1, "web-only")],
            list.Select(c => (c.Category.Slug, c.Category.PostCount, c.LatestPost.Slug)));
    }

    [Fact]
    public async Task ScheduledPosts_AreNotCountedOrListed()
    {
        using var db = TestDb.Create();
        await TestDb.SeedPostAsync(db, publishedAt: DateTime.UtcNow.AddHours(1));
        var service = new CategoryService(db);

        Assert.Empty(await service.ListWithLatestPostAsync());
        Assert.Equal(0, (await service.ListAsync()).Single().PostCount);
        Assert.Equal(0, (await service.GetBySlugAsync("general"))!.PostCount);

        var (_, live) = await TestDb.SeedPostAsync(db);

        var (category, latest) = (await service.ListWithLatestPostAsync()).Single();
        Assert.Equal(1, category.PostCount);
        Assert.Equal(live.Slug, latest.Slug);
    }
}
