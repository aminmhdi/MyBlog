using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyBlog.Application.Common;
using MyBlog.Application.Images;

namespace MyBlog.Web.Areas.Admin.Pages;

/// <summary>Inline image upload for the post editor. POST only; returns { url } or { error }.</summary>
[RequestSizeLimit(6 * 1024 * 1024)]
public class UploadsModel(IImageService images) : PageModel
{
    public IActionResult OnGet() => NotFound();

    public async Task<IActionResult> OnPostAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "Choose an image." });
        try
        {
            await using var stream = file.OpenReadStream();
            return new JsonResult(new { url = await images.SaveAsync(stream, file.Length) });
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
