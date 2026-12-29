using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Common;
using MyBlog.Application.Posts;
using MyBlog.Domain.Entities;

namespace MyBlog.Application.Categories;

public class CategoryService(IAppDbContext db) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryDto>> ListAsync()
    {
        var isPublic = PostQueries.IsPublic();
        return await db.Categories.OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Slug, c.Posts.AsQueryable().Count(isPublic)))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<CategoryLatestPostDto>> ListWithLatestPostAsync()
    {
        var isPublic = PostQueries.IsPublic();
        return await db.Categories.Where(c => c.Posts.AsQueryable().Any(isPublic)).OrderBy(c => c.Name)
            .Select(c => new CategoryLatestPostDto(
                new CategoryDto(c.Id, c.Name, c.Slug, c.Posts.AsQueryable().Count(isPublic)),
                c.Posts.AsQueryable().Where(isPublic).OrderByDescending(p => p.PublishedAt)
                    .Select(p => new PostSummaryDto(p.Id, p.Title, p.Slug, p.Summary, p.CoverImagePath,
                        p.Category.Name, p.Category.Slug, p.PublishedAt!.Value, p.UpdatedAt))
                    .First()))
            .ToListAsync();
    }

    public Task<CategoryDto?> GetBySlugAsync(string slug)
    {
        var isPublic = PostQueries.IsPublic();
        return db.Categories.Where(c => c.Slug == slug)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Slug, c.Posts.AsQueryable().Count(isPublic)))
            .FirstOrDefaultAsync();
    }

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
