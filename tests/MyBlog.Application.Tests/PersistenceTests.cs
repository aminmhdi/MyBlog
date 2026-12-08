using Microsoft.EntityFrameworkCore;
using MyBlog.Domain.Entities;
using MyBlog.Domain.Enums;

namespace MyBlog.Application.Tests;

public class PersistenceTests
{
    [Fact]
    public async Task DuplicateReactionForSameUserAndPost_IsRejectedByDatabase()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);

        db.Reactions.Add(new Reaction { PostId = post.Id, UserId = user.Id, Type = ReactionType.Like });
        db.Reactions.Add(new Reaction { PostId = post.Id, UserId = user.Id, Type = ReactionType.Love });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
