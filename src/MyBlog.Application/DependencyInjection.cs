using Microsoft.Extensions.DependencyInjection;
using MyBlog.Application.Categories;
using MyBlog.Application.Comments;
using MyBlog.Application.Engagement;
using MyBlog.Application.Media;
using MyBlog.Application.Stats;
using MyBlog.Application.Users;
using MyBlog.Application.Posts;

namespace MyBlog.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection s)
    {
        s.AddScoped<ICategoryService, CategoryService>();
        s.AddScoped<IPostService, PostService>();
        s.AddScoped<ICommentService, CommentService>();
        s.AddScoped<IUserDataService, UserDataService>();
        s.AddScoped<IEngagementService, EngagementService>();
        s.AddScoped<IMediaService, MediaService>();
        s.AddScoped<IStatsService, StatsService>();
        return s;
    }
}
