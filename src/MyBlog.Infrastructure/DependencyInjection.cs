using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyBlog.Application.Common;
using MyBlog.Application.Images;
using MyBlog.Application.Stats;
using MyBlog.Infrastructure.Email;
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
        s.AddSingleton<LocalFileStorage>();
        s.AddSingleton<IFileStorage>(sp => sp.GetRequiredService<LocalFileStorage>());
        s.AddSingleton<IDailySalt, DailySalt>();
        switch (config["Email:Provider"]?.ToLowerInvariant())
        {
            case null or "" or "smtp": s.AddTransient<IEmailSender, SmtpEmailSender>(); break;
            case "resend": s.AddHttpClient<IEmailSender, ResendEmailSender>(); break;
            default: throw new InvalidOperationException($"Email:Provider must be Smtp or Resend, not '{config["Email:Provider"]}'.");
        }
        return s;
    }
}
