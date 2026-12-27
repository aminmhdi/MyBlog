using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Common;
using MyBlog.Domain.Entities;
using MyBlog.Domain.Enums;

namespace MyBlog.Application.Comments;

public class CommentService(IAppDbContext db) : ICommentService
{
    public async Task<IReadOnlyList<CommentThreadDto>> GetThreadsAsync(int postId)
    {
        var rows = await db.Comments.Where(c => c.PostId == postId && !c.IsHidden)
            .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
            .Select(c => new { c.Id, c.ParentCommentId, c.UserId, Name = c.User != null ? c.User.DisplayName : "",
                c.Body, c.CreatedAt, c.IsDeleted })
            .ToListAsync();

        var dtos = rows.ToDictionary(r => r.Id, r => new CommentDto(r.Id, r.UserId, r.IsDeleted ? "" : r.Name,
            r.IsDeleted ? "[deleted]" : r.Body, r.CreatedAt, r.IsDeleted));

        return rows.Where(r => r.ParentCommentId is null)
            .Select(r => new CommentThreadDto(dtos[r.Id],
                rows.Where(x => x.ParentCommentId == r.Id).Select(x => dtos[x.Id]).ToList()))
            .ToList();
    }

    public async Task<int> AddAsync(int postId, Guid userId, string body, int? replyToCommentId)
    {
        body = (body ?? "").Trim();
        if (body.Length == 0) throw new ValidationException("Comment must not be empty.");
        if (!await db.Posts.AnyAsync(p => p.Id == postId && p.Status == PostStatus.Published))
            throw new ValidationException("Post not found.");

        int? parentId = null;
        if (replyToCommentId is { } replyTo)
        {
            var target = await db.Comments.Where(c => c.Id == replyTo)
                .Select(c => new { c.PostId, c.ParentCommentId, c.IsDeleted, c.IsHidden,
                    Name = c.User != null ? c.User.DisplayName : null })
                .FirstOrDefaultAsync();
            if (target is null || target.PostId != postId || target.IsHidden)
                throw new ValidationException("The comment you replied to no longer exists.");
            parentId = target.ParentCommentId ?? replyTo; // threads are one level deep
            if (!target.IsDeleted && !string.IsNullOrEmpty(target.Name)) body = $"@{target.Name} {body}";
        }

        if (body.Length > 4000) throw new ValidationException("Comment must be 4000 characters or less.");

        var comment = new Comment { PostId = postId, UserId = userId, ParentCommentId = parentId, Body = body, CreatedAt = DateTime.UtcNow };
        db.Comments.Add(comment);
        await db.SaveChangesAsync();
        return comment.Id;
    }

    public async Task DeleteAsync(int commentId, Guid actingUserId, bool isAdmin)
    {
        var comment = await db.Comments.FirstOrDefaultAsync(c => c.Id == commentId)
                      ?? throw new ValidationException("Comment not found.");
        if (!isAdmin && comment.UserId != actingUserId) throw new UnauthorizedAccessException();

        if (await db.Comments.AnyAsync(c => c.ParentCommentId == commentId))
        {
            comment.IsDeleted = true;
            comment.Body = "";
            comment.UserId = null;
        }
        else
        {
            db.Comments.Remove(comment);
            if (comment.ParentCommentId is { } parentId)
            {
                var parent = await db.Comments.FirstAsync(c => c.Id == parentId);
                var siblings = await db.Comments.CountAsync(c => c.ParentCommentId == parentId);
                if (parent.IsDeleted && siblings == 1) db.Comments.Remove(parent);
            }
        }
        await db.SaveChangesAsync();
    }

    public async Task SetHiddenAsync(int commentId, bool hidden)
    {
        var comment = await db.Comments.FindAsync(commentId) ?? throw new ValidationException("Comment not found.");
        comment.IsHidden = hidden;
        await db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<CommentAdminRowDto>> ListForAdminAsync(int? postId, int? take = null) =>
        await db.Comments.Where(c => !c.IsDeleted && (postId == null || c.PostId == postId))
            .OrderByDescending(c => c.CreatedAt)
            .Join(db.Posts, c => c.PostId, p => p.Id, (c, p) => new CommentAdminRowDto(c.Id, c.PostId, p.Title,
                c.User != null ? c.User.DisplayName : "", c.Body, c.CreatedAt, c.IsHidden, c.ParentCommentId != null))
            .Take(take ?? int.MaxValue)
            .ToListAsync();
}
