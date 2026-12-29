using MyBlog.Application.Posts;

namespace MyBlog.Application.Categories;

public record CategoryDto(int Id, string Name, string Slug, int PostCount);

public record CategoryLatestPostDto(CategoryDto Category, PostSummaryDto LatestPost);
