namespace MyBlog.Domain.Entities;

public class Rating
{
    public int Id { get; set; }
    public int PostId { get; set; }
    public Guid UserId { get; set; }
    public int Stars { get; set; }
    public DateTime CreatedAt { get; set; }
}
