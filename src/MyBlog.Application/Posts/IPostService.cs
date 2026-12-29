using MyBlog.Application.Common;

namespace MyBlog.Application.Posts;

public interface IPostService
{
    Task<PagedResult<PostSummaryDto>> GetPublishedAsync(int page, int pageSize, string? categorySlug, string? search,
        string? tagSlug = null);
    /// <summary>Null when no public post has the tag, so the tags of drafts stay private.</summary>
    Task<TagDto?> GetPublishedTagAsync(string slug);
    Task<PostDetailDto?> GetPublishedBySlugAsync(string slug, Guid? currentUserId);
    /// <summary>The newest 20 public posts, for the RSS feed.</summary>
    Task<IReadOnlyList<PostFeedDto>> GetFeedAsync();
    Task<IReadOnlyList<PostAdminRowDto>> ListAllAsync();
    Task<PostEditDto?> GetForEditAsync(int id);
    Task<int> SaveAsync(PostEditDto dto, Guid authorId);
    /// <summary>Publishes a post now, or at <paramref name="publishAt"/> (UTC); or moves it back to drafts.</summary>
    Task SetPublishedAsync(int id, bool published, DateTime? publishAt = null);
    Task DeleteAsync(int id);
}
