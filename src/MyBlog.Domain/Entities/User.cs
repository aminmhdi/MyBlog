using Microsoft.AspNetCore.Identity;

namespace MyBlog.Domain.Entities;

public class User : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
