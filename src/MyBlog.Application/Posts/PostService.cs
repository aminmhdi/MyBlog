using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Common;
using MyBlog.Domain.Entities;
using MyBlog.Domain.Enums;

namespace MyBlog.Application.Posts;

public class PostService(IAppDbContext db) : IPostService
{
    public async Task<PagedResult<PostSummaryDto>> GetPublishedAsync(int page, int pageSize, string? categorySlug, string? search,
        string? tagSlug = null)
    {
        page = Math.Max(1, page);
        var q = db.Posts.Where(PostQueries.IsPublic());
        if (!string.IsNullOrWhiteSpace(categorySlug)) q = q.Where(p => p.Category.Slug == categorySlug);
        if (!string.IsNullOrWhiteSpace(tagSlug)) q = q.Where(p => p.Tags.Any(t => t.Slug == tagSlug));
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            // No title is longer than 200 characters, and SQL Server fails on patterns over 4,000.
            if (search.Length > 200) return new PagedResult<PostSummaryDto>([], page, pageSize, 0);
            var pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            q = q.Where(p => EF.Functions.Like(p.Title, pattern, "\\"));
        }

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(p => p.PublishedAt).ThenByDescending(p => p.Id) // scheduled posts often share a time
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new PostSummaryDto(p.Id, p.Title, p.Slug, p.Summary, p.CoverImagePath,
                p.Category.Name, p.Category.Slug, p.PublishedAt!.Value, p.UpdatedAt))
            .ToListAsync();
        return new PagedResult<PostSummaryDto>(items, page, pageSize, total);
    }

    public Task<TagDto?> GetPublishedTagAsync(string slug)
    {
        var isPublic = PostQueries.IsPublic();
        return db.Tags.Where(t => t.Slug == slug && t.Posts.AsQueryable().Any(isPublic))
            .Select(t => new TagDto(t.Name, t.Slug))
            .FirstOrDefaultAsync();
    }

    public async Task<PostDetailDto?> GetPublishedBySlugAsync(string slug, Guid? currentUserId)
    {
        var post = await db.Posts.Where(PostQueries.IsPublic()).Where(p => p.Slug == slug)
            .Select(p => new { p.Id, p.Title, p.Slug, p.Summary, p.Content, p.CoverImagePath, p.ShowCover, CategoryName = p.Category.Name,
                CategorySlug = p.Category.Slug, AuthorName = p.Author.DisplayName, p.PublishedAt, p.UpdatedAt,
                Tags = p.Tags.OrderBy(t => t.Name).Select(t => new TagDto(t.Name, t.Slug)).ToList() })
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

        return new PostDetailDto(post.Id, post.Title, post.Slug, post.Summary, post.Content, post.CoverImagePath, post.ShowCover,
            post.CategoryName, post.CategorySlug, post.AuthorName, post.PublishedAt!.Value, post.UpdatedAt, average, ratingCount, reactionCounts,
            myReaction, myRating, post.Tags);
    }

    public async Task<IReadOnlyList<PostFeedDto>> GetFeedAsync() =>
        await db.Posts.Where(PostQueries.IsPublic()).OrderByDescending(p => p.PublishedAt).ThenByDescending(p => p.Id).Take(20)
            .Select(p => new PostFeedDto(p.Title, p.Slug, p.Summary, p.Category.Name, p.PublishedAt!.Value,
                p.Tags.OrderBy(t => t.Name).Select(t => t.Name).ToList()))
            .ToListAsync();

    public async Task<IReadOnlyList<PostAdminRowDto>> ListAllAsync() =>
        await db.Posts.OrderByDescending(p => p.UpdatedAt)
            .Select(p => new PostAdminRowDto(p.Id, p.Title, p.Slug, p.Status, p.Category.Name, p.UpdatedAt, p.PublishedAt))
            .ToListAsync();

    public Task<PostEditDto?> GetForEditAsync(int id)
    {
        var now = DateTime.UtcNow;
        return db.Posts.Where(p => p.Id == id)
            .Select(p => new PostEditDto { Id = p.Id, Title = p.Title, Summary = p.Summary, Content = p.Content,
                CategoryId = p.CategoryId, CoverImagePath = p.CoverImagePath, ShowCover = p.ShowCover,
                Tags = string.Join(", ", p.Tags.OrderBy(t => t.Name).Select(t => t.Name).ToList()),
                PublishAt = p.Status == PostStatus.Published && p.PublishedAt > now ? p.PublishedAt : null })
            .FirstOrDefaultAsync();
    }

    public async Task<int> SaveAsync(PostEditDto dto, Guid authorId)
    {
        var title = (dto.Title ?? "").Trim();
        if (title.Length is 0 or > 200) throw new ValidationException("Title must be 1–200 characters.");
        if (SlugHelper.ToSlug(title).Length == 0) throw new ValidationException("Title must contain letters or digits.");
        var summary = (dto.Summary ?? "").Trim();
        if (summary.Length > 500) throw new ValidationException("Summary must be 500 characters or less.");
        if (!await db.Categories.AnyAsync(c => c.Id == dto.CategoryId)) throw new ValidationException("Pick a category.");
        var tagNames = ParseTags(dto.Tags);

        var now = DateTime.UtcNow;
        var post = dto.Id == 0 ? null : await db.Posts.Include(p => p.Tags).FirstOrDefaultAsync(p => p.Id == dto.Id) ?? throw new ValidationException("Post not found.");
        // A live post keeps its date, also when it went live while the editor was open.
        var live = post is not null && IsLive(post, now);
        if (!live && dto.PublishAt <= now) throw new ValidationException("Pick a publish time in the future.");
        if (post is null)
        {
            post = new Post { Slug = await UniqueSlugAsync(title, s => db.Posts.AnyAsync(p => p.Slug == s)), AuthorId = authorId, Status = PostStatus.Draft, CreatedAt = now };
            db.Posts.Add(post);
        }
        else if (post.Status == PostStatus.Published && !live && dto.PublishAt is not null)
        {
            post.PublishedAt = dto.PublishAt;
        }

        post.Title = title;
        post.Summary = summary;
        post.Content = HtmlContent.Sanitize(dto.Content);
        post.CategoryId = dto.CategoryId;
        post.CoverImagePath = dto.CoverImagePath;
        post.ShowCover = dto.ShowCover;
        post.Tags = await GetOrAddTagsAsync(tagNames);
        post.UpdatedAt = now;
        await db.SaveChangesAsync();
        await db.Tags.Where(t => !t.Posts.Any()).ExecuteDeleteAsync(); // there is no tag admin page to clean up typos
        return post.Id;
    }

    public async Task SetPublishedAsync(int id, bool published, DateTime? publishAt = null)
    {
        var post = await db.Posts.FindAsync(id) ?? throw new ValidationException("Post not found.");
        var now = DateTime.UtcNow;
        if (!published)
        {
            post.Status = PostStatus.Draft;
            if (post.PublishedAt > now) post.PublishedAt = null;
        }
        else if (!IsLive(post, now))
        {
            post.Status = PostStatus.Published;
            // A post that was live before keeps its original date.
            post.PublishedAt = publishAt ?? (post.PublishedAt <= now ? post.PublishedAt : now);
        }
        post.UpdatedAt = now;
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

    private static bool IsLive(Post post, DateTime now) => post.Status == PostStatus.Published && post.PublishedAt <= now;

    private static List<string> ParseTags(string? tags)
    {
        var names = (tags ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (names.Count > 10) throw new ValidationException("A post can have at most 10 tags.");
        if (names.Any(n => n.Length > 50)) throw new ValidationException("Tags must be 50 characters or less.");
        if (names.Any(n => SlugHelper.ToSlug(n).Length == 0)) throw new ValidationException("Tags must contain letters or digits.");
        return names;
    }

    private async Task<List<Tag>> GetOrAddTagsAsync(List<string> names)
    {
        var lower = names.Select(n => n.ToLowerInvariant()).ToList();
        var existing = await db.Tags.Where(t => lower.Contains(t.Name.ToLower())).ToListAsync();
        var tags = new List<Tag>();
        foreach (var name in names)
        {
            var tag = existing.Find(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (tag is null)
            {
                // Local holds the tags added in this loop: "C#" and "C++" both start from the slug "c".
                tag = new Tag { Name = name, Slug = await UniqueSlugAsync(name,
                    async s => db.Tags.Local.Any(t => t.Slug == s) || await db.Tags.AnyAsync(t => t.Slug == s)) };
                db.Tags.Add(tag);
            }
            tags.Add(tag);
        }
        return tags;
    }

    private static async Task<string> UniqueSlugAsync(string text, Func<string, Task<bool>> isTaken)
    {
        var baseSlug = SlugHelper.ToSlug(text);
        var slug = baseSlug;
        for (var i = 2; await isTaken(slug); i++) slug = $"{baseSlug}-{i}";
        return slug;
    }
}
