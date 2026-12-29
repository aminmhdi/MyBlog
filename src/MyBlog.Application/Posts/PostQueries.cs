using System.Linq.Expressions;
using MyBlog.Domain.Entities;
using MyBlog.Domain.Enums;

namespace MyBlog.Application.Posts;

public static class PostQueries
{
    /// <summary>The one rule for what readers can see. A scheduled post is Published with a date in the future.</summary>
    public static Expression<Func<Post, bool>> IsPublic()
    {
        var now = DateTime.UtcNow;
        return p => p.Status == PostStatus.Published && p.PublishedAt <= now;
    }
}
