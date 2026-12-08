using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Common;
using MyBlog.Domain.Enums;

namespace MyBlog.Web.Areas.Admin.Pages;

public class IndexModel(IAppDbContext db) : PageModel
{
    public int Published { get; private set; }
    public int Drafts { get; private set; }
    public int Comments { get; private set; }
    public int Users { get; private set; }

    public async Task OnGetAsync()
    {
        Published = await db.Posts.CountAsync(p => p.Status == PostStatus.Published);
        Drafts = await db.Posts.CountAsync(p => p.Status == PostStatus.Draft);
        Comments = await db.Comments.CountAsync(c => !c.IsDeleted);
        Users = await db.Users.CountAsync();
    }
}
