using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using MyBlog.Application.Categories;
using MyBlog.Application.Common;
using MyBlog.Application.Media;
using MyBlog.Application.Posts;
using MyBlog.Domain.Enums;

namespace MyBlog.Web.Areas.Admin.Pages.Posts;

[RequestSizeLimit(64 * 1024 * 1024)] // cover image (5 MB) plus post HTML
public class EditModel(IPostService posts, ICategoryService categories, IMediaService media) : PageModel
{
    [BindProperty] public PostEditDto Input { get; set; } = new();
    [BindProperty] public IFormFile? CoverImage { get; set; }
    [BindProperty] public bool RemoveCover { get; set; }
    public PostAdminRowDto? Row { get; private set; }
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

    /// <summary>Saves the post; Publish and Unpublish are the same form with <paramref name="publish"/> set, so edits are never lost.</summary>
    public async Task<IActionResult> OnPostSaveAsync(bool? publish, bool publishNow)
    {
        try
        {
            if (publishNow) publish = true;
            if (publishNow || publish == false) Input.PublishAt = null;
            // An unreadable time binds as null, which would publish right away.
            else if (ModelState["Input.PublishAt"]?.Errors.Count > 0) throw new ValidationException("Pick a valid publish time.");
            if (RemoveCover) Input.CoverImagePath = null;
            if (CoverImage is { Length: > 0 })
            {
                await using var stream = CoverImage.OpenReadStream();
                Input.CoverImagePath = await media.SaveAsync(stream, CoverImage.Length, CoverImage.FileName);
            }
            var id = await posts.SaveAsync(Input, Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
            if (publish is { } value) await posts.SetPublishedAsync(id, value, Input.PublishAt);
            var row = (await posts.ListAllAsync()).First(p => p.Id == id);
            TempData["Message"] = publish switch
            {
                true => row.IsScheduled ? $"Scheduled for {row.PublishedAt:d MMM yyyy, HH:mm} UTC." : "Published.",
                false => "Moved back to drafts.",
                null when Input.PublishAt is null || row.IsScheduled => "Saved.",
                null when row.Status == PostStatus.Draft => "Saved as a draft, without the publish time. Press Publish to schedule it.",
                null => "Saved. The post is already live, so its publish time did not change.",
            };
            return RedirectToPage(new { id });
        }
        catch (ValidationException ex)
        {
            ModelState.AddModelError("", ex.Message);
            ModelState.Remove("Input.CoverImagePath"); // the form would repeat the posted path and lose a new or removed cover
            await LoadAsync();
            return Page();
        }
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
            Row = (await posts.ListAllAsync()).FirstOrDefault(p => p.Id == Input.Id);
    }
}
