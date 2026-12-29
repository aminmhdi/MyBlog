using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Common;
using MyBlog.Domain.Entities;
using MyBlog.Domain.Enums;

namespace MyBlog.Application.Posts;

public class PostService(IAppDbContext db) : IPostService
{
    public async Task<PagedResult<PostSummaryDto>> GetPublishedAsync(int page, int pageSize, string? categorySlug, string? search)
    {
        page = Math.Max(1, page);
        var q = db.Posts.Where(p => p.Status == PostStatus.Published);
        if (!string.IsNullOrWhiteSpace(categorySlug)) q = q.Where(p => p.Category.Slug == categorySlug);
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            // No title is longer than 200 characters, and SQL Server fails on patterns over 4,000.
            if (search.Length > 200) return new PagedResult<PostSummaryDto>([], page, pageSize, 0);
            var pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            q = q.Where(p => EF.Functions.Like(p.Title, pattern, "\\"));
        }

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(p => p.PublishedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new PostSummaryDto(p.Id, p.Title, p.Slug, p.Summary, p.CoverImagePath,
                p.Category.Name, p.Category.Slug, p.PublishedAt!.Value))
            .ToListAsync();
        return new PagedResult<PostSummaryDto>(items, page, pageSize, total);
    }

    public async Task<PostDetailDto?> GetPublishedBySlugAsync(string slug, Guid? currentUserId)
    {
        var post = await db.Posts.Where(p => p.Slug == slug && p.Status == PostStatus.Published)
            .Select(p => new { p.Id, p.Title, p.Slug, p.Content, p.CoverImagePath, CategoryName = p.Category.Name,
                CategorySlug = p.Category.Slug, AuthorName = p.Author.DisplayName, p.PublishedAt })
            .FirstOrDefaultAsync();
        if (post is null) return null;

        var ratings = db.Ratings.Where(r => r.PostId == post.Id);
        var ratingCount = await ratings.CountAsync();
        double? average = ratingCount == 0 ? null : await ratings.AverageAsync(r => (double)r.Stars);
        var reactionCounts = await db.Reactions.Where(r => r.PostId == post.Id)
            .GroupBy(r => r.Type).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        ReactionType? myReaction = null;
        int? myRating = null;
        if (currentUserId is { } uid)
        {
            myReaction = await db.Reactions.Where(r => r.PostId == post.Id && r.UserId == uid)
                .Select(r => (ReactionType?)r.Type).FirstOrDefaultAsync();
            myRating = await ratings.Where(r => r.UserId == uid).Select(r => (int?)r.Stars).FirstOrDefaultAsync();
        }

        return new PostDetailDto(post.Id, post.Title, post.Slug, post.Content, post.CoverImagePath, post.CategoryName,
            post.CategorySlug, post.AuthorName, post.PublishedAt!.Value, average, ratingCount, reactionCounts,
            myReaction, myRating);
    }

    public async Task<IReadOnlyList<PostAdminRowDto>> ListAllAsync() =>
        await db.Posts.OrderByDescending(p => p.UpdatedAt)
            .Select(p => new PostAdminRowDto(p.Id, p.Title, p.Slug, p.Status, p.Category.Name, p.UpdatedAt))
            .ToListAsync();

    public Task<PostEditDto?> GetForEditAsync(int id) =>
        db.Posts.Where(p => p.Id == id)
            .Select(p => new PostEditDto { Id = p.Id, Title = p.Title, Summary = p.Summary, Content = p.Content,
                CategoryId = p.CategoryId, CoverImagePath = p.CoverImagePath })
            .FirstOrDefaultAsync();

    public async Task<int> SaveAsync(PostEditDto dto, Guid authorId)
    {
        var title = (dto.Title ?? "").Trim();
        if (title.Length is 0 or > 200) throw new ValidationException("Title must be 1–200 characters.");
        if (SlugHelper.ToSlug(title).Length == 0) throw new ValidationException("Title must contain letters or digits.");
        var summary = (dto.Summary ?? "").Trim();
        if (summary.Length > 500) throw new ValidationException("Summary must be 500 characters or less.");
        if (!await db.Categories.AnyAsync(c => c.Id == dto.CategoryId)) throw new ValidationException("Pick a category.");

        var now = DateTime.UtcNow;
        Post post;
        if (dto.Id == 0)
        {
            post = new Post { Slug = await UniqueSlugAsync(title), AuthorId = authorId, Status = PostStatus.Draft, CreatedAt = now };
            db.Posts.Add(post);
        }
        else
        {
            post = await db.Posts.FindAsync(dto.Id) ?? throw new ValidationException("Post not found.");
        }

        post.Title = title;
        post.Summary = summary;
        post.Content = HtmlContent.Sanitize(dto.Content);
        post.CategoryId = dto.CategoryId;
        post.CoverImagePath = dto.CoverImagePath;
        post.UpdatedAt = now;
        await db.SaveChangesAsync();
        return post.Id;
    }

    public async Task SetPublishedAsync(int id, bool published)
    {
        var post = await db.Posts.FindAsync(id) ?? throw new ValidationException("Post not found.");
        post.Status = published ? PostStatus.Published : PostStatus.Draft;
        if (published) post.PublishedAt ??= DateTime.UtcNow;
        post.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var post = await db.Posts.FindAsync(id) ?? throw new ValidationException("Post not found.");
        // Replies reference their parent with Restrict, so detach threads before the cascade removes comments.
        await db.Comments.Where(c => c.PostId == id && c.ParentCommentId != null)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.ParentCommentId, (int?)null));
        db.Posts.Remove(post);
        await db.SaveChangesAsync();
    }

    private async Task<string> UniqueSlugAsync(string title)
    {
        var baseSlug = SlugHelper.ToSlug(title);
        var slug = baseSlug;
        for (var i = 2; await db.Posts.AnyAsync(p => p.Slug == slug); i++) slug = $"{baseSlug}-{i}";
        return slug;
    }
}
