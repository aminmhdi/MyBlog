using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Comments;
using MyBlog.Application.Common;
using MyBlog.Domain.Entities;
using MyBlog.Domain.Enums;

namespace MyBlog.Application.Tests;

public class CommentServiceTests
{
    [Fact]
    public async Task Add_ReplyToReply_AttachesToTopLevel()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);
        var bob = await TestDb.AddUserAsync(db, "Bob");
        var service = new CommentService(db);

        var a = await service.AddAsync(post.Id, user.Id, "top", null);
        var b = await service.AddAsync(post.Id, bob.Id, "first reply", a);
        var c = await service.AddAsync(post.Id, user.Id, "second reply", b);

        var reply = await db.Comments.SingleAsync(x => x.Id == c);
        Assert.Equal(a, reply.ParentCommentId);
        Assert.StartsWith("@Bob ", reply.Body);
    }

    [Fact]
    public async Task Add_ParentOnOtherPost_Throws()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);
        var (_, otherPost) = await TestDb.SeedPostAsync(db);
        var service = new CommentService(db);
        var a = await service.AddAsync(post.Id, user.Id, "top", null);

        await Assert.ThrowsAsync<ValidationException>(() => service.AddAsync(otherPost.Id, user.Id, "x", a));
    }

    [Fact]
    public async Task Add_EmptyBody_Throws()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);

        await Assert.ThrowsAsync<ValidationException>(() => new CommentService(db).AddAsync(post.Id, user.Id, "   ", null));
    }

    [Fact]
    public async Task Add_ToDraftPost_Throws()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db, PostStatus.Draft);

        await Assert.ThrowsAsync<ValidationException>(() => new CommentService(db).AddAsync(post.Id, user.Id, "hi", null));
    }

    [Fact]
    public async Task Add_ToScheduledPost_Throws()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db, publishedAt: DateTime.UtcNow.AddHours(1));

        await Assert.ThrowsAsync<ValidationException>(() => new CommentService(db).AddAsync(post.Id, user.Id, "hi", null));
    }

    [Fact]
    public async Task Delete_WithReplies_LeavesPlaceholder()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);
        var service = new CommentService(db);
        var a = await service.AddAsync(post.Id, user.Id, "top", null);
        await service.AddAsync(post.Id, user.Id, "reply", a);

        await service.DeleteAsync(a, user.Id, isAdmin: false);

        var row = await db.Comments.SingleAsync(x => x.Id == a);
        Assert.True(row.IsDeleted);
        Assert.Equal("", row.Body);
        Assert.Null(row.UserId);
        var thread = (await service.GetThreadsAsync(post.Id)).Single();
        Assert.Equal("[deleted]", thread.Comment.Body);
        Assert.Single(thread.Replies);
    }

    [Fact]
    public async Task Delete_WithoutReplies_RemovesRow()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);
        var service = new CommentService(db);
        var a = await service.AddAsync(post.Id, user.Id, "top", null);

        await service.DeleteAsync(a, user.Id, isAdmin: false);

        Assert.False(await db.Comments.AnyAsync());
    }

    [Fact]
    public async Task Delete_LastReplyOfPlaceholder_RemovesPlaceholder()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);
        var service = new CommentService(db);
        var a = await service.AddAsync(post.Id, user.Id, "top", null);
        var r = await service.AddAsync(post.Id, user.Id, "reply", a);
        await service.DeleteAsync(a, user.Id, false);

        await service.DeleteAsync(r, user.Id, false);

        Assert.False(await db.Comments.AnyAsync());
    }

    [Fact]
    public async Task Delete_ByOtherNonAdmin_ThrowsUnauthorized()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);
        var other = await TestDb.AddUserAsync(db);
        var service = new CommentService(db);
        var a = await service.AddAsync(post.Id, user.Id, "top", null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.DeleteAsync(a, other.Id, false));
    }

    [Fact]
    public async Task GetThreads_ExcludesHidden()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);
        var service = new CommentService(db);
        var a = await service.AddAsync(post.Id, user.Id, "visible", null);
        var b = await service.AddAsync(post.Id, user.Id, "hidden", null);

        await service.SetHiddenAsync(b, true);

        Assert.Equal(a, (await service.GetThreadsAsync(post.Id)).Single().Comment.Id);
    }

    [Fact]
    public async Task ListForAdmin_Take_ReturnsNewestFirst()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);
        var day = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        db.Comments.AddRange(
            new Comment { PostId = post.Id, UserId = user.Id, Body = "middle", CreatedAt = day.AddDays(1) },
            new Comment { PostId = post.Id, UserId = user.Id, Body = "newest", CreatedAt = day.AddDays(2) },
            new Comment { PostId = post.Id, UserId = user.Id, Body = "oldest", CreatedAt = day });
        await db.SaveChangesAsync();

        var rows = await new CommentService(db).ListForAdminAsync(null, take: 2);

        Assert.Equal(["newest", "middle"], rows.Select(r => r.Body));
    }
}

public class CommentReplyValidationTests
{
    [Fact]
    public async Task Add_EmptyReply_Throws()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);
        var service = new CommentService(db);
        var a = await service.AddAsync(post.Id, user.Id, "top", null);

        await Assert.ThrowsAsync<ValidationException>(() => service.AddAsync(post.Id, user.Id, " ", a));
    }
}
