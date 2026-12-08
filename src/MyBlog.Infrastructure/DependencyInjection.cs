using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyBlog.Application.Common;
using MyBlog.Application.Images;
using MyBlog.Application.Stats;
using MyBlog.Infrastructure.Files;
using MyBlog.Infrastructure.Stats;
using MyBlog.Infrastructure.Persistence;

namespace MyBlog.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection s, IConfiguration config)
    {
        s.AddDbContext<AppDbContext>(o => o.UseSqlServer(config.GetConnectionString("Default")));
        s.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        s.AddSingleton<IFileStorage, LocalFileStorage>();
        s.AddSingleton<IDailySalt, DailySalt>();
        return s;
    }
}
