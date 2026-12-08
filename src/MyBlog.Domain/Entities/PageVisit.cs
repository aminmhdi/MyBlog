namespace MyBlog.Domain.Entities;

public class PageVisit
{
    public long Id { get; set; }
    public string Path { get; set; } = "";
    public int? PostId { get; set; }
    public string VisitorHash { get; set; } = "";
    public Guid? UserId { get; set; }
    public string? ReferrerHost { get; set; }
    public string? UtmSource { get; set; }
    public DateTime VisitedAt { get; set; }
}
