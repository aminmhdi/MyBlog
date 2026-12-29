using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Common;
using MyBlog.Application.Posts;
using MyBlog.Domain.Entities;
using MyBlog.Domain.Enums;

namespace MyBlog.Application.Categories;

public class CategoryService(IAppDbContext db) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryDto>> ListAsync() =>
        await db.Categories.OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Slug, c.Posts.Count(p => p.Status == PostStatus.Published)))
            .ToListAsync();

    public async Task<IReadOnlyList<CategoryLatestPostDto>> ListWithLatestPostAsync() =>
        await db.Categories.Where(c => c.Posts.Any(p => p.Status == PostStatus.Published)).OrderBy(c => c.Name)
            .Select(c => new CategoryLatestPostDto(
                new CategoryDto(c.Id, c.Name, c.Slug, c.Posts.Count(p => p.Status == PostStatus.Published)),
                c.Posts.Where(p => p.Status == PostStatus.Published).OrderByDescending(p => p.PublishedAt)
                    .Select(p => new PostSummaryDto(p.Id, p.Title, p.Slug, p.Summary, p.CoverImagePath,
                        p.Category.Name, p.Category.Slug, p.PublishedAt!.Value))
                    .First()))
            .ToListAsync();

    public Task<CategoryDto?> GetBySlugAsync(string slug) =>
        db.Categories.Where(c => c.Slug == slug)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Slug, c.Posts.Count(p => p.Status == PostStatus.Published)))
            .FirstOrDefaultAsync();

    public async Task<int> CreateAsync(string name)
    {
        name = ValidName(name);
        var category = new Category { Name = name, Slug = await UniqueSlugAsync(name) };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return category.Id;
    }

    public async Task UpdateAsync(int id, string name)
    {
        var category = await db.Categories.FindAsync(id) ?? throw new ValidationException("Category not found.");
        category.Name = ValidName(name);
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var category = await db.Categories.FindAsync(id) ?? throw new ValidationException("Category not found.");
        if (await db.Posts.AnyAsync(p => p.CategoryId == id)) throw new ValidationException("Category has posts.");
        db.Categories.Remove(category);
        await db.SaveChangesAsync();
    }

    private static string ValidName(string name)
    {
        name = (name ?? "").Trim();
        if (name.Length is 0 or > 100) throw new ValidationException("Name must be 1–100 characters.");
        if (SlugHelper.ToSlug(name).Length == 0) throw new ValidationException("Name must contain letters or digits.");
        return name;
    }

    private async Task<string> UniqueSlugAsync(string name)
    {
        var baseSlug = SlugHelper.ToSlug(name);
        var slug = baseSlug;
        for (var i = 2; await db.Categories.AnyAsync(c => c.Slug == slug); i++) slug = $"{baseSlug}-{i}";
        return slug;
    }
}
