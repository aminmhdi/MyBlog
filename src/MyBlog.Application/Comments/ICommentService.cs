namespace MyBlog.Application.Comments;

public interface ICommentService
{
    Task<IReadOnlyList<CommentThreadDto>> GetThreadsAsync(int postId);
    Task<int> AddAsync(int postId, Guid userId, string body, int? replyToCommentId);
    Task DeleteAsync(int commentId, Guid actingUserId, bool isAdmin);
    Task SetHiddenAsync(int commentId, bool hidden);
    Task<IReadOnlyList<CommentAdminRowDto>> ListForAdminAsync(int? postId, int? take = null);
}
