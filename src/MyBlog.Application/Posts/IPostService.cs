using MyBlog.Application.Common;

namespace MyBlog.Application.Posts;

public interface IPostService
{
    Task<PagedResult<PostSummaryDto>> GetPublishedAsync(int page, int pageSize, string? categorySlug, string? search);
    Task<PostDetailDto?> GetPublishedBySlugAsync(string slug, Guid? currentUserId);
    Task<IReadOnlyList<PostAdminRowDto>> ListAllAsync();
    Task<PostEditDto?> GetForEditAsync(int id);
    Task<int> SaveAsync(PostEditDto dto, Guid authorId);
    Task SetPublishedAsync(int id, bool published);
    Task DeleteAsync(int id);
}
