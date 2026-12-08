using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MyBlog.Web.Areas.Identity.Pages.Account.Manage;

/// <summary>Profile page: replaces the built-in one to let users change their display name (shown on comments and post bylines).</summary>
public class IndexModel(UserManager<MyBlog.Domain.Entities.User> users, SignInManager<MyBlog.Domain.Entities.User> signIn) : PageModel
{
    public string Email { get; private set; } = "";
    [TempData] public string? StatusMessage { get; set; }
    [BindProperty] public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required, StringLength(100, MinimumLength = 2), Display(Name = "Display name")]
        public string DisplayName { get; set; } = "";
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return NotFound();
        Email = user.Email ?? "";
        Input.DisplayName = user.DisplayName;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return NotFound();
        if (!ModelState.IsValid)
        {
            Email = user.Email ?? "";
            return Page();
        }
        user.DisplayName = Input.DisplayName.Trim();
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded) throw new InvalidOperationException("Updating the profile failed.");
        await signIn.RefreshSignInAsync(user);
        StatusMessage = "Your profile has been updated.";
        return RedirectToPage();
    }
}
