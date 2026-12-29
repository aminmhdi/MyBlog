using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyBlog.Application.Common;
using MyBlog.Application.Posts;

namespace MyBlog.Web.Pages;

public class IndexModel(IPostService posts) : PageModel
{
    public const int PageSize = 10;

    [BindProperty(SupportsGet = true, Name = "q")] public string? Search { get; set; }
    [BindProperty(SupportsGet = true, Name = "p")] public int PageNumber { get; set; } = 1;
    public PagedResult<PostSummaryDto> Posts { get; private set; } = null!;

    public async Task OnGetAsync() => Posts = await posts.GetPublishedAsync(PageNumber, PageSize, null, Search);

    /// <summary>The header search box asks for this while the reader types.</summary>
    public async Task<IActionResult> OnGetSuggestAsync() =>
        Partial("_SearchSuggestions", await posts.GetPublishedAsync(1, 5, null, Search));
}
