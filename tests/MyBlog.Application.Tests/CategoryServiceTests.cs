using MyBlog.Application.Categories;
using MyBlog.Application.Common;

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
}
