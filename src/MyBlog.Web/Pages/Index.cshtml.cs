using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyBlog.Application.Common;
using MyBlog.Application.Posts;

namespace MyBlog.Web.Pages;

public class IndexModel(IPostService posts) : PageModel
{
    public const int PageSize = 10;

    [BindProperty(SupportsGet = true, Name = "q")] public string? Search { get; set; }
    [BindProperty(SupportsGet = true, Name = "page")] public int PageNumber { get; set; } = 1;
    public PagedResult<PostSummaryDto> Posts { get; private set; } = null!;

    public async Task OnGetAsync() => Posts = await posts.GetPublishedAsync(PageNumber, PageSize, null, Search);
}
