using MyBlog.Domain.Enums;

namespace MyBlog.Domain.Entities;

public class Reaction
{
    public int Id { get; set; }
    public int PostId { get; set; }
    public Guid UserId { get; set; }
    public ReactionType Type { get; set; }
    public DateTime CreatedAt { get; set; }
}
