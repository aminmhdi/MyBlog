namespace MyBlog.Application.Comments;

public record CommentDto(int Id, Guid? UserId, string AuthorName, string Body, DateTime CreatedAt, bool IsDeleted);

public record CommentThreadDto(CommentDto Comment, IReadOnlyList<CommentDto> Replies);

public record CommentAdminRowDto(int Id, int PostId, string PostTitle, string AuthorName, string Body,
    DateTime CreatedAt, bool IsHidden, bool IsReply);
