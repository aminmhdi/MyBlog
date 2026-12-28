using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Comments;
using MyBlog.Application.Common;
using MyBlog.Application.Posts;
using MyBlog.Application.Users;
using MyBlog.Domain.Entities;
using MyBlog.Domain.Enums;

namespace MyBlog.Application.Tests;

public class UserDataServiceTests
{
    [Fact]
    public async Task DeleteUserData_RemovesReactionsRatings_NullsVisits_PlaceholdersCommentsWithReplies()
    {
        using var db = TestDb.Create();
        var (_, post) = await TestDb.SeedPostAsync(db);
        var leaver = await TestDb.AddUserAsync(db, "Leaver");
        var other = await TestDb.AddUserAsync(db, "Other");
        var comments = new CommentService(db);
        var withReply = await comments.AddAsync(post.Id, leaver.Id, "has reply", null);
        await comments.AddAsync(post.Id, other.Id, "reply", withReply);
        var lonely = await comments.AddAsync(post.Id, leaver.Id, "no reply", null);
        db.Reactions.Add(new Reaction { PostId = post.Id, UserId = leaver.Id, Type = ReactionType.Like });
        db.Ratings.Add(new Rating { PostId = post.Id, UserId = leaver.Id, Stars = 3 });
        db.PageVisits.Add(new PageVisit { Path = "/", VisitorHash = "h", UserId = leaver.Id, VisitedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();

        await new UserDataService(db, comments, new PostService(db)).DeleteUserDataAsync(leaver.Id);

        Assert.False(await db.Reactions.AnyAsync(r => r.UserId == leaver.Id));
        Assert.False(await db.Ratings.AnyAsync(r => r.UserId == leaver.Id));
        Assert.False(await db.PageVisits.AnyAsync(v => v.UserId == leaver.Id));
        Assert.False(await db.Comments.AnyAsync(c => c.Id == lonely));
        Assert.True((await db.Comments.SingleAsync(c => c.Id == withReply)).IsDeleted);
        Assert.False(await db.Comments.AnyAsync(c => c.UserId == leaver.Id));
    }

    [Fact]
    public async Task DeleteUserData_AuthorOfPosts_ThrowsAndDeletesNothing()
    {
        using var db = TestDb.Create();
        var (author, post) = await TestDb.SeedPostAsync(db); // the seeded user is the post's author
        var comments = new CommentService(db);
        await comments.AddAsync(post.Id, author.Id, "mine", null);
        db.Ratings.Add(new Rating { PostId = post.Id, UserId = author.Id, Stars = 5 });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<ValidationException>(() => new UserDataService(db, comments, new PostService(db)).DeleteUserDataAsync(author.Id));

        Assert.True(await db.Comments.AnyAsync(c => c.UserId == author.Id));
        Assert.True(await db.Ratings.AnyAsync(r => r.UserId == author.Id));
    }

    [Fact]
    public async Task DeleteUserData_DeletePosts_RemovesPostsWithEverythingOnThem_KeepsOthersContent()
    {
        using var db = TestDb.Create();
        var (author, post) = await TestDb.SeedPostAsync(db);
        var (other, othersPost) = await TestDb.SeedPostAsync(db);
        db.Posts.Add(new Post { Title = "Draft", Slug = "draft", CategoryId = post.CategoryId, AuthorId = author.Id });
        var comments = new CommentService(db);
        var thread = await comments.AddAsync(post.Id, other.Id, "on the author's post", null);
        await comments.AddAsync(post.Id, other.Id, "reply", thread);
        await comments.AddAsync(othersPost.Id, author.Id, "by the author", null);
        var kept = await comments.AddAsync(othersPost.Id, other.Id, "kept", null);
        db.Ratings.Add(new Rating { PostId = post.Id, UserId = other.Id, Stars = 5 });
        db.Reactions.Add(new Reaction { PostId = othersPost.Id, UserId = author.Id, Type = ReactionType.Like });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear(); // as in a real request, so the database's own foreign keys are what is tested

        await new UserDataService(db, comments, new PostService(db)).DeleteUserDataAsync(author.Id, deletePosts: true);
        await db.Users.Where(u => u.Id == author.Id).ExecuteDeleteAsync(); // fails if anything still points to the user

        Assert.Equal(othersPost.Id, (await db.Posts.SingleAsync()).Id);
        Assert.Equal(kept, (await db.Comments.SingleAsync()).Id);
        Assert.False(await db.Ratings.AnyAsync());
        Assert.False(await db.Reactions.AnyAsync());
        Assert.Equal(other.Id, (await db.Users.SingleAsync()).Id);
    }
}
