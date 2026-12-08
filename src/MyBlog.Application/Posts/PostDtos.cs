using MyBlog.Domain.Enums;

namespace MyBlog.Application.Posts;

public record PostSummaryDto(int Id, string Title, string Slug, string Summary, string? CoverImagePath,
    string CategoryName, string CategorySlug, DateTime PublishedAt);

public record PostDetailDto(int Id, string Title, string Slug, string Html, string? CoverImagePath,
    string CategoryName, string CategorySlug, string AuthorName, DateTime PublishedAt,
    double? AverageRating, int RatingCount, IReadOnlyDictionary<ReactionType, int> ReactionCounts,
    ReactionType? MyReaction, int? MyRating);

public class PostEditDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Content { get; set; } = "";
    public int CategoryId { get; set; }
    public string? CoverImagePath { get; set; }
}

public record PostAdminRowDto(int Id, string Title, string Slug, PostStatus Status, string CategoryName, DateTime UpdatedAt);
