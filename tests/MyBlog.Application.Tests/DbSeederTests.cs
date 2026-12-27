using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyBlog.Domain.Entities;
using MyBlog.Infrastructure.Persistence;

namespace MyBlog.Application.Tests;

public class DbSeederTests
{
    [Fact]
    public async Task Seeding_again_after_the_admin_changed_email_does_nothing()
    {
        using var db = TestDb.Create();
        var services = new ServiceCollection().AddLogging().AddSingleton(db);
        services.AddIdentityCore<User>().AddRoles<Role>().AddEntityFrameworkStores<AppDbContext>();
        using var sp = services.BuildServiceProvider();

        await DbSeeder.SeedAsync(sp, "admin@test.local", "Test_Passw0rd!");
        var admin = await db.Users.SingleAsync();
        await sp.GetRequiredService<UserManager<User>>().SetEmailAsync(admin, "new@test.local");

        await DbSeeder.SeedAsync(sp, "admin@test.local", "Test_Passw0rd!");

        Assert.Equal("new@test.local", (await db.Users.SingleAsync()).Email);
    }
}
