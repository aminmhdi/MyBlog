using MyBlog.Domain.Enums;

namespace MyBlog.Application.Posts;

public record PostSummaryDto(int Id, string Title, string Slug, string Summary, string? CoverImagePath,
    string CategoryName, string CategorySlug, DateTime PublishedAt, DateTime UpdatedAt);

public record PostDetailDto(int Id, string Title, string Slug, string Summary, string Html, string? CoverImagePath, bool ShowCover,
    string CategoryName, string CategorySlug, string AuthorName, DateTime PublishedAt, DateTime UpdatedAt,
    double? AverageRating, int RatingCount, IReadOnlyDictionary<ReactionType, int> ReactionCounts,
    ReactionType? MyReaction, int? MyRating, IReadOnlyList<TagDto> Tags);

public record TagDto(string Name, string Slug);

public record PostFeedDto(string Title, string Slug, string Summary, string CategoryName, DateTime PublishedAt,
    IReadOnlyList<string> Tags);

public class PostEditDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Content { get; set; } = "";
    public int CategoryId { get; set; }
    /// <summary>Tag names separated by commas.</summary>
    public string? Tags { get; set; }
    public string? CoverImagePath { get; set; }
    public bool ShowCover { get; set; } = true;
    /// <summary>When a scheduled post goes live (UTC); null for drafts and live posts.</summary>
    public DateTime? PublishAt { get; set; }
}

public record PostAdminRowDto(int Id, string Title, string Slug, PostStatus Status, string CategoryName, DateTime UpdatedAt,
    DateTime? PublishedAt)
{
    public bool IsScheduled => Status == PostStatus.Published && PublishedAt > DateTime.UtcNow;
}
