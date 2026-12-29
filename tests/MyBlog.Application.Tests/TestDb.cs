using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MyBlog.Domain.Entities;
using MyBlog.Domain.Enums;
using MyBlog.Infrastructure.Persistence;

namespace MyBlog.Application.Tests;

public static class TestDb
{
    public static AppDbContext Create()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open(); // the in-memory database lives as long as this connection
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options);
        db.Database.EnsureCreated();
        return db;
    }

    public static async Task<User> AddUserAsync(AppDbContext db, string name = "Reader")
    {
        var user = new User { UserName = name + Guid.NewGuid().ToString("N"), DisplayName = name, CreatedAt = DateTime.UtcNow };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public static async Task<(User user, Post post)> SeedPostAsync(AppDbContext db, PostStatus status = PostStatus.Published,
        DateTime? publishedAt = null)
    {
        var user = await AddUserAsync(db);
        var category = await db.Categories.FirstOrDefaultAsync() ?? new Category { Name = "General", Slug = "general" };
        var post = new Post
        {
            Title = "Post", Slug = "post-" + Guid.NewGuid().ToString("N"), Summary = "s", Content = "<p>c</p>",
            Category = category, AuthorId = user.Id, Status = status,
            PublishedAt = publishedAt ?? (status == PostStatus.Published ? DateTime.UtcNow : null),
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
        };
        db.Posts.Add(post);
        await db.SaveChangesAsync();
        return (user, post);
    }
}
