using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Users;
using MyBlog.Domain.Entities;
using MyBlog.Infrastructure.Persistence;

namespace MyBlog.Web.Areas.Admin.Pages.Users;

public class IndexModel(UserManager<User> users, IUserDataService userData, AppDbContext db) : PageModel
{
    public record Row(Guid Id, string Email, string DisplayName, DateTime CreatedAt, bool IsAdmin, bool IsLocked, bool EmailConfirmed, int PostCount);

    public IReadOnlyList<Row> Users { get; private set; } = [];
    public Guid CurrentUserId => Guid.Parse(users.GetUserId(User)!);

    public async Task OnGetAsync()
    {
        var admins = (await users.GetUsersInRoleAsync(DbSeeder.AdminRole)).Select(u => u.Id).ToHashSet();
        var postCounts = await db.Posts.GroupBy(p => p.AuthorId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        var now = DateTimeOffset.UtcNow;
        Users = (await users.Users.OrderByDescending(u => u.CreatedAt).ToListAsync())
            .Select(u => new Row(u.Id, u.Email ?? "", u.DisplayName, u.CreatedAt, admins.Contains(u.Id),
                u.LockoutEnd > now, u.EmailConfirmed, postCounts.GetValueOrDefault(u.Id)))
            .ToList();
    }

    public async Task<IActionResult> OnPostToggleAdminAsync(Guid id)
    {
        if (id == CurrentUserId) return Fail("You can't change your own admin role.");
        var user = await users.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        var result = await users.IsInRoleAsync(user, DbSeeder.AdminRole)
            ? await users.RemoveFromRoleAsync(user, DbSeeder.AdminRole)
            : await users.AddToRoleAsync(user, DbSeeder.AdminRole);
        await users.UpdateSecurityStampAsync(user); // refresh their sign-in so the role change applies
        return Done(result, "Role updated.");
    }

    public async Task<IActionResult> OnPostLockAsync(Guid id, bool locked)
    {
        if (id == CurrentUserId) return Fail("You can't lock yourself.");
        var user = await users.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        await users.SetLockoutEnabledAsync(user, true);
        var result = await users.SetLockoutEndDateAsync(user, locked ? DateTimeOffset.MaxValue : null);
        if (locked) await users.UpdateSecurityStampAsync(user); // signs the user out within a minute (SecurityStampValidator interval)
        return Done(result, locked ? "User locked." : "User unlocked.");
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id)
    {
        if (id == CurrentUserId) return Fail("You can't delete yourself here. Use your account settings.");
        var user = await users.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        // One transaction: either the user's data and the account both go, or nothing changes.
        await using var tx = await db.Database.BeginTransactionAsync();
        await userData.DeleteUserDataAsync(id, deletePosts: true);
        var result = await users.DeleteAsync(user);
        if (result.Succeeded) await tx.CommitAsync();
        return Done(result, "User deleted.");
    }

    private IActionResult Fail(string message)
    {
        TempData["Error"] = message;
        return RedirectToPage();
    }

    private IActionResult Done(IdentityResult result, string message) =>
        result.Succeeded ? Success(message) : Fail(string.Join(" ", result.Errors.Select(e => e.Description)));

    private IActionResult Success(string message)
    {
        TempData["Message"] = message;
        return RedirectToPage();
    }
}
