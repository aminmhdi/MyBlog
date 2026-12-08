using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Comments;
using MyBlog.Application.Common;

namespace MyBlog.Application.Users;

public class UserDataService(IAppDbContext db, ICommentService comments) : IUserDataService
{
    public async Task DeleteUserDataAsync(Guid userId)
    {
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
