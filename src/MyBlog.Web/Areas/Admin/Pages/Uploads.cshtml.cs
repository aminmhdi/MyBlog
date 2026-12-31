using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyBlog.Application.Common;
using MyBlog.Application.Media;

namespace MyBlog.Web.Areas.Admin.Pages;

/// <summary>The Files page. The post editor also uploads to it and gets its file picker from it.</summary>
[RequestSizeLimit(91 * 1024 * 1024)] // one video (90 MB) plus the form around it
public class UploadsModel(IMediaService media) : PageModel
{
    /// <summary>"image", "video", or null for all files.</summary>
    [BindProperty(SupportsGet = true)] public string? Kind { get; set; }
    public IReadOnlyList<MediaFileDto> Files { get; private set; } = [];

    public async Task OnGetAsync() => Files = await ListAsync();

    public async Task<IActionResult> OnGetPickerAsync() => Partial("_FilePicker", await ListAsync());

    /// <summary>Uploads one file; returns { url } or { error }.</summary>
    public async Task<IActionResult> OnPostAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "Choose a file." });
        try
        {
            await using var stream = file.OpenReadStream();
            return new JsonResult(new { url = await media.SaveAsync(stream, file.Length, file.FileName, allowVideo: true) });
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    public async Task<IActionResult> OnPostDeleteAsync(string name)
    {
        try
        {
            await media.DeleteAsync(name);
            TempData["Message"] = "File deleted.";
        }
        catch (ValidationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToPage(new { Kind });
    }

    private async Task<IReadOnlyList<MediaFileDto>> ListAsync() =>
        (await media.ListAsync()).Where(f => Kind is null || f.IsVideo == (Kind == "video")).ToList();
}
