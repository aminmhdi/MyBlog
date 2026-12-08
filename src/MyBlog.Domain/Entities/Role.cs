using Microsoft.AspNetCore.Identity;

namespace MyBlog.Domain.Entities;

public class Role : IdentityRole<Guid>
{
    public Role() { }
    public Role(string name) : base(name) { }
}
