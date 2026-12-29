using Microsoft.EntityFrameworkCore;
using MyBlog.Domain.Entities;

namespace MyBlog.Application.Common;

public interface IAppDbContext
{
    DbSet<Category> Categories { get; }
    DbSet<Post> Posts { get; }
    DbSet<Tag> Tags { get; }
    DbSet<Comment> Comments { get; }
    DbSet<Reaction> Reactions { get; }
    DbSet<Rating> Ratings { get; }
    DbSet<PageVisit> PageVisits { get; }
    DbSet<User> Users { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
