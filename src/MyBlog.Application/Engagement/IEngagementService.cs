using MyBlog.Domain.Enums;

namespace MyBlog.Application.Engagement;

public interface IEngagementService
{
    /// <summary>Sets the user's reaction; null removes it.</summary>
    Task SetReactionAsync(int postId, Guid userId, ReactionType? type);
    Task SetRatingAsync(int postId, Guid userId, int stars);
}
