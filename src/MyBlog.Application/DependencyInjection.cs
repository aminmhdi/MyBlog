using Microsoft.Extensions.DependencyInjection;
using MyBlog.Application.Categories;
using MyBlog.Application.Posts;

namespace MyBlog.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection s)
    {
        s.AddScoped<ICategoryService, CategoryService>();
        s.AddScoped<IPostService, PostService>();
        return s;
    }
}
