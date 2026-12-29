using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Common;
using MyBlog.Application.Engagement;
using MyBlog.Domain.Enums;

namespace MyBlog.Application.Tests;

public class EngagementServiceTests
{
    [Fact]
    public async Task SetReaction_Twice_KeepsOneRowWithLatestType()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);
        var service = new EngagementService(db);

        await service.SetReactionAsync(post.Id, user.Id, ReactionType.Like);
        await service.SetReactionAsync(post.Id, user.Id, ReactionType.Wow);

        Assert.Equal(ReactionType.Wow, (await db.Reactions.SingleAsync()).Type);
    }

    [Fact]
    public async Task SetReaction_Null_Removes()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);
        var service = new EngagementService(db);
        await service.SetReactionAsync(post.Id, user.Id, ReactionType.Like);

        await service.SetReactionAsync(post.Id, user.Id, null);

        Assert.False(await db.Reactions.AnyAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task SetRating_OutOfRange_Throws(int stars)
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);

        await Assert.ThrowsAsync<ValidationException>(() => new EngagementService(db).SetRatingAsync(post.Id, user.Id, stars));
    }

    [Fact]
    public async Task SetRating_Twice_UpdatesStars()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);
        var service = new EngagementService(db);

        await service.SetRatingAsync(post.Id, user.Id, 2);
        await service.SetRatingAsync(post.Id, user.Id, 5);

        Assert.Equal(5, (await db.Ratings.SingleAsync()).Stars);
    }

    [Fact]
    public async Task SetRating_DraftPost_Throws()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db, PostStatus.Draft);

        await Assert.ThrowsAsync<ValidationException>(() => new EngagementService(db).SetRatingAsync(post.Id, user.Id, 3));
    }

    [Fact]
    public async Task SetRating_ScheduledPost_Throws()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db, publishedAt: DateTime.UtcNow.AddHours(1));

        await Assert.ThrowsAsync<ValidationException>(() => new EngagementService(db).SetRatingAsync(post.Id, user.Id, 3));
    }

    [Fact]
    public async Task SetReaction_DraftPost_Throws()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db, PostStatus.Draft);

        await Assert.ThrowsAsync<ValidationException>(() => new EngagementService(db).SetReactionAsync(post.Id, user.Id, ReactionType.Like));
    }
}
