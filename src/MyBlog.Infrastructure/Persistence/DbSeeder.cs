using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using MyBlog.Domain.Entities;

namespace MyBlog.Infrastructure.Persistence;

public static class DbSeeder
{
    public const string AdminRole = "Admin";
    public const string UserRole = "User";

    public static async Task SeedAsync(IServiceProvider sp, string? adminEmail, string? adminPassword)
    {
        var roles = sp.GetRequiredService<RoleManager<Role>>();
        foreach (var name in new[] { AdminRole, UserRole })
            if (!await roles.RoleExistsAsync(name))
                await roles.CreateAsync(new Role(name));

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword)) return;

        var users = sp.GetRequiredService<UserManager<User>>();
        // By username, not email: the admin can change their email, and CreateAsync rejects a taken username.
        if (await users.FindByNameAsync(adminEmail) is not null) return;

        var admin = new User
        {
            UserName = adminEmail, Email = adminEmail, EmailConfirmed = true,
            DisplayName = "Admin", CreatedAt = DateTime.UtcNow,
        };
        var result = await users.CreateAsync(admin, adminPassword);
        if (!result.Succeeded)
            throw new InvalidOperationException("Seeding admin failed: " + string.Join("; ", result.Errors.Select(e => e.Description)));
        await users.AddToRoleAsync(admin, AdminRole);
    }
}
