using Microsoft.AspNetCore.Mvc.RazorPages;
using MyBlog.Application.Common;
using MyBlog.Application.Posts;

namespace MyBlog.Web.Pages;

public class IndexModel(IPostService posts) : PageModel
{
    public PagedResult<PostSummaryDto> LatestPosts { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        var latest = await posts.GetPublishedAsync(1, 3, null, null);
        LatestPosts = latest with { TotalCount = latest.Items.Count }; // one page, so the list shows no page numbers
    }
}
