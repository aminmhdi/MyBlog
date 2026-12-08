namespace MyBlog.Domain.Entities;

public class Comment
{
    public int Id { get; set; }
    public int PostId { get; set; }
    public Guid? UserId { get; set; }
    public User? User { get; set; }
    public int? ParentCommentId { get; set; }
    public Comment? Parent { get; set; }
    public List<Comment> Replies { get; set; } = [];
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IsHidden { get; set; }
    public bool IsDeleted { get; set; }
}
