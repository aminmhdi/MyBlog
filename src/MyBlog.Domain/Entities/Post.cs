using MyBlog.Domain.Enums;

namespace MyBlog.Domain.Entities;

public class Post
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Content { get; set; } = "";
    public string? CoverImagePath { get; set; }
    /// <summary>Whether the post's own page shows the cover; lists and link previews always do.</summary>
    public bool ShowCover { get; set; } = true;
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public List<Tag> Tags { get; set; } = [];
    public Guid AuthorId { get; set; }
    public User Author { get; set; } = null!;
    public PostStatus Status { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
