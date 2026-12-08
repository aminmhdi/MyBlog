using Microsoft.AspNetCore.Mvc.RazorPages;
using MyBlog.Application.Posts;

namespace MyBlog.Web.Areas.Admin.Pages.Posts;

public class IndexModel(IPostService posts) : PageModel
{
    public IReadOnlyList<PostAdminRowDto> Posts { get; private set; } = [];
    public async Task OnGetAsync() => Posts = await posts.ListAllAsync();
}
