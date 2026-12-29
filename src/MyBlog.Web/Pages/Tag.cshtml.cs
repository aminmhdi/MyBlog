using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyBlog.Application.Common;
using MyBlog.Application.Posts;

namespace MyBlog.Web.Pages;

public class TagModel(IPostService posts) : PageModel
{
    [BindProperty(SupportsGet = true, Name = "p")] public int PageNumber { get; set; } = 1;
    public TagDto Tag { get; private set; } = null!;
    public PagedResult<PostSummaryDto> Posts { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(string slug)
    {
        var tag = await posts.GetPublishedTagAsync(slug);
        if (tag is null) return NotFound();
        Tag = tag;
        Posts = await posts.GetPublishedAsync(PageNumber, IndexModel.PageSize, null, null, slug);
        return Page();
    }
}
