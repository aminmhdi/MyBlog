using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Comments;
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

        await new UserDataService(db, comments).DeleteUserDataAsync(leaver.Id);

        Assert.False(await db.Reactions.AnyAsync(r => r.UserId == leaver.Id));
        Assert.False(await db.Ratings.AnyAsync(r => r.UserId == leaver.Id));
        Assert.False(await db.PageVisits.AnyAsync(v => v.UserId == leaver.Id));
        Assert.False(await db.Comments.AnyAsync(c => c.Id == lonely));
        Assert.True((await db.Comments.SingleAsync(c => c.Id == withReply)).IsDeleted);
        Assert.False(await db.Comments.AnyAsync(c => c.UserId == leaver.Id));
    }
}
