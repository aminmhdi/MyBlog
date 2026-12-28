using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Comments;
using MyBlog.Application.Common;
using MyBlog.Application.Posts;

namespace MyBlog.Application.Users;

public class UserDataService(IAppDbContext db, ICommentService comments, IPostService posts) : IUserDataService
{
    public async Task DeleteUserDataAsync(Guid userId, bool deletePosts = false)
    {
        // Posts keep their author (Restrict FK), so the account can't be deleted while it owns posts. Checked before anything is removed.
        var postIds = await db.Posts.Where(p => p.AuthorId == userId).Select(p => p.Id).ToListAsync();
        if (postIds.Count > 0 && !deletePosts)
            throw new ValidationException("You have written posts. Delete them or ask another admin to take them over before deleting your account.");
        foreach (var id in postIds) await posts.DeleteAsync(id);

        // Replies first, so a top-level comment whose only replies are the user's own is removed, not left as a placeholder.
        var ids = await db.Comments.Where(c => c.UserId == userId)
            .OrderByDescending(c => c.ParentCommentId != null).Select(c => c.Id).ToListAsync();
        foreach (var id in ids) await comments.DeleteAsync(id, userId, isAdmin: true);

        await db.Reactions.Where(r => r.UserId == userId).ExecuteDeleteAsync();
        await db.Ratings.Where(r => r.UserId == userId).ExecuteDeleteAsync();
        await db.PageVisits.Where(v => v.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.UserId, (Guid?)null));
    }
}
