using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using MyBlog.Application.Comments;
using MyBlog.Application.Posts;

namespace MyBlog.Web.Areas.Admin.Pages.Comments;

public class IndexModel(ICommentService comments, IPostService posts) : PageModel
{
    [BindProperty(SupportsGet = true)] public int? PostId { get; set; }
    public IReadOnlyList<CommentAdminRowDto> Comments { get; private set; } = [];
    public IEnumerable<SelectListItem> PostOptions { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Comments = await comments.ListForAdminAsync(PostId);
        PostOptions = (await posts.ListAllAsync()).Select(p => new SelectListItem(p.Title, p.Id.ToString(), p.Id == PostId));
    }

    public async Task<IActionResult> OnPostHideAsync(int id, bool hidden, string returnUrl = "/Admin/Comments")
    {
        await comments.SetHiddenAsync(id, hidden);
        return LocalRedirect(returnUrl);
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, string returnUrl = "/Admin/Comments")
    {
        await comments.DeleteAsync(id, Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), isAdmin: true);
        TempData["Message"] = "Comment deleted.";
        return LocalRedirect(returnUrl);
    }
}
