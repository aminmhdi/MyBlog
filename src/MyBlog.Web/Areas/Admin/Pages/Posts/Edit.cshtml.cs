using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using MyBlog.Application.Categories;
using MyBlog.Application.Common;
using MyBlog.Application.Images;
using MyBlog.Application.Posts;
using MyBlog.Domain.Enums;

namespace MyBlog.Web.Areas.Admin.Pages.Posts;

[RequestSizeLimit(64 * 1024 * 1024)] // cover image (5 MB) plus post HTML
public class EditModel(IPostService posts, ICategoryService categories, IImageService images) : PageModel
{
    [BindProperty] public PostEditDto Input { get; set; } = new();
    [BindProperty] public IFormFile? CoverImage { get; set; }
    [BindProperty] public bool RemoveCover { get; set; }
    public PostStatus? Status { get; private set; }
    public string? Slug { get; private set; }
    public IEnumerable<SelectListItem> CategoryOptions { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is { } postId)
        {
            var post = await posts.GetForEditAsync(postId);
            if (post is null) return NotFound();
            Input = post;
        }
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        try
        {
            if (RemoveCover) Input.CoverImagePath = null;
            if (CoverImage is { Length: > 0 })
            {
                await using var stream = CoverImage.OpenReadStream();
                Input.CoverImagePath = await images.SaveAsync(stream, CoverImage.Length);
            }
            var id = await posts.SaveAsync(Input, Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
            TempData["Message"] = "Saved.";
            return RedirectToPage(new { id });
        }
        catch (ValidationException ex)
        {
            ModelState.AddModelError("", ex.Message);
            await LoadAsync();
            return Page();
        }
    }

    public async Task<IActionResult> OnPostPublishAsync(int id, bool publish)
    {
        if (await posts.GetForEditAsync(id) is null) return NotFound();
        await posts.SetPublishedAsync(id, publish);
        TempData["Message"] = publish ? "Published." : "Moved back to drafts.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (await posts.GetForEditAsync(id) is null) return NotFound();
        await posts.DeleteAsync(id);
        TempData["Message"] = "Post deleted.";
        return RedirectToPage("Index");
    }

    private async Task LoadAsync()
    {
        CategoryOptions = (await categories.ListAsync()).Select(c => new SelectListItem(c.Name, c.Id.ToString()));
        if (Input.Id != 0)
        {
            var row = (await posts.ListAllAsync()).FirstOrDefault(p => p.Id == Input.Id);
            Status = row?.Status;
            Slug = row?.Slug;
        }
    }
}
