using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Common;
using MyBlog.Application.Posts;
using MyBlog.Domain.Entities;
using MyBlog.Domain.Enums;

namespace MyBlog.Application.Engagement;

public class EngagementService(IAppDbContext db) : IEngagementService
{
    public async Task SetReactionAsync(int postId, Guid userId, ReactionType? type)
    {
        await EnsurePublishedAsync(postId);
        if (type is { } t && !Enum.IsDefined(t)) throw new ValidationException("Unknown reaction.");
        var existing = await db.Reactions.FirstOrDefaultAsync(r => r.PostId == postId && r.UserId == userId);
        if (type is null)
        {
            if (existing is not null) db.Reactions.Remove(existing);
        }
        else
        {
            existing ??= db.Reactions.Add(new Reaction { PostId = postId, UserId = userId }).Entity;
            existing.Type = type.Value;
            existing.CreatedAt = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
    }

    public async Task SetRatingAsync(int postId, Guid userId, int stars)
    {
        if (stars is < 1 or > 5) throw new ValidationException("Rating must be between 1 and 5.");
        await EnsurePublishedAsync(postId);
        var existing = await db.Ratings.FirstOrDefaultAsync(r => r.PostId == postId && r.UserId == userId);
        if (existing is null)
            db.Ratings.Add(new Rating { PostId = postId, UserId = userId, Stars = stars, CreatedAt = DateTime.UtcNow });
        else
            existing.Stars = stars;
        await db.SaveChangesAsync();
    }

    private async Task EnsurePublishedAsync(int postId)
    {
        if (!await db.Posts.Where(PostQueries.IsPublic()).AnyAsync(p => p.Id == postId))
            throw new ValidationException("Post not found.");
    }
}
